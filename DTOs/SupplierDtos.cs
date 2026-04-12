using System.ComponentModel.DataAnnotations;

namespace WeatherAPI.DTOs;

public class CreateSupplierDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;
}

public class UpdateSupplierDto : CreateSupplierDto
{
}

public class SupplierDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}
