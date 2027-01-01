using KnockTrail.Api;
using KnockTrail.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("KnockTrail")
    ?? throw new InvalidOperationException("The connection string 'KnockTrail' is missing.");

// Register the types once. ASP.NET Core creates new ones for each request.
builder.Services.AddDbContext<KnockTrailDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<DatabaseStatusReader>();

var app = builder.Build();

app.MapStatusEndpoint();

app.Run();
