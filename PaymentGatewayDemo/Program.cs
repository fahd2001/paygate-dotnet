using Microsoft.EntityFrameworkCore;
using PaymentGatewayDemo.Contracts;
using PaymentGatewayDemo.Data;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Processor;
using PaymentGatewayDemo.Services;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// Stripe configuration
builder.Services.Configure<StripeSettings>(
    builder.Configuration.GetSection("Stripe"));

StripeConfiguration.ApiKey =
    builder.Configuration["Stripe:SecretKey"];

// Entity Framework Core + SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Dependency Injection
builder.Services.AddScoped<PaymentProcessor>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<IPaymentGateway, StripeService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Allow wwwroot (HTML / JS / CSS)
builder.Services.AddDirectoryBrowser();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers();

// Default page
app.MapFallbackToFile("index.html");

app.Run();
