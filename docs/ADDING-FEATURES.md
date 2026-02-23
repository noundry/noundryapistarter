# Adding Features to NoundryAPIStarter

This guide covers how to extend the NoundryAPIStarter API with new features, both manually and using the ND CLI.

---

## Table of Contents

1. [Manual Approach](#manual-approach)
2. [Using ND CLI](#using-nd-cli)
3. [Complete Example: Products Feature](#complete-example-products-feature)
4. [Best Practices](#best-practices)

---

## Manual Approach

### Step 1: Create an Entity Model

Create a new file in `Models/` with Bowtie attributes:

**`Models/Product.cs`**
```csharp
using System.ComponentModel.DataAnnotations.Schema;
using Noundry.Tuxedo.Bowtie.Attributes;

namespace NoundryAPIStarter.Api.Models;

/// <summary>
/// Product entity for inventory management.
/// </summary>
[Table("products")]
public class Product
{
    [ExplicitKey]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("name", MaxLength = 255)]
    [Index("IX_Products_Name")]
    public string Name { get; set; } = string.Empty;

    [Column("sku", MaxLength = 50)]
    [Index("IX_Products_SKU", IsUnique = true)]
    public string SKU { get; set; } = string.Empty;

    [Column("description", MaxLength = 2000)]
    public string? Description { get; set; }

    [Column("price", Precision = 18, Scale = 2)]
    [CheckConstraint("price >= 0")]
    public decimal Price { get; set; }

    [Column("stock_quantity")]
    [DefaultValue(0)]
    public int StockQuantity { get; set; }

    [Column("category_id")]
    public Guid? CategoryId { get; set; }

    [Column("is_active")]
    [DefaultValue(true)]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [DefaultValue("CURRENT_TIMESTAMP", IsRawSql = true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Computed property - not stored in database.
    /// </summary>
    [Computed]
    public string DisplayName => $"{Name} ({SKU})";

    [Computed]
    public bool IsLowStock => StockQuantity < 10;
}
```

### Step 2: Create DTOs

Create request/response objects in `DTOs/Product/`:

**`DTOs/Product/ProductDto.cs`**
```csharp
namespace NoundryAPIStarter.Api.DTOs.Product;

/// <summary>
/// Product data transfer object.
/// </summary>
public record ProductDto(
    Guid Id,
    string Name,
    string SKU,
    string? Description,
    decimal Price,
    int StockQuantity,
    Guid? CategoryId,
    bool IsActive,
    bool IsLowStock,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
```

**`DTOs/Product/CreateProductRequest.cs`**
```csharp
using System.ComponentModel.DataAnnotations;

namespace NoundryAPIStarter.Api.DTOs.Product;

/// <summary>
/// Request model for creating a product.
/// </summary>
public record CreateProductRequest(
    [Required]
    [MaxLength(255)]
    string Name,

    [Required]
    [MaxLength(50)]
    string SKU,

    [MaxLength(2000)]
    string? Description,

    [Range(0, double.MaxValue)]
    decimal Price,

    [Range(0, int.MaxValue)]
    int StockQuantity = 0,

    Guid? CategoryId = null
);
```

**`DTOs/Product/UpdateProductRequest.cs`**
```csharp
using System.ComponentModel.DataAnnotations;

namespace NoundryAPIStarter.Api.DTOs.Product;

/// <summary>
/// Request model for updating a product.
/// </summary>
public record UpdateProductRequest(
    [MaxLength(255)]
    string? Name,

    [MaxLength(2000)]
    string? Description,

    [Range(0, double.MaxValue)]
    decimal? Price,

    [Range(0, int.MaxValue)]
    int? StockQuantity,

    Guid? CategoryId,

    bool? IsActive
);
```

### Step 3: Create Service Interface

Create the service interface in `Services/`:

**`Services/IProductService.cs`**
```csharp
using NoundryAPIStarter.Api.Models;

namespace NoundryAPIStarter.Api.Services;

/// <summary>
/// Service interface for product operations.
/// </summary>
public interface IProductService
{
    Task<Product?> GetByIdAsync(Guid id);
    Task<Product?> GetBySKUAsync(string sku);
    Task<IEnumerable<Product>> GetAllAsync();
    Task<IEnumerable<Product>> SearchAsync(string? query, Guid? categoryId, int page = 1, int pageSize = 25);
    Task<int> GetTotalCountAsync(string? query = null, Guid? categoryId = null);
    Task<Product> CreateAsync(Product product);
    Task<Product> UpdateAsync(Product product);
    Task<bool> DeleteAsync(Guid id);
    Task<Dictionary<string, object>> GetStatsAsync();
}
```

### Step 4: Create Service Implementation

**`Services/ProductService.cs`**
```csharp
using System.Data;
using Noundry.Guardian;
using Noundry.Tuxedo;
using NoundryAPIStarter.Api.Models;

namespace NoundryAPIStarter.Api.Services;

/// <summary>
/// Service implementation for product operations.
/// </summary>
public class ProductService : IProductService
{
    private readonly IDbConnection _connection;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IDbConnection connection, ILogger<ProductService> logger)
    {
        _connection = Guard.Against.Null(connection);
        _logger = Guard.Against.Null(logger);
    }

    public async Task<Product?> GetByIdAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);

        return await new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.Id == id)
            .SingleOrDefaultAsync(_connection);
    }

    public async Task<Product?> GetBySKUAsync(string sku)
    {
        Guard.Against.NullOrWhiteSpace(sku);

        var products = await new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.SKU == sku)
            .ToListAsync(_connection);

        return products.FirstOrDefault();
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        return await new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(_connection);
    }

    public async Task<IEnumerable<Product>> SearchAsync(
        string? query, Guid? categoryId, int page = 1, int pageSize = 25)
    {
        var builder = new QueryBuilder<Product>()
            .SelectAll()
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query))
        {
            builder = builder.And(p =>
                p.Name.Contains(query) ||
                p.SKU.Contains(query) ||
                p.Description!.Contains(query));
        }

        if (categoryId.HasValue)
        {
            builder = builder.And(p => p.CategoryId == categoryId.Value);
        }

        return await builder
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(_connection);
    }

    public async Task<int> GetTotalCountAsync(string? query = null, Guid? categoryId = null)
    {
        var builder = new QueryBuilder<Product>()
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query))
        {
            builder = builder.And(p =>
                p.Name.Contains(query) ||
                p.SKU.Contains(query));
        }

        if (categoryId.HasValue)
        {
            builder = builder.And(p => p.CategoryId == categoryId.Value);
        }

        return await builder.CountAsync(_connection);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        Guard.Against.Null(product);
        Guard.Against.NullOrWhiteSpace(product.Name);
        Guard.Against.NullOrWhiteSpace(product.SKU);

        product.Id = Guid.NewGuid();
        product.CreatedAt = DateTime.UtcNow;

        await new QueryBuilder<Product>()
            .Insert(product)
            .ExecuteAsync(_connection);

        _logger.LogInformation("Created product {ProductId}: {Name}", product.Id, product.Name);
        return product;
    }

    public async Task<Product> UpdateAsync(Product product)
    {
        Guard.Against.Null(product);
        Guard.Against.DefaultStruct(product.Id);

        product.UpdatedAt = DateTime.UtcNow;

        await new QueryBuilder<Product>()
            .Update(product)
            .Where(p => p.Id == product.Id)
            .ExecuteAsync(_connection);

        _logger.LogInformation("Updated product {ProductId}", product.Id);
        return product;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);

        // Soft delete
        var product = await GetByIdAsync(id);
        if (product == null) return false;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;

        await new QueryBuilder<Product>()
            .Update(product)
            .Where(p => p.Id == id)
            .ExecuteAsync(_connection);

        _logger.LogInformation("Soft deleted product {ProductId}", id);
        return true;
    }

    public async Task<Dictionary<string, object>> GetStatsAsync()
    {
        var products = await GetAllAsync();
        var productList = products.ToList();

        return new Dictionary<string, object>
        {
            ["TotalProducts"] = productList.Count,
            ["TotalValue"] = productList.Sum(p => p.Price * p.StockQuantity),
            ["AveragePrice"] = productList.Any() ? productList.Average(p => p.Price) : 0m,
            ["TotalStock"] = productList.Sum(p => p.StockQuantity),
            ["LowStockCount"] = productList.Count(p => p.IsLowStock)
        };
    }
}
```

### Step 5: Create API Endpoints

**`Endpoints/ProductsEndpoints.cs`**
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NoundryAPIStarter.Api.DTOs;
using NoundryAPIStarter.Api.DTOs.Product;
using NoundryAPIStarter.Api.Models;
using NoundryAPIStarter.Api.Services;

namespace NoundryAPIStarter.Api.Endpoints;

/// <summary>
/// Product management API endpoints.
/// </summary>
public static class ProductsEndpoints
{
    public static RouteGroupBuilder MapProductsEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAllProducts)
            .WithName("GetAllProducts")
            .WithSummary("Get all products (paginated)")
            .Produces<PagedApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .RequireAuthorization();

        group.MapGet("/{id:guid}", GetProductById)
            .WithName("GetProductById")
            .WithSummary("Get product by ID")
            .Produces<ApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/sku/{sku}", GetProductBySKU)
            .WithName("GetProductBySKU")
            .WithSummary("Get product by SKU")
            .Produces<ApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .WithSummary("Create a new product")
            .Produces<ApiResponse<ProductDto>>(StatusCodes.Status201Created)
            .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
            .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

        group.MapPut("/{id:guid}", UpdateProduct)
            .WithName("UpdateProduct")
            .WithSummary("Update a product")
            .Produces<ApiResponse<ProductDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"));

        group.MapDelete("/{id:guid}", DeleteProduct)
            .WithName("DeleteProduct")
            .WithSummary("Delete a product")
            .Produces<ApiResponse<object>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        group.MapGet("/stats", GetProductStats)
            .WithName("GetProductStats")
            .WithSummary("Get product statistics")
            .Produces<ApiResponse<Dictionary<string, object>>>(StatusCodes.Status200OK)
            .RequireAuthorization();

        return group;
    }

    private static async Task<IResult> GetAllProducts(
        [FromQuery] string? query,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        IProductService productService)
    {
        var products = await productService.SearchAsync(query, categoryId, page, pageSize);
        var totalCount = await productService.GetTotalCountAsync(query, categoryId);

        var dtos = products.Select(MapToDto);

        return Results.Ok(dtos.ToPagedSuccess(page, pageSize, totalCount));
    }

    private static async Task<IResult> GetProductById(
        Guid id,
        IProductService productService)
    {
        var product = await productService.GetByIdAsync(id);
        if (product == null)
        {
            return Results.NotFound(ApiResponseExtensions.ToError<object>("Product not found"));
        }

        return Results.Ok(MapToDto(product).ToSuccess());
    }

    private static async Task<IResult> GetProductBySKU(
        string sku,
        IProductService productService)
    {
        var product = await productService.GetBySKUAsync(sku);
        if (product == null)
        {
            return Results.NotFound(ApiResponseExtensions.ToError<object>("Product not found"));
        }

        return Results.Ok(MapToDto(product).ToSuccess());
    }

    private static async Task<IResult> CreateProduct(
        [FromBody] CreateProductRequest request,
        IProductService productService,
        IAuditService auditService,
        HttpContext context)
    {
        // Check SKU uniqueness
        var existingProduct = await productService.GetBySKUAsync(request.SKU);
        if (existingProduct != null)
        {
            return Results.BadRequest(ApiResponseExtensions.ToError<object>("SKU already exists"));
        }

        var product = new Product
        {
            Name = request.Name,
            SKU = request.SKU.ToUpperInvariant(),
            Description = request.Description,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId,
            IsActive = true
        };

        var createdProduct = await productService.CreateAsync(product);

        var userId = GetCurrentUserId(context);
        await auditService.LogAsync(userId, "PRODUCT_CREATED", "Product",
            createdProduct.Id.ToString(), $"Created: {createdProduct.Name}", context);

        return Results.Created($"/api/products/{createdProduct.Id}",
            MapToDto(createdProduct).ToSuccess("Product created"));
    }

    private static async Task<IResult> UpdateProduct(
        Guid id,
        [FromBody] UpdateProductRequest request,
        IProductService productService,
        IAuditService auditService,
        HttpContext context)
    {
        var product = await productService.GetByIdAsync(id);
        if (product == null)
        {
            return Results.NotFound(ApiResponseExtensions.ToError<object>("Product not found"));
        }

        // Update fields if provided
        if (!string.IsNullOrWhiteSpace(request.Name))
            product.Name = request.Name;

        if (request.Description != null)
            product.Description = request.Description;

        if (request.Price.HasValue)
            product.Price = request.Price.Value;

        if (request.StockQuantity.HasValue)
            product.StockQuantity = request.StockQuantity.Value;

        if (request.CategoryId.HasValue)
            product.CategoryId = request.CategoryId;

        if (request.IsActive.HasValue)
            product.IsActive = request.IsActive.Value;

        var updatedProduct = await productService.UpdateAsync(product);

        var userId = GetCurrentUserId(context);
        await auditService.LogAsync(userId, "PRODUCT_UPDATED", "Product", id.ToString(), null, context);

        return Results.Ok(MapToDto(updatedProduct).ToSuccess("Product updated"));
    }

    private static async Task<IResult> DeleteProduct(
        Guid id,
        IProductService productService,
        IAuditService auditService,
        HttpContext context)
    {
        var product = await productService.GetByIdAsync(id);
        if (product == null)
        {
            return Results.NotFound(ApiResponseExtensions.ToError<object>("Product not found"));
        }

        await productService.DeleteAsync(id);

        var userId = GetCurrentUserId(context);
        await auditService.LogAsync(userId, "PRODUCT_DELETED", "Product",
            id.ToString(), $"Deleted: {product.Name}", context);

        return Results.Ok(new { success = true, message = "Product deleted" });
    }

    private static async Task<IResult> GetProductStats(IProductService productService)
    {
        var stats = await productService.GetStatsAsync();
        return Results.Ok(stats.ToSuccess());
    }

    private static ProductDto MapToDto(Product p) => new(
        p.Id,
        p.Name,
        p.SKU,
        p.Description,
        p.Price,
        p.StockQuantity,
        p.CategoryId,
        p.IsActive,
        p.IsLowStock,
        p.CreatedAt,
        p.UpdatedAt
    );

    private static Guid? GetCurrentUserId(HttpContext context)
    {
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
```

### Step 6: Register in Program.cs

Add the service registration and endpoint mapping:

```csharp
// In the APPLICATION SERVICES section:
builder.Services.AddScoped<IProductService, ProductService>();

// In the API ENDPOINTS section:
app.MapGroup("/api/products")
    .WithTags("Products")
    .MapProductsEndpoints();
```

### Step 7: Run and Test

```bash
dotnet run
```

Navigate to `https://localhost:5001/scalar/v1` to see your new endpoints!

---

## Using ND CLI

The same feature can be created faster with ND CLI:

```bash
# 1. Generate entity
nd new entity Product --fields "Name:string,SKU:string:unique,Description:string?,Price:decimal,StockQuantity:int,CategoryId:guid?,IsActive:bool"

# 2. Generate service
nd new service ProductService --entity Product

# 3. Generate endpoints
nd new endpoint Products --entity Product

# 4. Run the app (applies migrations)
nd dn run
```

---

## Best Practices

### 1. Entity Design

- Always use `[ExplicitKey]` with `Guid` for primary keys
- Add `[Index]` to frequently queried fields
- Use `[Computed]` for derived properties
- Include `CreatedAt` and `UpdatedAt` timestamps

### 2. Service Pattern

- Use `Guard.Against.*` for input validation
- Log significant operations
- Return domain entities from services
- Handle null cases explicitly

### 3. Endpoint Design

- Use consistent naming (`GetAll*`, `GetById`, `Create*`, etc.)
- Include proper authorization
- Log audit events for sensitive operations
- Use DTOs for API responses (not entities directly)

### 4. Authorization

- `RequireAuthorization()` - Any authenticated user
- `RequireAuthorization(policy => policy.RequireRole("Admin"))` - Admin only
- `RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))` - Admin or Manager

### 5. Error Handling

- Use `ApiResponse<T>` wrapper for consistency
- Return appropriate HTTP status codes
- Include error messages in responses
