using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Infrastructure;
using PrintFlow.Models.Entities;
using Microsoft.Extensions.Hosting.WindowsServices;
using PrintFlow.Services.Backup;
using PrintFlow.Services.Customers;
using PrintFlow.Services.Files;
using PrintFlow.Services.Identity;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Materials;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Queue;
using PrintFlow.Services.Statistics;
using PrintFlow.Services.Pricing;
using PrintFlow.Services.Printers;

// As a Windows service the working folder is System32, so files are looked up next to the program.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null,
});
builder.Host.UseWindowsService(options => options.ServiceName = "PrintFlow");

var storage = builder.Configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>() ?? new StorageOptions();
builder.Services.AddSingleton(storage);
builder.Logging.AddProvider(new FileLoggerProvider(storage.GetLogsDirectory()));
var connectionString = new SqliteConnectionStringBuilder { DataSource = storage.GetDatabasePath() }.ToString();
// Orders load several collections at once; separate queries avoid multiplying rows.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString, sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddIdentityCore<AppUser>(options =>
    {
        // Length matters more than character classes, so only the length is enforced.
        options.Password.RequiredLength = StaffAccountService.MinPasswordLength;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddErrorDescriber<UkrainianIdentityErrorDescriber>();
builder.Services.AddScoped<StaffAccountService>();
builder.Services.AddScoped<PrinterService>();
builder.Services.AddScoped<MaterialService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PrintJobService>();
builder.Services.AddScoped<StatisticsService>();
builder.Services.AddScoped<ModelFileService>();
builder.Services.AddSingleton<ModelFileStorage>();
builder.Services.AddScoped<PricingSettingsService>();
builder.Services.AddSingleton<BackupService>();
builder.Services.AddHostedService<DailyBackupService>();

// Every page requires a signed-in user unless it explicitly allows anonymous access.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRazorPages().AddMvcOptions(options =>
{
    options.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());
    options.ModelBindingMessageProvider.UseUkrainian();
});

var app = builder.Build();

Directory.CreateDirectory(storage.GetDataDirectory());
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// "--seed-demo" fills an empty database with demonstration data and exits.
if (args.Contains("--seed-demo"))
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    Console.WriteLine(await DemoData.SeedAsync(app.Services));
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Empty error responses, such as 404 or a refused upload, get a page that explains them.
app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");

app.UseHttpsRedirection();

// The interface is Ukrainian only, so the browser language is ignored.
var culture = CultureInfo.GetCultureInfo("uk-UA");
app.UseRequestLocalization(options =>
{
    options.DefaultRequestCulture = new(culture);
    options.SupportedCultures = [culture];
    options.SupportedUICultures = [culture];
    options.RequestCultureProviders.Clear();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
