using BliniGroup.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Data;

public static class DatabaseSeeder
{
    private static readonly string[] RoleNames =
        ["Super Admin", "Admin", "Manager", "Warehouse Worker", "Sales Agent", "Finance User", "Viewer"];
    private static readonly string[] PermissionCodes =
    [
        "dashboard.view", "products.view", "products.manage", "stock.view", "stock.manage",
        "sales.view", "sales.manage", "purchases.view", "purchases.manage", "customers.manage",
        "suppliers.manage", "finance.view", "finance.manage", "reports.view", "users.manage",
        "settings.manage", "audit.view"
    ];

    public static async Task SeedAsync(AppDbContext db, IHostEnvironment environment, IConfiguration configuration)
    {
        if (await db.Users.AnyAsync()) return;

        if (!environment.IsDevelopment())
            throw new InvalidOperationException("Only development databases can be seeded in this portfolio copy.");
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 14)
            throw new InvalidOperationException("Set Seed__AdminPassword to a unique password of at least 14 characters.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var permissions = PermissionCodes.Select(code => new Permission { Code = code, Description = code.Replace('.', ' ') }).ToList();
        var roles = RoleNames.Select(name => new Role { Name = name, IsSystem = true }).ToList();
        db.AddRange(permissions);
        db.AddRange(roles);
        await db.SaveChangesAsync();

        var all = permissions.ToList();
        var rolePermissions = new List<RolePermission>();
        foreach (var role in roles)
        {
            var allowed = role.Name switch
            {
                "Super Admin" => all,
                "Admin" => all.Where(p => p.Code != "settings.manage").ToList(),
                "Manager" => all.Where(p => p.Code is not "users.manage" and not "settings.manage").ToList(),
                "Warehouse Worker" => all.Where(p => p.Code.StartsWith("stock") || p.Code is "dashboard.view" or "products.view").ToList(),
                "Sales Agent" => all.Where(p => p.Code.StartsWith("sales") || p.Code is "dashboard.view" or "products.view" or "customers.manage").ToList(),
                "Finance User" => all.Where(p => p.Code.StartsWith("finance") || p.Code is "dashboard.view" or "reports.view" or "sales.view").ToList(),
                _ => all.Where(p => p.Code is "dashboard.view" or "reports.view").ToList()
            };
            rolePermissions.AddRange(allowed.Select(p => new RolePermission { RoleId = role.Id, PermissionId = p.Id }));
        }
        db.AddRange(rolePermissions);

        var admin = new User
        {
            Email = "demo@example.com", FirstName = "Demo", LastName = "Admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12),
            RoleId = roles.Single(x => x.Name == "Super Admin").Id
        };
        db.Users.Add(admin);
        db.Settings.Add(new Setting
        {
            Key = "company.profile", Group = "company",
            Value = System.Text.Json.JsonSerializer.Serialize(new
            {
                name = configuration["Company:Name"], businessNumber = configuration["Company:BusinessNumber"],
                fiscalNumber = configuration["Company:FiscalNumber"], vatNumber = configuration["Company:VatNumber"],
                address = configuration["Company:Address"], phone1 = "", phone2 = "", currency = "EUR", vat = 18
            })
        });

        var category = new Category { Name = "Demo parts" };
        var warehouse = new Warehouse { Name = "Demo warehouse", Address = "Example site A" };
        db.AddRange(category, warehouse, new Warehouse { Name = "Demo showroom", Address = "Example site B" });
        db.Suppliers.Add(new Supplier { Name = "Demo supplier", Email = "supplier@example.com" });
        db.Customers.Add(new Customer { Name = "Demo customer", Email = "customer@example.com" });
        db.ExpenseCategories.Add(new ExpenseCategory { Name = "Demo supplies" });

        var items = new[]
        {
            (Name: "Demo valve", Barcode: "2000000000015", Price: 10m, Quantity: 25m),
            (Name: "Demo pipe", Barcode: "2000000000022", Price: 20m, Quantity: 2m)
        };
        foreach (var item in items)
        {
            var product = new Product
            {
                Name = item.Name, Sku = $"DEMO-{item.Barcode}", Barcode = item.Barcode, CategoryId = category.Id,
                PurchasePrice = item.Price / 2, SellingPrice = item.Price, MinStock = 5m
            };
            db.Products.Add(product);
            db.Stocks.Add(new Stock { ProductId = product.Id, WarehouseId = warehouse.Id, Quantity = item.Quantity });
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id, WarehouseId = warehouse.Id, Quantity = item.Quantity,
                Type = MovementType.Purchase, ReferenceNumber = product.Sku, BalanceAfter = item.Quantity,
                UserId = admin.Id, Notes = "Demo opening stock"
            });
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
