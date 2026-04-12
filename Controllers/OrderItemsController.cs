using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherAPI.DTOs;

[ApiController]
[Route("api/[controller]")]
public class OrderItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    public OrderItemsController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await _context.OrderItems
            .Select(oi => new
            {
                oi.OrderId,
                oi.ProductId,
                oi.Quantity,
                oi.UnitPrice
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AddOrderItemDto dto)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId);

        if (order == null) return NotFound(new { message = $"Order with id {dto.OrderId} not found." });

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId);
        if (product == null) return BadRequest(new { message = $"Product with id {dto.ProductId} not found." });

        var existingItem = order.OrderItems.FirstOrDefault(oi => oi.ProductId == dto.ProductId);
        if (existingItem != null)
        {
            existingItem.Quantity += dto.Quantity;
            existingItem.UnitPrice = dto.UnitPrice ?? existingItem.UnitPrice;
        }
        else
        {
            _context.OrderItems.Add(new OrderItem
            {
                OrderId = dto.OrderId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                UnitPrice = dto.UnitPrice ?? product.Price
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Item added to order {dto.OrderId} successfully" });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] int orderId, [FromQuery] int productId)
    {
        var orderItem = await _context.OrderItems.FindAsync(orderId, productId);
        if (orderItem == null) return NotFound();

        _context.OrderItems.Remove(orderItem);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> BulkInsert([FromBody] List<AddOrderItemDto> dtos)
    {
        var orderIds = dtos.Select(d => d.OrderId).Distinct().ToList();
        var existingOrderIds = await _context.Orders
            .Where(o => orderIds.Contains(o.Id))
            .Select(o => o.Id)
            .ToListAsync();

        if (existingOrderIds.Count != orderIds.Count)
            return BadRequest(new { message = "One or more orders do not exist." });

        var productIds = dtos.Select(d => d.ProductId).Distinct().ToList();
        var productsById = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price);

        if (productsById.Count != productIds.Count)
            return BadRequest(new { message = "One or more products do not exist." });

        var duplicateKeys = dtos
            .GroupBy(d => new { d.OrderId, d.ProductId })
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateKeys.Count != 0)
            return BadRequest(new { message = "Bulk payload contains duplicate orderId/productId pairs." });

        var existingPairs = await _context.OrderItems
            .Where(oi => orderIds.Contains(oi.OrderId) && productIds.Contains(oi.ProductId))
            .Select(oi => new { oi.OrderId, oi.ProductId })
            .ToListAsync();

        var existingPairSet = existingPairs
            .Select(x => $"{x.OrderId}:{x.ProductId}")
            .ToHashSet();

        if (dtos.Any(d => existingPairSet.Contains($"{d.OrderId}:{d.ProductId}")))
            return BadRequest(new { message = "One or more order items already exist for the given orderId/productId pair." });

        var items = dtos.Select(dto => new OrderItem
        {
            OrderId = dto.OrderId,
            ProductId = dto.ProductId,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice ?? productsById[dto.ProductId]
        }).ToList();

        await _context.OrderItems.AddRangeAsync(items);
        await _context.SaveChangesAsync();

        return Ok(new { inserted = items.Count });
    }

    [HttpGet("full-details")]
    public async Task<IActionResult> FullDetails()
    {
        var data = await _context.OrderItems
            .Include(oi => oi.Order)
            .Include(oi => oi.Product)
            .Select(oi => new
            {
                oi.OrderId,
                orderDate = oi.Order.OrderDate,
                orderStatus = oi.Order.Status,
                oi.ProductId,
                productName = oi.Product.Name,
                oi.Quantity,
                oi.UnitPrice
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count()
        => Ok(new { totalOrderItems = await _context.OrderItems.CountAsync() });

    [HttpGet("by-date")]
    public async Task<IActionResult> ByDate([FromQuery] DateTime date)
    {
        var targetDate = date.Date;

        var data = await _context.OrderItems
            .Where(oi => oi.Order.OrderDate.Date == targetDate)
            .Select(oi => new
            {
                oi.OrderId,
                orderDate = oi.Order.OrderDate,
                oi.ProductId,
                productName = oi.Product.Name,
                oi.Quantity,
                oi.UnitPrice
            })
            .ToListAsync();

        return Ok(data);
    }
}
