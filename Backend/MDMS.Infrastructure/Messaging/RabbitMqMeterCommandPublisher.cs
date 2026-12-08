using System.Text.Json;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MDMS.Infrastructure.Messaging;

public class RabbitMqMeterCommandPublisher : IMeterCommandPublisher
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqMeterCommandPublisher> _logger;

    public RabbitMqMeterCommandPublisher(
        IOptions<RabbitMqSettings> settings,
        ILogger<RabbitMqMeterCommandPublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Guid>> PublishCommandsAsync(
        IReadOnlyCollection<MeterCommandMessage> messages,
        CancellationToken cancellationToken = default)
    {
        if (messages.Count == 0)
            return Array.Empty<Guid>();

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: _settings.CommandQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var publishedIds = new List<Guid>(messages.Count);

        foreach (var message in messages)
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(message);
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = message.CommandId.ToString()
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _settings.CommandQueueName,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            publishedIds.Add(message.CommandId);
        }

        _logger.LogInformation(
            "Published {PublishedCount} meter command message(s) to RabbitMQ queue {QueueName}.",
            publishedIds.Count,
            _settings.CommandQueueName);

        return publishedIds;
    }
}
