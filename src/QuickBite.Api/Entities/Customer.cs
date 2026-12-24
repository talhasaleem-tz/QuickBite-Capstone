namespace QuickBite.Api.Entities;

public class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;

    // Always stored in lower case, so the unique index makes emails case-insensitive (US-09 AC2).
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTimeOffset JoinedAt { get; set; }
}
