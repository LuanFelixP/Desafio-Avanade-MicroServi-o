using RabbitMQ.Client;
using SalesService.Models;
using System.Text;
using System.Text.Json;

namespace SalesService.Events
{
    public static class PublishOrderCreatedEvent
    {
        public static void Execute(Order order)
        {
            if (order == null) return; // Evita erro se o pedido for nulo

            // Configura a fábrica de conexões para RabbitMQ
            var factory = new ConnectionFactory()
            {
                HostName = "localhost", // ou "rabbitmq" se estiver usando Docker
                DispatchConsumersAsync = true // para consumidores assíncronos
            };

            // Conexão e canal usando 'using' para liberar recursos automaticamente
            using (var connection = factory.CreateConnection())
            using (var channel = connection.CreateModel())
            {
                // Declara o exchange do tipo Fanout
                channel.ExchangeDeclare(
                    exchange: "orders.exchange",
                    type: ExchangeType.Fanout,
                    durable: true
                );

                // Serializa o pedido para JSON
                var json = JsonSerializer.Serialize(order);

                // Converte para bytes
                var body = Encoding.UTF8.GetBytes(json ?? string.Empty);

                // Publica a mensagem
                channel.BasicPublish(
                    exchange: "orders.exchange",
                    routingKey: "",
                    basicProperties: null,
                    body: body
                );
            }
        }
    }
}
