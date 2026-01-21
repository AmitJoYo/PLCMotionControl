using MQTTnet;
using MQTTnet.Client;
using System.Text;

namespace MotionControl.Core.Services
{
    public class MqttSnifferService : IDisposable
    {
        private IMqttClient? _mqttClient;
        private readonly MqttFactory _mqttFactory;
        private bool _isConnected;

        public event EventHandler<MqttApplicationMessage>? OnFullMessageReceived;
        public event EventHandler<(string Topic, string Payload)>? OnMessageReceived;
        public event EventHandler<string>? OnLog;

        public MqttSnifferService()
        {
            _mqttFactory = new MqttFactory();
        }

        public async Task StartAsync(string host = "localhost", int port = 1883)
        {
            try
            {
                _mqttClient = _mqttFactory.CreateMqttClient();

                var mqttClientOptions = new MqttClientOptionsBuilder()
                    .WithTcpServer(host, port)
                    .WithClientId($"MotionControl_Sniffer_{Guid.NewGuid()}")
                    .Build();

                _mqttClient.ApplicationMessageReceivedAsync += HandleMessageReceived;
                _mqttClient.ConnectedAsync += HandleConnected;
                _mqttClient.DisconnectedAsync += HandleDisconnected;

                OnLog?.Invoke(this, $"Sniffer connecting to {host}:{port}...");
                await _mqttClient.ConnectAsync(mqttClientOptions, CancellationToken.None);
            }
            catch (Exception ex)
            {
                OnLog?.Invoke(this, $"Sniffer connection failed: {ex.Message}");
            }
        }

        private async Task HandleConnected(MqttClientConnectedEventArgs arg)
        {
            _isConnected = true;
            OnLog?.Invoke(this, "Sniffer connected. Subscribing to all topics (#)...");

            var mqttSubscribeOptions = _mqttFactory.CreateSubscribeOptionsBuilder()
                .WithTopicFilter(f => f.WithTopic("#"))
                .Build();

            await _mqttClient!.SubscribeAsync(mqttSubscribeOptions, CancellationToken.None);
            OnLog?.Invoke(this, "Sniffer subscribed to #");
        }

        private Task HandleDisconnected(MqttClientDisconnectedEventArgs arg)
        {
            _isConnected = false;
            OnLog?.Invoke(this, "Sniffer disconnected");
            return Task.CompletedTask;
        }

        private Task HandleMessageReceived(MqttApplicationMessageReceivedEventArgs arg)
        {
            var topic = arg.ApplicationMessage.Topic;
            var payload = Encoding.UTF8.GetString(arg.ApplicationMessage.PayloadSegment);

            OnMessageReceived?.Invoke(this, (topic, payload));
            OnFullMessageReceived?.Invoke(this, arg.ApplicationMessage);
            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            if (_mqttClient != null)
            {
                if (_isConnected)
                {
                    await _mqttClient.DisconnectAsync();
                }
                _mqttClient.Dispose();
                _mqttClient = null;
            }
        }

        public void Dispose()
        {
            if (_mqttClient != null)
            {
                try 
                {
                    // Ensure we disconnect gracefully
                    if (_isConnected)
                    {
                        // Run on background thread to avoid UI deadlocks
                        Task.Run(async () => 
                        {
                            try { await _mqttClient.DisconnectAsync(); } catch { }
                        }).Wait(1000);
                    }
                    _mqttClient.Dispose();
                }
                catch { }
                _mqttClient = null;
            }
        }

        public async Task PublishAsync(string topic, string payload)
        {
            if (_mqttClient != null && _isConnected)
            {
                var message = new MqttApplicationMessageBuilder()
                    .WithTopic(topic)
                    .WithPayload(payload)
                    .Build();

                await _mqttClient.PublishAsync(message, CancellationToken.None);
            }
        }

        public async Task PublishMessageAsync(MqttApplicationMessage originalMessage, string newTopic)
        {
            if (_mqttClient != null && _isConnected)
            {
                var builder = new MqttApplicationMessageBuilder()
                    .WithTopic(newTopic)
                    .WithPayload(originalMessage.PayloadSegment)
                    .WithQualityOfServiceLevel(originalMessage.QualityOfServiceLevel)
                    .WithRetainFlag(originalMessage.Retain);

                if (originalMessage.UserProperties != null)
                {
                    foreach (var prop in originalMessage.UserProperties)
                    {
                        builder.WithUserProperty(prop.Name, prop.Value);
                    }
                }

                if (originalMessage.CorrelationData != null)
                {
                    OnLog?.Invoke(this, $"[DEBUG] Forwarding CorrelationData: {BitConverter.ToString(originalMessage.CorrelationData)}");
                    builder.WithCorrelationData(originalMessage.CorrelationData);
                }
                else
                {
                    OnLog?.Invoke(this, "[DEBUG] No CorrelationData found in original message.");
                }

                if (originalMessage.ResponseTopic != null)
                {
                    builder.WithResponseTopic(originalMessage.ResponseTopic);
                }

                if (originalMessage.ContentType != null)
                {
                    builder.WithContentType(originalMessage.ContentType);
                }

                await _mqttClient.PublishAsync(builder.Build(), CancellationToken.None);
            }
        }
    }
}
