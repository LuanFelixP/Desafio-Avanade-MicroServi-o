using Microsoft.AspNetCore.Mvc;
using RabbitMQ.Client;
using SalesService.Models;
using SalesService.Repositories;
using System.Text;
using System.Text.Json;

namespace SalesService.Controllers
{
    public static class CreateOrder
    {
        public static async Task<IActionResult> Execute(Order order, IOrderRepository orderRepository)
        {
            if (order == null)
                return new BadRequestObjectResult("Pedido inválido.");

            try
            {
                // Salva o pedido no banco
                await orderRepository.AddAsync(order);
                await orderRepository.SaveChangesAsync();

                // Publica o evento no RabbitMQ
                PublishOrderCreatedEvent(order);

                // Retorna 201 Created com o pedido criado
                return new CreatedResult($"/api/order/{order.Id}", order);
            }
            catch (Exception ex)
            {
                // Log de erro
                Console.WriteLine($"Erro ao criar pedido: {ex.Message}");

                return new ObjectResult("Ocorreu um erro ao processar o pedido.") { StatusCode = 500 };
            }
        }

        private static void PublishOrderCreatedEvent(Order order)
        {
            if (order == null) return;

            var factory = new ConnectionFactory
            {
                HostName = "localhost", // ou "rabbitmq" se estiver no Docker
                DispatchConsumersAsync = true
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.ExchangeDeclare(
                exchange: "orders.exchange",
                type: ExchangeType.Fanout,
                durable: true
            );

            var json = JsonSerializer.Serialize(order);
            var body = Encoding.UTF8.GetBytes(json ?? string.Empty);

            channel.BasicPublish(
                exchange: "orders.exchange",
                routingKey: "",
                basicProperties: null,
                body: body
            );
        }
    }
}
