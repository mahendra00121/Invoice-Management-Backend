using System;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using InvoiceManagement.API.Data;
using InvoiceManagement.API.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Custom .env File Parsing Helper ---
// Automatically loads .env configuration values into System Environment Variables
var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFilePath))
{
    foreach (var line in File.ReadAllLines(envFilePath))
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
        
        var parts = line.Split('=', 2);
        if (parts.Length == 2)
        {
            var envKey = parts[0].Trim();
            var envVal = parts[1].Trim();
            // Remove wrapping double quotes if present
            if (envVal.StartsWith("\"") && envVal.EndsWith("\""))
            {
                envVal = envVal.Substring(1, envVal.Length - 2);
            }
            Environment.SetEnvironmentVariable(envKey, envVal);
        }
    }
}

// Retrieve critical configuration variables from Environment
var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET") 
    ?? "super-secret-jwt-key-for-invoice-management-workspace-security";

var portStr = Environment.GetEnvironmentVariable("PORT") ?? "5000";
int.TryParse(portStr, out int apiPort);
if (apiPort == 0) apiPort = 5000;

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddScoped<IEmailService, EmailService>();

// Configure Entity Framework Core with Microsoft SQL Server
builder.Services.AddDbContext<InvoiceDbContext>(options =>
    options.UseSqlServer(connectionString, sqlServerOptions =>
    {
        // Enforce SQL Server connection best practices
        sqlServerOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
    }));

// Configure CORS for Next.js frontend accessibility
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configure JWT Bearer Authentication
var key = Encoding.UTF8.GetBytes(jwtSecret);
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Disable HTTPS requirement for simplified local developer runs
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// --- Execute Database Seeding Flow at App Boot ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<InvoiceDbContext>();
        DbInitializer.Initialize(context);
        Console.WriteLine("[DB INITIALIZATION SUCCESS] Database successfully initialized and seeded!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[DB INITIALIZATION ERROR] Failed to seed database: {ex.Message}");
    }
}

// Bind to dynamically loaded environment port
app.Run($"http://localhost:{apiPort}");
