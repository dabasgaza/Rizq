using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Service.Data;
using Service.Services;
using Service.Validation;
using Domain.Models;
using Domain.Dtos;

namespace ScratchConsole;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Rizq Integration Test Runner ===");

        var connectionString = "Server=localhost;Database=RizqDb;Trusted_Connection=True;TrustServerCertificate=True;";
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(connectionString);
        var options = optionsBuilder.Options;

        var contextFactory = new DbContextFactory(options);

        // Validators
        var purchaseOrderValidator = new PurchaseOrderValidator();
        var purchaseOrderLogger = NullLogger<PurchaseOrderService>.Instance;
        var purchaseOrderService = new PurchaseOrderService(contextFactory, purchaseOrderValidator, purchaseOrderLogger);

        using var db = contextFactory.Create();
        var product = await db.Products.FirstOrDefaultAsync();
        var supplier = await db.Suppliers.FirstOrDefaultAsync();

        if (product == null || supplier == null)
        {
            Console.WriteLine("Please ensure there is at least one product and one supplier in the database to run this test.");
            return;
        }

        Console.WriteLine($"Found Product: {product.Name} (ID: {product.Id}), Supplier: {supplier.Name} (ID: {supplier.Id})");

        var newPo = new PurchaseOrder
        {
            SupplierId = supplier.Id,
            OrderDate = DateTime.Now,
            PaymentStatus = "Unpaid",
            Total = 150m,
            PaidAmount = 0m
        };
        newPo.Items.Add(new PurchaseOrderItem
        {
            ProductId = product.Id,
            Quantity = 10m,
            UnitPrice = 15m,
            BatchNo = "TEST-BATCH-123",
            ProductionDate = DateTime.Today
        });

        Console.WriteLine("Attempting to create Purchase Order via service...");
        var createResult = await purchaseOrderService.CreateAsync(newPo);
        if (!createResult.IsSuccess)
        {
            Console.WriteLine($"[FAIL] CreateAsync failed: {createResult.Error}");
            return;
        }

        var savedPoId = createResult.Value!.Id;
        Console.WriteLine($"[PASS] Created Purchase Order with ID: {savedPoId}");

        // Now, reload it from db to verify items are saved
        using var db2 = contextFactory.Create();
        var loadedPo = await db2.PurchaseOrders
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == savedPoId);

        if (loadedPo == null)
        {
            Console.WriteLine("[FAIL] Could not find the created purchase order in the database.");
            return;
        }

        Console.WriteLine($"Loaded Purchase Order {loadedPo.Id}. Items count: {loadedPo.Items.Count}");
        foreach (var item in loadedPo.Items)
        {
            Console.WriteLine($"  Item: Product ID: {item.ProductId}, Qty: {item.Quantity}, Price: {item.UnitPrice}");
        }

        if (loadedPo.Items.Count == 1)
        {
            Console.WriteLine("[PASS] Purchase Order Items saved and loaded successfully!");
        }
        else
        {
            Console.WriteLine("[FAIL] Items count is not 1!");
        }
    }
}
