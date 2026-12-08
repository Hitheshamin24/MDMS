using System.Text.Json;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MDMS.Worker;

public class MeterCommandWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<MeterCommandWorker> _logger;

    public MeterCommandWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> settings,
        ILogger<MeterCommandWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "MDMS Worker starting. Target RabbitMQ host={Host}:{Port}, queue={QueueName}, maxRetries={MaxRetries}.",
            _settings.HostName,
            _settings.Port,
            _settings.CommandQueueName,
            _settings.MaxRetries);

        while (!stoppingToken.IsCancellationRequested)
        {
            IConnection? connection = null;
            IChannel? channel = null;

            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _settings.HostName,
                    Port = _settings.Port,
                    UserName = _settings.UserName,
                    Password = _settings.Password,
                    VirtualHost = _settings.VirtualHost
                };

                connection = await factory.CreateConnectionAsync(stoppingToken);
                channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: _settings.CommandQueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: 1,
                    global: false,
                    cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, eventArgs) =>
                {
                    await HandleMessageAsync(channel, eventArgs, stoppingToken);
                };

                var consumerTag = await channel.BasicConsumeAsync(
                    queue: _settings.CommandQueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                _logger.LogInformation(
                    "Connected to RabbitMQ and consuming queue {QueueName} (consumerTag={ConsumerTag}).",
                    _settings.CommandQueueName,
                    consumerTag);

                while (!stoppingToken.IsCancellationRequested && connection.IsOpen && channel.IsOpen)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }

                if (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning("RabbitMQ connection or channel closed unexpectedly. Reconnecting in 5 seconds...");
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("MDMS Worker received shutdown signal.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MDMS Worker RabbitMQ listener. Retrying in 5 seconds...");
            }
            finally
            {
                await CloseQuietlyAsync(channel, connection);
            }

            if (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("MDMS Worker stopped gracefully.");
    }

    private async Task HandleMessageAsync(
        IChannel channel,
        BasicDeliverEventArgs eventArgs,
        CancellationToken stoppingToken)
    {
        MeterCommandMessage? message = null;

        try
        {
            message = JsonSerializer.Deserialize<MeterCommandMessage>(eventArgs.Body.Span);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deserialize meter command message (deliveryTag={DeliveryTag}). Discarding.", eventArgs.DeliveryTag);
            await SafeAckAsync(channel, eventArgs.DeliveryTag);
            return;
        }

        if (message is null || message.CommandId == Guid.Empty)
        {
            _logger.LogWarning("Received empty or invalid meter command message (deliveryTag={DeliveryTag}). Discarding.", eventArgs.DeliveryTag);
            await SafeAckAsync(channel, eventArgs.DeliveryTag);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<IMeterCommandProcessor>();

            var outcome = await processor.ProcessAsync(message, _settings.MaxRetries, stoppingToken);

            if (outcome == CommandProcessOutcome.RetryableFailure)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                await SafeNackAsync(channel, eventArgs.DeliveryTag, requeue: true);
            }
            else
            {
                await SafeAckAsync(channel, eventArgs.DeliveryTag);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            await SafeNackAsync(channel, eventArgs.DeliveryTag, requeue: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unhandled exception while processing command {CommandId}. Re-queuing message.",
                message.CommandId);
            await SafeNackAsync(channel, eventArgs.DeliveryTag, requeue: true);
        }
    }

    private async Task SafeAckAsync(IChannel channel, ulong deliveryTag)
    {
        try
        {
            if (channel.IsOpen)
                await channel.BasicAckAsync(deliveryTag, multiple: false, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to ACK deliveryTag {DeliveryTag}.", deliveryTag);
        }
    }

    private async Task SafeNackAsync(IChannel channel, ulong deliveryTag, bool requeue)
    {
        try
        {
            if (channel.IsOpen)
                await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to NACK deliveryTag {DeliveryTag}.", deliveryTag);
        }
    }

    private static async Task CloseQuietlyAsync(IChannel? channel, IConnection? connection)
    {
        if (channel is not null)
        {
            try
            {
                if (channel.IsOpen)
                    await channel.CloseAsync();
                await channel.DisposeAsync();
            }
            catch
            {
                // Ignore cleanup errors during shutdown/reconnect.
            }
        }

        if (connection is not null)
        {
            try
            {
                if (connection.IsOpen)
                    await connection.CloseAsync();
                await connection.DisposeAsync();
            }
            catch
            {
                // Ignore cleanup errors during shutdown/reconnect.
            }
        }
    }
}
