using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SafeVault.Web.Data;

/// <summary>
/// Entity Framework Core store for ASP.NET Core Identity accounts.
/// Profile lookup data remains in the dedicated SQLite repository.
/// </summary>
public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}
