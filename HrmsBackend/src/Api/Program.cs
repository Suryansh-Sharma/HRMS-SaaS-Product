using Hrms.Api;
using Hrms.Shared.Contracts;
using Hrms.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("Hrms")
    ?? throw new InvalidOperationException("Connection string 'Hrms' is missing.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

builder.Services.AddHrmsModules();

builder.Services.AddScoped<ICurrentUser, DevCurrentUser>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/", () => "Welcome to the HRMS API!")
    .WithName("GetRoot")
    .WithOpenApi();

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("GetHealthCheck")
    .WithOpenApi();

app.Run();
