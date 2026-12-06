using System.ComponentModel.DataAnnotations;

namespace Kursplassen.Dtos;

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}