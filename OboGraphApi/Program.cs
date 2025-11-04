using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using OboGraphApi.Services;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// Explicitly add appsettings.Local.json
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Get configuration values with validation
var tenantId = builder.Configuration["AzureAd:TenantId"];
var clientId = builder.Configuration["AzureAd:ClientId"];

if (string.IsNullOrEmpty(tenantId) || tenantId.Contains("{"))
{
    throw new InvalidOperationException("AzureAd:TenantId is not configured properly in appsettings.Local.json");
}

if (string.IsNullOrEmpty(clientId) || clientId.Contains("{"))
{
    throw new InvalidOperationException("AzureAd:ClientId is not configured properly in appsettings.Local.json");
}

// Configure JWT Bearer Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = $"https://login.microsoftonline.com/{tenantId}";
        options.Audience = clientId;
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true
        };
    });

builder.Services.AddAuthorization();

// Register HttpClient for API calls
builder.Services.AddHttpClient();

// Register JobManager as singleton
builder.Services.AddSingleton<JobManager>();

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

