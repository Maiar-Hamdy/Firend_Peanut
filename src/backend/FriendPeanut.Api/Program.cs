using FriendPeanut.Api.Middleware;
using FriendPeanut.Application;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Seed;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options => {
    options.ValidateScopes = false;
    options.ValidateOnBuild = false;
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddControllers().AddJsonOptions(opt => {
    opt.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => {
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Friend Peanut API", Version = "v3.0.0" });
});
builder.Services.AddCors(opt => opt.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment()) {
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Friend Peanut API v3.0.0"));
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Seed Database
using (var scope = app.Services.CreateScope()) {
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

Console.WriteLine("\n╔══════════════════════════════════════════════════════════════════════╗");
Console.WriteLine("║  🥜 FRIEND PEANUT API v3.0.0 (Production Ready)                     ║");
Console.WriteLine("║  Clean Architecture | CQRS | PostgreSQL 19                          ║");
Console.WriteLine("╠══════════════════════════════════════════════════════════════════════╣");
Console.WriteLine("║  📖 Swagger UI:  http://localhost:5185/swagger                      ║");
Console.WriteLine("║  🏥 Health:      http://localhost:5185/api/v1/health                ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════════════╝\n");

app.Run();
