using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SafeVault.Web.Data;
using SafeVault.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.Configure<AdminProvisioningOptions>(
    builder.Configuration.GetSection(AdminProvisioningOptions.SectionName));

var profileConnectionString = SqliteConnectionStringResolver.Resolve(
    builder.Configuration.GetConnectionString("SafeVault"),
    builder.Environment.ContentRootPath);

var identityConnectionString = SqliteConnectionStringResolver.Resolve(
    builder.Configuration.GetConnectionString("Identity") ?? "Data Source=App_Data/safevault-identity.db",
    builder.Environment.ContentRootPath);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(identityConnectionString));

builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = RegisterPasswordPolicy.RequiredLength;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredUniqueChars = 4;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
        policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin));
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "SafeVault.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddSingleton(sp =>
    new SqliteUserProfileRepository(
        profileConnectionString,
        sp.GetRequiredService<ILogger<SqliteUserProfileRepository>>()));
builder.Services.AddSingleton<IUserProfileRepository>(sp =>
    sp.GetRequiredService<SqliteUserProfileRepository>());

builder.Services.AddSingleton(sp =>
{
    var schemaPath = ResolveSchemaPath(builder.Environment);
    return new SqliteDatabaseInitializer(
        profileConnectionString,
        schemaPath,
        sp.GetRequiredService<ILogger<SqliteDatabaseInitializer>>());
});

builder.Services.AddScoped<IdentityRoleInitializer>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

SqliteConnectionStringResolver.EnsureDatabaseDirectoryExists(identityConnectionString);
await using (var scope = app.Services.CreateAsyncScope())
{
    var identityDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await identityDb.Database.EnsureCreatedAsync();
    await scope.ServiceProvider.GetRequiredService<IdentityRoleInitializer>().InitializeAsync();
}

await app.Services.GetRequiredService<SqliteDatabaseInitializer>().InitializeAsync();

app.Run();

static string ResolveSchemaPath(IHostEnvironment environment)
{
    var outputPath = Path.Combine(AppContext.BaseDirectory, "database.sql");
    if (File.Exists(outputPath))
    {
        return outputPath;
    }

    var contentRootPath = Path.Combine(environment.ContentRootPath, "database.sql");
    if (File.Exists(contentRootPath))
    {
        return contentRootPath;
    }

    return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "database.sql"));
}

internal static class RegisterPasswordPolicy
{
    public const int RequiredLength = 12;
}

public partial class Program;
