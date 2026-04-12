using System.ComponentModel.DataAnnotations;

namespace WeatherAPI.DTOs;

public class AddOrderItemDto
{
    [Required]
    public int OrderId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0.0, double.MaxValue)]
    public decimal? UnitPrice { get; set; }
}
