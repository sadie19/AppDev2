using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;
    public DashboardController(AppDbContext context) => _context = context;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var totalCategories = await _context.Categories.CountAsync();
        var totalSuppliers = await _context.Suppliers.CountAsync();
        var totalProducts = await _context.Products.CountAsync();
        var totalCustomers = await _context.Customers.CountAsync();
        var totalOrders = await _context.Orders.CountAsync();
        var totalOrderItems = await _context.OrderItems.CountAsync();

        return Ok(new
        {
            totalCategories,
            totalSuppliers,
            totalProducts,
            totalCustomers,
            totalOrders,
            totalOrderItems
        });
    }
}
