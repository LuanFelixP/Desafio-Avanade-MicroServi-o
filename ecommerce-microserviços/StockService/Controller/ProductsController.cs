using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockService.Models;
using StockService.Repositories;

namespace StockService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productsRepository;

        public ProductsController(IProductRepository repository)
        {
            _productsRepository = repository;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(Product product)
        {
            if (product == null) return BadRequest("Produto inválido");

            await _productsRepository.AddAsync(product);
            await _productsRepository.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _productsRepository.GetAllAsync();
            return Ok(products);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productsRepository.GetByIdAsync(id);
            if (product == null) return NotFound("Produto não encontrado");

            return Ok(product);
        }

        [HttpPatch("{id}/adjust")]
        [Authorize]
        public async Task<IActionResult> AdjustStock(int id, [FromQuery] int quantityChange)
        {
            var product = await _productsRepository.GetByIdAsync(id);
            if (product == null) return NotFound("Produto não encontrado");

            product.Stock += quantityChange;
            if (product.Stock < 0) return BadRequest("Estoque insuficiente");

            await _productsRepository.UpdateAsync(product);
            await _productsRepository.SaveChangesAsync();
            return Ok(product);
        }
    }
}
