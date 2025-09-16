using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using ProductsApi.Infrastructure.Persistence;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog();

// EF Core (misma BD que ProductsApi) - CORREGIDO: usar DefaultConnection
builder.Services.AddDbContext<ProductsDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Service Bus client - CORREGIDO: usar la configuración correcta
builder.Services.AddSingleton<ServiceBusClient>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("ServiceBus") 
        ?? builder.Configuration["ServiceBus:ConnectionString"];
    
    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException("ServiceBus connection string not found in configuration");
    }
    
    return new ServiceBusClient(connectionString);
});

// Infra
builder.Services.AddScoped<QueueWorker.Infrastructure.ProductUpsertService>();

// Hosted service
builder.Services.AddHostedService<QueueWorker.Worker.ProductsQueueWorker>();

var host = builder.Build();

try
{
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}