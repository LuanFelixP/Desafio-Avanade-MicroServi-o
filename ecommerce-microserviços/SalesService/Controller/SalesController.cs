using Microsoft.AspNetCore.Mvc;
using RabbitMQ.Client;
using SalesService.Models;
using SalesService.Repositories;
using System.Text;
using System.Text.Json;

namespace SalesService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SalesController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;

        public SalesController(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] Order order)
        {
            if (order == null)
                return BadRequest("Pedido inválido.");

            try
            {
                // Salva o pedido no banco
                await _orderRepository.AddAsync(order);
                await _orderRepository.SaveChangesAsync();

                // Publica o evento no RabbitMQ
                PublishOrderCreatedEvent(order);

                // Retorna 201 Created com o pedido criado
                return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
            }
            catch (Exception ex)
            {
                // Log do erro (ideal usar ILogger)
                Console.WriteLine($"Erro ao criar pedido: {ex.Message}");
                return StatusCode(500, "Ocorreu um erro ao processar o pedido.");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null) return NotFound("Pedido não encontrado.");

            return Ok(order);
        }

        private void PublishOrderCreatedEvent(Order order)
        {
            if (order == null) return;

            var factory = new ConnectionFactory
            {
                HostName = "localhost", // ou "rabbitmq" se estiver em container
                DispatchConsumersAsync = true
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            // Exchange do tipo Fanout
            channel.ExchangeDeclare(
                exchange: "orders.exchange",
                type: ExchangeType.Fanout,
                durable: true
            );

            var json = JsonSerializer.Serialize(order);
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
