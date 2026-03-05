# ND CLI Commands Reference

The Noundry CLI (`nd`) provides commands for managing Noundry projects, packages, and code generation.

---

## Installation

```bash
# Install globally
dotnet tool install -g Noundry.Cli

# Update to latest
dotnet tool update -g Noundry.Cli

# Verify installation
nd --version
```

---

## Project Commands

### Initialize a New Project

```bash
# Create a new Noundry API project
nd init MyApi --template api

# Create with specific database
nd init MyApi --template api --database postgres

# Create in current directory
nd init . --template api
```

### Install Packages

```bash
# Install all Noundry packages
nd install

# Install specific package
nd install Noundry.Guardian

# Install with specific version
nd install Noundry.Guardian@1.0.0
```

### Update Packages

```bash
# Update all Noundry packages to latest
nd update

# Update specific package
nd update Noundry.Guardian

# Check for available updates
nd update --check
```

---

## Code Generation

### Generate a New Entity/Model

```bash
# Generate a model with Bowtie attributes
nd new entity Product

# Generate with specific fields
nd new entity Product --fields "Name:string,Price:decimal,IsActive:bool"

# Generate with all field options
nd new entity Invoice --fields "Number:string,Amount:decimal,Status:string,CustomerId:Guid,DueDate:DateTime,PaidAt:DateTime?"
```

**Generated file: `Models/Product.cs`**
```csharp
[Table("products")]
public class Product
{
    [ExplicitKey]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("name", MaxLength = 255)]
    public string Name { get; set; } = string.Empty;

    [Column("price", Precision = 18, Scale = 2)]
    public decimal Price { get; set; }

    [Column("is_active")]
    [DefaultValue(true)]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [DefaultValue("CURRENT_TIMESTAMP", IsRawSql = true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

### Generate a Service

```bash
# Generate interface and implementation
nd new service ProductService

# Generate for existing entity
nd new service ProductService --entity Product
```

**Generated files:**
- `Services/IProductService.cs`
- `Services/ProductService.cs`

### Generate API Endpoints

```bash
# Generate minimal API endpoints
nd new endpoint Products --entity Product

# Generate with specific operations
nd new endpoint Products --entity Product --operations "list,get,create,update,delete"
```

**Generated file: `Endpoints/ProductsEndpoints.cs`**

---

## .NET Commands (Shortcuts)

The `nd dn` prefix provides shortcuts for common .NET commands:

```bash
# Build the solution
nd dn build

# Build for release
nd dn build -c Release

# Run the project
nd dn run

# Run with watch (hot reload)
nd dn watch run

# Run tests
nd dn test

# Run tests with coverage
nd dn test --collect:"XPlat Code Coverage"

# Clean build outputs
nd dn clean

# Restore packages
nd dn restore
```

---

## Database Commands

### Run Migrations

```bash
# Apply pending migrations (via Bowtie)
nd db migrate

# Preview migration SQL
nd db migrate --dry-run

# Force migration in production
nd db migrate --force
```

### Database Seeding

```bash
# Run database seeder
nd db seed

# Seed with verbose output
nd db seed --verbose
```

---

## Deployment Commands

### NDNG (Noundry Next Gen) Deployment

```bash
# Login to Noundry Cloud
ndng login

# Initialize server
ndng init --host your-server --key ~/.ssh/id_rsa --email your@email.com

# Add application
ndng add api.example.com --port 5000 --ssl

# Deploy to staging
ndng deploy --env staging

# Deploy to production
ndng deploy --env production

# View deployment status
ndng status

# View logs
ndng logs --env staging
```

---

## Configuration

### View Current Configuration

```bash
# Show project configuration
nd config show

# Show specific setting
nd config get packageSource
```

### Set Configuration

```bash
# Set a configuration value
nd config set packageSource "https://api.noundry.dev/nuget/v3/index.json"
```

---

## Utility Commands

### Health Check

```bash
# Check project health and dependencies
nd health

# Check with verbose output
nd health --verbose
```

### Clean

```bash
# Clean generated files
nd clean

# Clean everything including bin/obj
nd clean --all
```

### Info

```bash
# Show project info
nd info

# Show installed Noundry packages
nd info --packages
```

---

## Common Workflows

### Starting a New Feature

```bash
# 1. Generate the entity
nd new entity Product --fields "Name:string,SKU:string,Price:decimal,StockQuantity:int"

# 2. Generate the service
nd new service ProductService --entity Product

# 3. Generate API endpoints
nd new endpoint Products --entity Product

# 4. Register service in Program.cs (add manually):
#    builder.Services.AddScoped<IProductService, ProductService>();

# 5. Map endpoints in Program.cs (add manually):
#    app.MapGroup("/api/products").WithTags("Products").MapProductsEndpoints();

# 6. Run the app to apply migrations
nd dn run
```

### Updating All Packages

```bash
# Check for updates first
nd update --check

# Apply updates
nd update

# Rebuild and test
nd dn build && nd dn test
```

### Deploying to Production

```bash
# 1. Build for release
nd dn build -c Release

# 2. Run tests
nd dn test

# 3. Publish
dotnet publish -c Release -o ./publish

# 4. Deploy
ndng deploy --env production --source ./publish
```

---

## Field Type Reference

When using `--fields` with `nd new entity`:

| Type | C# Type | PostgreSQL | Example |
|------|---------|------------|---------|
| `string` | `string` | `VARCHAR(255)` | `Name:string` |
| `string?` | `string?` | `VARCHAR NULL` | `Notes:string?` |
| `int` | `int` | `INTEGER` | `Quantity:int` |
| `long` | `long` | `BIGINT` | `BigNumber:long` |
| `decimal` | `decimal` | `DECIMAL(18,2)` | `Price:decimal` |
| `bool` | `bool` | `BOOLEAN` | `IsActive:bool` |
| `datetime` | `DateTime` | `TIMESTAMP` | `CreatedAt:datetime` |
| `datetime?` | `DateTime?` | `TIMESTAMP NULL` | `DeletedAt:datetime?` |
| `guid` | `Guid` | `UUID` | `CategoryId:guid` |
| `guid?` | `Guid?` | `UUID NULL` | `ParentId:guid?` |

### Field Modifiers

```bash
# Unique constraint
nd new entity User --fields "Email:string:unique"

# Indexed field
nd new entity Product --fields "SKU:string:index"

# Both unique and indexed
nd new entity User --fields "Email:string:unique:index"
```

---

## Environment Variables

| Variable | Description |
|----------|-------------|
| `ND_CONFIG_PATH` | Custom config file path |
| `ND_PACKAGE_SOURCE` | Override NuGet source |
| `ND_VERBOSE` | Enable verbose output |
| `ND_NO_COLOR` | Disable colored output |

---

## Getting Help

```bash
# General help
nd --help

# Command-specific help
nd new --help
nd new entity --help
nd db --help
ndng deploy --help
```

---

## Troubleshooting

### "nd: command not found"

Ensure the .NET tools path is in your PATH:

**Windows:**
```powershell
$env:Path += ";$env:USERPROFILE\.dotnet\tools"
```

**Linux/Mac:**
```bash
export PATH="$PATH:$HOME/.dotnet/tools"
```

### Package Restore Fails

Noundry packages are on nuget.org. Ensure your `nuget.config` includes:
```xml
<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
```

### Migration Errors

1. Ensure database connection string is correct
2. Check PostgreSQL is running
3. Run `nd db migrate --verbose` for detailed errors

### Entity Generation Fails

1. Verify you're in the correct project directory
2. Check field syntax is correct
3. Use `nd new entity --help` for examples
