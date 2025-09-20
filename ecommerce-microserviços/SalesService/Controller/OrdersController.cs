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
    public class OrderController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;

        public OrderController(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        // Cria um novo pedido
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

                // Publica evento no RabbitMQ
                PublishOrderCreatedEvent(order);

                // Retorna 201 Created com o pedido criado
                return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
            }
            catch (Exception ex)
            {
                // Log de erro (ideal usar ILogger em produção)
                Console.WriteLine($"Erro ao criar pedido: {ex.Message}");
                return StatusCode(500, "Ocorreu um erro ao processar o pedido.");
            }
        }

        // Recupera pedido pelo Id
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
                return NotFound("Pedido não encontrado.");

            return Ok(order);
        }

        // Publica o evento no RabbitMQ
        private void PublishOrderCreatedEvent(Order order)
        {
            if (order == null) return;

            var factory = new ConnectionFactory
            {
                HostName = "localhost", // ou "rabbitmq" se estiver no Docker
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

            channel.BasicPublish(
                exchange: "orders.exchange",
                routingKey: "",
                basicProperties: null,
                body: body
            );
        }
    }
}
