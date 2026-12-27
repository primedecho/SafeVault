using SafeVault.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

var connectionString = SqliteConnectionStringResolver.Resolve(
    builder.Configuration.GetConnectionString("SafeVault"),
    builder.Environment.ContentRootPath);

builder.Services.AddSingleton(sp =>
    new SqliteUserProfileRepository(
        connectionString,
        sp.GetRequiredService<ILogger<SqliteUserProfileRepository>>()));
builder.Services.AddSingleton<IUserProfileRepository>(sp =>
    sp.GetRequiredService<SqliteUserProfileRepository>());

builder.Services.AddSingleton(sp =>
{
    var schemaPath = ResolveSchemaPath(builder.Environment);
    return new SqliteDatabaseInitializer(
        connectionString,
        schemaPath,
        sp.GetRequiredService<ILogger<SqliteDatabaseInitializer>>());
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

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

public partial class Program;
