using System.Text.Json.Serialization;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.OpenApi;
using MemeCoinExchange.Features.Admin;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using MemeCoinExchange.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ExchangeDbContext>((services, options) =>
    options.UseSqlite(services.GetRequiredService<IConfiguration>().GetConnectionString("Exchange")));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Meme Coin Exchange";
        return Task.CompletedTask;
    });
    // So a build on Windows writes the same exchange.json as everywhere else.
    options.AddSchemaTransformer<LfLineEndings>();
    options.AddOperationTransformer<LfLineEndings>();
});
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<HoldingService>();
builder.Services.AddScoped<PortfolioService>();
builder.Services.AddScoped<CoinService>();
builder.Services.AddScoped<PriceSeriesService>();
builder.Services.AddScoped<RecordedReserveService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderHistoryService>();
builder.Services.AddScoped<ExchangeSeeder>();

var app = builder.Build();

if (args is [ResetCommand.Verb])
{
    return await ResetCommand.RunAsync(app.Services);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var api = app.MapGroup("/api");
api.MapUsersEndpoints();
api.MapCoinsEndpoints();
api.MapAdminEndpoints();
api.MapOrdersEndpoints();
api.MapPortfolioEndpoints();
api.MapFallback(() => TypedResults.NotFound());

// In production the API serves the web app's build. In development SpaProxy hands the browser to Vite.
if (!app.Environment.IsDevelopment())
{
    app.UseStaticFiles();
    app.MapFallbackToFile("index.html");
}

await app.RunAsync();
return 0;
