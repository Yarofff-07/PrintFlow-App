using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Customers;

public record CustomerSummary(Customer Customer, int OrderCount);

public class CustomerService(AppDbContext db)
{
    public async Task<List<CustomerSummary>> GetAllAsync() =>
        (await db.Customers.AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new { Customer = c, OrderCount = c.Orders.Count })
            .ToListAsync())
        .Select(x => new CustomerSummary(x.Customer, x.OrderCount))
        .ToList();

    /// <summary>Returns the customer with their orders, newest first.</summary>
    public Task<Customer?> FindAsync(int id) =>
        db.Customers.AsNoTracking()
            .Include(c => c.Orders.OrderByDescending(o => o.Id)).ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(c => c.Id == id);

    /// <summary>
    /// Creates a customer when <paramref name="id"/> is null, otherwise updates the existing one.
    /// Returns null when there is no customer with that id.
    /// </summary>
    public async Task<Customer?> SaveAsync(int? id, CustomerInput input)
    {
        var customer = id is null ? new Customer { CreatedAtUtc = DateTime.UtcNow } : await db.Customers.FindAsync(id);
        if (customer is null)
        {
            return null;
        }

        input.ApplyTo(customer);
        if (id is null)
        {
            db.Customers.Add(customer);
        }

        await db.SaveChangesAsync();
        return customer;
    }
}

public class CustomerInput
{
    [Display(Name = "Ім'я та прізвище або назва організації")]
    [Required(ErrorMessage = "Вкажіть ім'я або назву.")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    public string? FullName { get; set; }

    [Display(Name = "Телефон (необов'язково)")]
    [StringLength(30, ErrorMessage = "Не більше {1} символів.")]
    [Phone(ErrorMessage = "Перевірте номер телефону.")]
    public string? Phone { get; set; }

    [Display(Name = "Email (необов'язково)")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    [EmailAddress(ErrorMessage = "Перевірте адресу email.")]
    public string? Email { get; set; }

    [Display(Name = "Примітки (необов'язково)")]
    [StringLength(500, ErrorMessage = "Не більше {1} символів.")]
    public string? Notes { get; set; }

    public static CustomerInput From(Customer customer) => new()
    {
        FullName = customer.FullName,
        Phone = customer.Phone,
        Email = customer.Email,
        Notes = customer.Notes,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(Customer customer)
    {
        customer.FullName = FullName!.Trim();
        customer.Phone = Clean(Phone);
        customer.Email = Clean(Email);
        customer.Notes = Clean(Notes);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
