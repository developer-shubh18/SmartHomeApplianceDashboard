using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using SmartHome.Application.Interfaces;

namespace SmartHome.Infrastructure.IoT.Mqtt;

public class MqttIngestionWorker : BackgroundService
{
    private readonly MqttOptions _options;
    private readonly IRealtimeNotifier _notifier;
    private readonly ILogger<MqttIngestionWorker> _logger;

    public MqttIngestionWorker(
        IOptions<MqttOptions> options,
        IRealtimeNotifier notifier,
        ILogger<MqttIngestionWorker> logger)
    {
        _options = options.Value;
        _notifier = notifier;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("MQTT Ingestion Worker is disabled in configuration.");
            return;
        }

        var factory = new MqttFactory();
        using var client = factory.CreateMqttClient();

        var clientOptions = new MqttClientOptionsBuilder()
            .WithTcpServer(_options.Host, _options.Port)
            .WithClientId(_options.ClientId)
            .WithCleanSession();

        if (!string.IsNullOrEmpty(_options.Username))
        {
            clientOptions.WithCredentials(_options.Username, _options.Password);
        }

        client.ApplicationMessageReceivedAsync += async e =>
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            _logger.LogDebug("Received MQTT message on topic {Topic}: {Payload}", e.ApplicationMessage.Topic, payload);

            if (MqttPayloadParser.TryParseTelemetry(payload, out var telemetry, out var error) && telemetry is not null)
            {
                await _notifier.NotifyTelemetryReceivedAsync(telemetry, stoppingToken);
            }
            else
            {
                _logger.LogWarning("Failed to parse MQTT message on {Topic}: {Error}", e.ApplicationMessage.Topic, error);
            }
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    _logger.LogInformation("Connecting to MQTT Broker at {Host}:{Port}...", _options.Host, _options.Port);
                    await client.ConnectAsync(clientOptions.Build(), stoppingToken);
                    await client.SubscribeAsync(_options.TelemetryTopic, cancellationToken: stoppingToken);
                    _logger.LogInformation("Subscribed to MQTT topic: {Topic}", _options.TelemetryTopic);
                }

                await Task.Delay(5000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("MQTT Broker connection error: {Message}. Retrying in 10 seconds...", ex.Message);
                await Task.Delay(10000, stoppingToken);
            }
        }

        if (client.IsConnected)
        {
            await client.DisconnectAsync(cancellationToken: CancellationToken.None);
        }
    }
}
