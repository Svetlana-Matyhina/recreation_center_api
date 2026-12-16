using Microsoft.AspNetCore.Mvc;
using PracticeApi.Contracts;
using PracticeApi.Services;

namespace PracticeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service) => _service = service;

    [HttpGet]
    public ActionResult<IEnumerable<Product>> GetAll() => Ok(_service.GetAll());

    [HttpGet("{id:int}")]
    public ActionResult<Product> GetById(int id)
    {
        var product = _service.GetById(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public ActionResult<Product> Create([FromBody] CreateProductRequest req)
    {
        var created = _service.Create(req);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Product> Update(int id, [FromBody] UpdateProductRequest req)
    {
        var updated = _service.Update(id, req);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        return _service.Delete(id) ? NoContent() : NotFound();
    }

    [HttpPost("{id:int}/buy")]
    public ActionResult<Product> Buy(int id, [FromBody] BuyProductRequest req)
    {
        var (status, product) = _service.Buy(id, req.Quantity);

        return status switch
        {
            BuyStatus.BadRequest => BadRequest("Количество должно быть больше 0"),
            BuyStatus.NotFound => NotFound("Товар не найден"),
            BuyStatus.Conflict => Conflict("Недостаточно товара на складе"),
            BuyStatus.Success => Ok(product),
            _ => BadRequest()
        };
    }

    [HttpGet("stats")]
    public ActionResult<ProductStatsResponse> GetStats() => Ok(_service.GetStats());
}