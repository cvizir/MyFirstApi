using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using MyFirstApi.Interfaces;
using MyFirstApi.Requests;
using Microsoft.AspNetCore.Authorization; // 引入命名空間

namespace MyFirstApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    // 建構子不再需要注入 IValidator<CreateProductRequest>
    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _productService.GetAllProductsAsync();
        return Ok(products);
    }
    
    [HttpPost]
    public async Task<IActionResult> Create(CreateProductRequest request)
    {

        var created = await _productService.CreateProductAsync(request);
        return Ok(created);
    }
}