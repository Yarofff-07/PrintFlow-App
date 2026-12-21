using Microsoft.AspNetCore.Identity;

namespace PrintFlow.Models.Entities;

/// <summary>A staff member who can sign in to PrintFlow.</summary>
public class AppUser : IdentityUser
{
    public required string FullName { get; set; }
}
