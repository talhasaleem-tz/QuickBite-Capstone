using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Services;

/// <summary>Customers (US-09).</summary>
public class CustomerService(QuickBiteDbContext db, TimeProvider clock)
{
    public async Task<CustomerResponse> SignUpAsync(CreateCustomerRequest request, CancellationToken ct)
    {
        // Emails are stored lower-case, so "Priya@X.com" and "priya@x.com" are the same customer.
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Customers.AnyAsync(c => c.Email == email, ct))
            throw new ConflictException($"A customer with email '{email}' already exists.");

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone,
            JoinedAt = clock.GetUtcNow()
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct); // the unique index is the final safety net (see GlobalExceptionHandler)
        return ToResponse(customer);
    }

    public async Task<CustomerResponse> GetAsync(int id, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
                       ?? throw new NotFoundException($"Customer {id} was not found.");
        return ToResponse(customer);
    }

    private static CustomerResponse ToResponse(Customer c) => new(c.Id, c.FullName, c.Email, c.Phone, c.JoinedAt);
}
