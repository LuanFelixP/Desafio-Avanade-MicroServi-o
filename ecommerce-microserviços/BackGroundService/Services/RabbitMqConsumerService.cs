using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StockService.Data;
using StockService.Events;
using System.Text;
using System.Text.Json;

namespace StockService.Services
{
    public class RabbitMqConsumerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        public RabbitMqConsumerService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory() { HostName = "localhost" }; // ou "rabbitmq" no container
            var connection = factory.CreateConnection();
            var channel = connection.CreateModel();

            // Declara o exchange
            channel.ExchangeDeclare("orders.exchange", ExchangeType.Fanout, durable: true);

            // Cria fila temporária e vincula ao exchange
            var queueName = channel.QueueDeclare().QueueName;
            channel.QueueBind(queueName, "orders.exchange", "");

            var consumer = new EventingBasicConsumer(channel);

            consumer.Received += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var evt = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

                if (evt != null)
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    foreach (var item in evt.Items)
                    {
                        var product = await db.Products.FindAsync(item.ProductId);
                        if (product != null)
                        {
                            product.Stock -= item.Quantity;
                            if (product.Stock < 0) product.Stock = 0;
                        }
                    }

                    await db.SaveChangesAsync();
                }
            };

            channel.BasicConsume(queueName, autoAck: true, consumer: consumer);

            return Task.CompletedTask;
        }
    }
}
