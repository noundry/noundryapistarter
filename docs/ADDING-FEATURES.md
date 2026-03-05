# Adding Features to NoundryAPIStarter

---

## Step-by-Step Guide

### Step 1: Create an Entity Model

Create a new file in `Core/Models/` with Bowtie attributes:

**`Core/Models/Product.cs`**
```csharp
using Noundry.Tuxedo.Contrib;
using Noundry.Tuxedo.Bowtie.Attributes;

namespace NoundryAPIStarter.Core.Models;

[Table("products")]
[TableOrder(2)]
public class Product
{
    [ExplicitKey]
    [Column("id")]
    [DefaultValue("gen_random_uuid()", IsRawSql = true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("name", MaxLength = 255)]
    [Index("ix_products_name")]
    public string Name { get; set; } = string.Empty;

    [Column("sku", MaxLength = 50)]
    [Index("ix_products_sku", IsUnique = true)]
    public string SKU { get; set; } = string.Empty;

    [Column("price")]
    public decimal Price { get; set; }

    [Column("is_active")]
    [DefaultValue("true", IsRawSql = true)]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [DefaultValue("NOW()", IsRawSql = true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [Computed]
    public string DisplayName => $"{Name} ({SKU})";
}
```

### Step 2: Create DTOs

**`Core/DTOs/ProductDtos.cs`**
```csharp
namespace NoundryAPIStarter.Core.DTOs;

public record ProductCreateDto(string Name, string SKU, decimal Price);

public record ProductUpdateDto(string? Name = null, decimal? Price = null);

public record ProductSummaryDto(
    Guid Id, string Name, string SKU, decimal Price,
    bool IsActive, DateTime CreatedAt);
```

### Step 3: Create Service Interface

**`Core/Interfaces/IProductService.cs`**
```csharp
using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Core.Interfaces;

public interface IProductService
{
    Task<Product?> GetByIdAsync(Guid id);
    Task<IEnumerable<Product>> GetAllAsync(int page = 1, int pageSize = 20);
    Task<int> GetTotalCountAsync();
    Task<Product> CreateAsync(Product product);
    Task<Product> UpdateAsync(Product product);
    Task<bool> DeleteAsync(Guid id);
}
```

### Step 4: Create Service Implementation

**`Core/Services/ProductService.cs`**
```csharp
using System.Data;
using Microsoft.Extensions.Logging;
using Noundry.Guardian;
using Noundry.Tuxedo;
using Noundry.Tuxedo.Contrib;
using NoundryAPIStarter.Core.Interfaces;
using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Core.Services;

public class ProductService(IDbConnection db, ILogger<ProductService> logger) : IProductService
{
    public async Task<Product?> GetByIdAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);
        return await db.GetAsync<Product>(id);
    }

    public async Task<IEnumerable<Product>> GetAllAsync(int page = 1, int pageSize = 20)
    {
        Guard.Against.NegativeOrZero(page);
        Guard.Against.NegativeOrZero(pageSize);

        var offset = (page - 1) * pageSize;
        return await db.QueryAsync<Product>(
            "SELECT * FROM products WHERE is_active = true ORDER BY created_at DESC LIMIT @PageSize OFFSET @Offset",
            new { PageSize = pageSize, Offset = offset });
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM products WHERE is_active = true");
    }

    public async Task<Product> CreateAsync(Product product)
    {
        Guard.Against.Null(product);
        Guard.Against.NullOrWhiteSpace(product.Name);

        product.Id = Guid.NewGuid();
        product.CreatedAt = DateTime.UtcNow;

        await db.InsertAsync(product);
        logger.LogInformation("Created product {ProductId}: {Name}", product.Id, product.Name);
        return product;
    }

    public async Task<Product> UpdateAsync(Product product)
    {
        Guard.Against.Null(product);
        Guard.Against.DefaultStruct(product.Id);

        product.UpdatedAt = DateTime.UtcNow;
        await db.UpdateAsync(product);
        return product;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);
        var product = await db.GetAsync<Product>(id);
        if (product == null) return false;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await db.UpdateAsync(product);
        logger.LogInformation("Soft-deleted product {ProductId}", id);
        return true;
    }
}
```

### Step 5: Create API Endpoints

**`Api/Endpoints/ProductEndpoints.cs`**
```csharp
using NoundryAPIStarter.Core.DTOs;
using NoundryAPIStarter.Core.Interfaces;
using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Api.Endpoints;

public static class ProductEndpoints
{
    public static RouteGroupBuilder MapProductEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAll).WithName("GetProducts");
        group.MapGet("/{id:guid}", GetById).WithName("GetProductById");
        group.MapPost("/", Create).WithName("CreateProduct");
        group.MapPut("/{id:guid}", Update).WithName("UpdateProduct");
        group.MapDelete("/{id:guid}", Delete).WithName("DeleteProduct");
        return group;
    }

    private static async Task<IResult> GetAll(IProductService svc, int page = 1, int pageSize = 20)
    {
        var products = await svc.GetAllAsync(page, pageSize);
        var total = await svc.GetTotalCountAsync();
        var dtos = products.Select(p => new ProductSummaryDto(
            p.Id, p.Name, p.SKU, p.Price, p.IsActive, p.CreatedAt));
        return Results.Ok(dtos.ToPagedSuccess(page, pageSize, total));
    }

    // ... similar handlers for GetById, Create, Update, Delete
}
```

### Step 6: Register in Program.cs

```csharp
// Service registration
builder.Services.AddScoped<IProductService, ProductService>();

// Endpoint mapping
app.MapGroup("/api/v1/products")
    .WithTags("Products")
    .RequireRateLimiting("api")
    .MapProductEndpoints();
```

### Step 7: Run

```bash
dotnet run
```

Bowtie automatically creates the `products` table on startup.

---

## Best Practices

### Entity Design
- Use `[ExplicitKey]` with `Guid` for primary keys
- Use `snake_case` for column names, `PascalCase` for C# properties
- Add `[Index]` to frequently queried fields
- Use `[Computed]` for derived properties (excluded from INSERT/UPDATE)
- Include `CreatedAt` and `UpdatedAt` timestamps
- Use `[TableOrder(n)]` for migration ordering

### Service Pattern
- Use `Guard.Against.*` for input validation
- Inject `IDbConnection` via primary constructor
- Log significant operations
- Return domain entities from services

### Endpoint Design
- Use `RouteGroupBuilder` extension methods
- Include `.WithName()` and `.Produces<T>()` for OpenAPI docs
- Use DTOs for responses (not entities directly)
- Use `ApiResponse<T>` wrapper for consistency
