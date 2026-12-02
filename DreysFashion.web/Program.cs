using DreysFashion.web.Components;
using DreysFashion.web.Data;
using DreysFashion.web.Endpoints;
using DreysFashion.web.Models;
using DreysFashion.web.Services;
using DreysFashion.web.Services.Implementation;
using DreysFashion.web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(
//        builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            // Retry temporary Azure SQL connection failures.
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
        }));


// Register ASP.NET Core Identity.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddAuthorization();



// Register application services for dependency injection
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IMeasurementService, MeasurementService>();
builder.Services.AddScoped<ITailoringService, TailoringService>();
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<EmailTemplateService>();

//builder.Services.AddScoped<HttpClient>();

//paystack
builder.Services.Configure<PaystackSettings>(
    builder.Configuration.GetSection("Paystack"));

builder.Services.AddHttpClient<IPaymentService, PaystackPaymentService>();



var app = builder.Build();

//using (var scope = app.Services.CreateScope())
//{
//    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
//}


using (var scope = app.Services.CreateScope())
{
    var retryCount = 5;

    for (var attempt = 1; attempt <= retryCount; attempt++)
    {
        try
        {
            await IdentitySeeder.SeedAsync(scope.ServiceProvider);
            break;
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
            when (attempt < retryCount)
        {
            Console.WriteLine(
                $"Database connection failed during seeding. " +
                $"Retry {attempt} of {retryCount}. Error: {ex.Message}");

            await Task.Delay(TimeSpan.FromSeconds(10));
        }
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAccountEndpoints();
app.MapPaymentEndpoints();

app.Run();
