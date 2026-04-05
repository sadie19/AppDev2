using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherAPI.DTOs;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;
    public OrdersController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orders = await _context.Orders
            .Select(o => new
            {
                o.Id,
                o.OrderDate,
                o.Status,
                o.CustomerId,
                itemCount = o.OrderItems.Count()
            })
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        return Ok(new
        {
            order.Id,
            order.OrderDate,
            order.Status,
            order.CustomerId,
            items = order.OrderItems.Select(oi => new
            {
                oi.ProductId,
                productName = oi.Product.Name,
                oi.Quantity,
                oi.UnitPrice
            })
        });
    }

    [HttpGet("{id:int}/items")]
    public async Task<IActionResult> GetItems(int id)
    {
        var orderExists = await _context.Orders.AnyAsync(o => o.Id == id);
        if (!orderExists) return NotFound();

        var items = await _context.OrderItems
            .Where(oi => oi.OrderId == id)
            .Include(oi => oi.Product)
            .Select(oi => new
            {
                oi.ProductId,
                productName = oi.Product.Name,
                oi.Quantity,
                oi.UnitPrice
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id:int}/customer")]
    public async Task<IActionResult> GetCustomer(int id)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        return Ok(new
        {
            order.Customer.Id,
            order.Customer.FirstName,
            order.Customer.LastName,
            order.Customer.Email,
            order.Customer.Phone
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderDto dto)
    {
        var customerExists = await _context.Customers.AnyAsync(c => c.Id == dto.CustomerId);
        if (!customerExists) return BadRequest(new { message = $"Customer with id {dto.CustomerId} not found." });

        var productsById = await GetProductsForItems(dto.Items);
        if (productsById == null) return BadRequest(new { message = "One or more products do not exist." });

        var order = new Order
        {
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate ?? DateTime.UtcNow,
            Status = dto.Status,
            OrderItems = dto.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice ?? productsById[i.ProductId]
            }).ToList()
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, new { order.Id });
    }

    [HttpPost("{id:int}/items")]
    public async Task<IActionResult> AddItem(int id, CreateOrderItemDto dto)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound(new { message = $"Order with id {id} not found." });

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
            order.OrderItems.Add(new OrderItem
            {
                OrderId = id,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                UnitPrice = dto.UnitPrice ?? product.Price
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Item added to order {id} successfully" });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateOrderDto dto)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        var customerExists = await _context.Customers.AnyAsync(c => c.Id == dto.CustomerId);
        if (!customerExists) return BadRequest(new { message = $"Customer with id {dto.CustomerId} not found." });

        var productsById = await GetProductsForItems(dto.Items);
        if (productsById == null) return BadRequest(new { message = "One or more products do not exist." });

        order.CustomerId = dto.CustomerId;
        order.OrderDate = dto.OrderDate ?? order.OrderDate;
        order.Status = dto.Status;

        _context.OrderItems.RemoveRange(order.OrderItems);
        order.OrderItems = dto.Items.Select(i => new OrderItem
        {
            OrderId = id,
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice ?? productsById[i.ProductId]
        }).ToList();

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Order with id {id} updated successfully" });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null) return NotFound();

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> BulkInsert(List<CreateOrderDto> dtos)
    {
        var customerIds = dtos.Select(d => d.CustomerId).Distinct().ToList();
        var existingCustomerIds = await _context.Customers
            .Where(c => customerIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        if (existingCustomerIds.Count != customerIds.Count)
            return BadRequest(new { message = "One or more customers do not exist." });

        var allItems = dtos.SelectMany(d => d.Items).ToList();
        var productIds = allItems.Select(i => i.ProductId).Distinct().ToList();
        var productsById = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price);

        if (productsById.Count != productIds.Count)
            return BadRequest(new { message = "One or more products do not exist." });

        var orders = dtos.Select(dto => new Order
        {
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate ?? DateTime.UtcNow,
            Status = dto.Status,
            OrderItems = dto.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice ?? productsById[i.ProductId]
            }).ToList()
        }).ToList();

        await _context.Orders.AddRangeAsync(orders);
        await _context.SaveChangesAsync();

        return Ok(new { inserted = orders.Count });
    }

    [HttpGet("with-details")]
    public async Task<IActionResult> WithDetails()
    {
        var data = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .Select(o => new
            {
                o.Id,
                o.OrderDate,
                o.Status,
                customer = new
                {
                    o.Customer.Id,
                    o.Customer.FirstName,
                    o.Customer.LastName,
                    o.Customer.Email,
                    o.Customer.Phone
                },
                items = o.OrderItems.Select(oi => new
                {
                    oi.ProductId,
                    productName = oi.Product.Name,
                    oi.Quantity,
                    oi.UnitPrice
                })
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count()
        => Ok(new { totalOrders = await _context.Orders.CountAsync() });

    [HttpGet("total-amount")]
    public async Task<IActionResult> TotalAmount()
    {
        var total = await _context.OrderItems
            .Select(oi => oi.Quantity * oi.UnitPrice)
            .DefaultIfEmpty(0m)
            .SumAsync();

        return Ok(new { totalAmount = total });
    }

    [HttpGet("top-customers")]
    public async Task<IActionResult> TopCustomers()
    {
        var data = await _context.Orders
            .GroupBy(o => new
            {
                o.CustomerId,
                o.Customer.FirstName,
                o.Customer.LastName,
                o.Customer.Email
            })
            .Select(g => new
            {
                customerId = g.Key.CustomerId,
                g.Key.FirstName,
                g.Key.LastName,
                g.Key.Email,
                orderCount = g.Count()
            })
            .OrderByDescending(x => x.orderCount)
            .ToListAsync();

        return Ok(data);
    }

    private async Task<Dictionary<int, decimal>?> GetProductsForItems(List<CreateOrderItemDto> items)
    {
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0) return new Dictionary<int, decimal>();

        var productsById = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price);

        return productsById.Count == productIds.Count ? productsById : null;
    }
}
