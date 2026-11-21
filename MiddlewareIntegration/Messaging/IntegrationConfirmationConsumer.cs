
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MiddlewareIntegration.Messaging;

public class IntegrationConfirmationConsumer : BackgroundService
{
    private readonly RabbitMqConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;

    public IntegrationConfirmationConsumer(
        RabbitMqConnection connection,
        IServiceScopeFactory scopeFactory)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var connection = await _connection.GetConnectionAsync();

        await using var channel = await connection.CreateChannelAsync();

        const string queueName = "integration-audit-queue";

        await channel.QueueDeclareAsync(
            queue: queueName,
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
            try
            {
                var body = Encoding.UTF8.GetString(
                    eventArgs.Body.ToArray());

                var confirmation =
                    JsonSerializer.Deserialize<IntegrationConfirmationDto>(body);

                if (confirmation == null)
                    throw new InvalidOperationException(
                        "Invalid integration confirmation.");

                using var scope = _scopeFactory.CreateScope();

                var auditService = scope.ServiceProvider
                    .GetRequiredService<IntegrationAuditService>();

                var status = confirmation.AckCode switch
                {
                    "AA" => IntegrationStatus.Completed,
                    "AE" => IntegrationStatus.Failed,
                    "AR" => IntegrationStatus.Failed,
                    _ => throw new InvalidOperationException(
                        $"Unknown ACK code: {confirmation.AckCode}")
                };

                await auditService.UpdateStatusAsync(
                    confirmation.MessageId,
                    status,
                    confirmation.ErrorMessage);

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                Console.WriteLine(
                    $"Audit updated: {confirmation.MessageId} - {status}");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Confirmation processing error: {ex.Message}");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine(
            "Middleware is listening to integration-audit-queue...");

        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}
