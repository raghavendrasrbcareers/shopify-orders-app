using Azure.Messaging.ServiceBus;
using System.Text;

public class ServiceBusPublisher
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;

    public ServiceBusPublisher(IConfiguration config)
    {
        var connectionString = config["ServiceBus:ConnectionString"];
        var queueName = config["ServiceBus:QueueName"];

        _client = new ServiceBusClient(connectionString);
        _sender = _client.CreateSender(queueName);
    }

    public async Task SendMessageAsync(string message, string topic)
    {
        var serviceBusMessage = new ServiceBusMessage(message);
        serviceBusMessage.ApplicationProperties["topic"] = topic;

        await _sender.SendMessageAsync(serviceBusMessage);
    }
}
