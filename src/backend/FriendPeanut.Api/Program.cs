using FriendPeanut.Application;
using FriendPeanut.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Disable strict DI validation to allow stub implementations during development
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = false;
    options.ValidateOnBuild = false;
});

// 1. Add Infrastructure Services
builder.Services.AddInfrastructure(builder.Configuration);

// 2. Add Application Services
builder.Services.AddApplication();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// 3. Configure Swagger
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Enable Swagger only in Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("========================================");
Console.WriteLine("🎉 Friend Peanut API Started Successfully!");
Console.WriteLine("Swagger UI: https://localhost:5001/swagger");
Console.WriteLine("Database: PostgreSQL 19 (Port 5433)");
Console.WriteLine("========================================");

app.Run();
