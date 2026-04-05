using System.ComponentModel.DataAnnotations;

namespace WeatherAPI.DTOs;

public class CreateCustomerDto
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;
}

public class UpdateCustomerDto : CreateCustomerDto
{
}

public class CustomerDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public class CreateOrderItemDto
{
    [Required]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0.0, double.MaxValue)]
    public decimal? UnitPrice { get; set; }
}

public class CreateOrderDto
{
    [Required]
    public int CustomerId { get; set; }

    public DateTime? OrderDate { get; set; }

    [Required]
    public string Status { get; set; } = "Pending";

    public List<CreateOrderItemDto> Items { get; set; } = [];
}

public class UpdateOrderDto : CreateOrderDto
{
}
