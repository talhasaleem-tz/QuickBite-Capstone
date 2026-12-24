using System.ComponentModel.DataAnnotations;

namespace QuickBite.Api.Dtos;

public class CreateCustomerRequest
{
    [Required, MaxLength(100)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required, RegularExpression(@"^\d{10}$", ErrorMessage = "Phone must be exactly 10 digits.")]
    public string Phone { get; init; } = string.Empty;
}

public record CustomerResponse(int Id, string FullName, string Email, string Phone, DateTimeOffset JoinedAt);
