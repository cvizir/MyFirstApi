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
    private readonly IValidator<CreateProductRequest> _createValidator;

    public ProductsController(
        IProductService productService,
        IValidator<CreateProductRequest> createValidator)
    {
        _productService = productService;
        _createValidator = createValidator;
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
        // 驗證失敗時會直接拋出 FluentValidation.ValidationException
        await _createValidator.ValidateAndThrowAsync(request);

        var created = await _productService.CreateProductAsync(request);
        return Ok(created);
    }
}