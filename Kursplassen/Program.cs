using Kursplassen.Data;
using Kursplassen.Models;
using Kursplassen.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddDbContext<KursplassenDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("Kursplassen")
                           ?? throw new InvalidOperationException(
                               "Configure the 'Kursplassen' connection string before using the database.");

    options.UseMySQL(connectionString);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();