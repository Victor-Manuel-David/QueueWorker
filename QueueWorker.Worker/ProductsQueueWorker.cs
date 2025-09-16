using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;       // GetRequiredService
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Messages;

namespace QueueWorker.Worker;   // ← déjalo así

public class ProductsQueueWorker : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly IServiceProvider _sp;
    private readonly ILogger<ProductsQueueWorker> _logger;
    private ServiceBusProcessor? _processor;

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public ProductsQueueWorker(
        ServiceBusClient client,
        IServiceProvider sp,
        ILogger<ProductsQueueWorker> logger,
        Microsoft.Extensions.Configuration.IConfiguration cfg)
    {
        _client = client;
        _sp = sp;
        _logger = logger;

        var queueName = cfg["ServiceBus:QueueName"] ?? "products-queue";

        _processor = _client.CreateProcessor(queueName, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1
        });
        _processor.ProcessMessageAsync += OnMessageAsync;
        _processor.ProcessErrorAsync += OnErrorAsync;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("QueueWorker started. Listening for messages...");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_processor is not null)
                {
                    _logger.LogInformation("🔄 Attempting to start Service Bus processor...");
                    await _processor.StartProcessingAsync(stoppingToken);
                    
                    // Mantener el servicio activo mientras no se cancele
                    await Task.Delay(Timeout.Infinite, stoppingToken);
                }
            }
            catch (Azure.Messaging.ServiceBus.ServiceBusException sbEx) when (sbEx.Reason == Azure.Messaging.ServiceBus.ServiceBusFailureReason.ServiceCommunicationProblem)
            {
                _logger.LogWarning("⚠️ Service Bus connection issue. Retrying in 30 seconds...");
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error in QueueWorker. Retrying in 60 seconds...");
                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }
    }

    private async Task OnMessageAsync(ProcessMessageEventArgs args)
    {
        var body = args.Message.Body.ToString();

        try
        {
            var msg = JsonSerializer.Deserialize<ProductPublishedMessage>(body, _json);
            if (msg is null)
            {
                _logger.LogWarning("⚠️ Could not deserialize message. MessageId={MessageId}", args.Message.MessageId);
                await args.DeadLetterMessageAsync(args.Message, "DeserializationError", "Invalid body");
                return;
            }

            using var scope = _sp.CreateScope();
            var upserter = scope.ServiceProvider
                .GetRequiredService<QueueWorker.Infrastructure.ProductUpsertService>(); 

            await upserter.UpsertAsync(msg, args.CancellationToken);

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
            _logger.LogInformation("✔️ Completed message: MessageId={MessageId} CorrelationId={CorrelationId}",
                args.Message.MessageId, args.Message.CorrelationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error processing message. MessageId={MessageId} CorrelationId={CorrelationId}",
                args.Message.MessageId, args.Message.CorrelationId);

            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task OnErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "ServiceBus error in {EntityPath}. ErrorSource={ErrorSource}", args.EntityPath, args.ErrorSource);
        return Task.CompletedTask;
    }
}
