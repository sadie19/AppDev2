using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WeatherAPI.DTOs;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly AppDbContext _context;
    public SuppliersController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var suppliers = await _context.Suppliers
            .Select(s => new SupplierDto
            {
                Id = s.Id,
                Name = s.Name,
                Email = s.Email,
                Phone = s.Phone
            })
            .ToListAsync();

        return Ok(suppliers);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var supplier = await _context.Suppliers
            .Where(s => s.Id == id)
            .Select(s => new SupplierDto
            {
                Id = s.Id,
                Name = s.Name,
                Email = s.Email,
                Phone = s.Phone
            })
            .FirstOrDefaultAsync();

        if (supplier == null) return NotFound();
        return Ok(supplier);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSupplierDto dto)
    {
        var supplier = new Supplier
        {
            Name = dto.Name,
            Email = dto.Email,
            Phone = dto.Phone
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = supplier.Id }, new SupplierDto
        {
            Id = supplier.Id,
            Name = supplier.Name,
            Email = supplier.Email,
            Phone = supplier.Phone
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateSupplierDto dto)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return NotFound();

        supplier.Name = dto.Name;
        supplier.Email = dto.Email;
        supplier.Phone = dto.Phone;

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Supplier with id {id} updated successfully" });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return NotFound();

        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> BulkInsert(List<CreateSupplierDto> dtos)
    {
        var suppliers = dtos.Select(dto => new Supplier
        {
            Name = dto.Name,
            Email = dto.Email,
            Phone = dto.Phone
        }).ToList();

        await _context.Suppliers.AddRangeAsync(suppliers);
        await _context.SaveChangesAsync();

        return Ok(new { inserted = suppliers.Count });
    }

    [HttpGet("products")]
    public async Task<IActionResult> WithProducts()
    {
        var data = await _context.Suppliers
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Email,
                s.Phone,
                products = s.Products.Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.SKU,
                    p.Price,
                    p.StockQty
                })
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count()
        => Ok(new { totalSuppliers = await _context.Suppliers.CountAsync() });

    [HttpGet("distinct-domain")]
    public async Task<IActionResult> DistinctEmailDomains()
    {
        var domains = await _context.Suppliers
            .Where(s => !string.IsNullOrWhiteSpace(s.Email) && s.Email.Contains("@"))
            .Select(s => s.Email.Substring(s.Email.IndexOf('@') + 1).ToLower())
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        return Ok(domains);
    }

    [HttpGet("product-count")]
    public async Task<IActionResult> ProductCount()
    {
        var data = await _context.Suppliers
            .Select(s => new
            {
                s.Id,
                s.Name,
                productCount = s.Products.Count()
            })
            .OrderByDescending(s => s.productCount)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return Ok(data);
    }
}
