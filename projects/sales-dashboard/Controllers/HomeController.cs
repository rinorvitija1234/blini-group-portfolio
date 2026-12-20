using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SupermarketManagementSystem.Models;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Controllers;

public class HomeController : Controller
{
    private readonly SupermarketDatabase _database;

    public HomeController(SupermarketDatabase database)
    {
        _database = database;
    }

    public IActionResult Index(string? message = null)
    {
        return View(_database.BuildDashboard(message));
    }

    [HttpPost]
    public IActionResult CreateProduct(string barcode, string productName, int categoryId, decimal purchasePrice, decimal sellingPrice, decimal quantityInStock, string unit, string expiryDate, int supplierId, decimal vat, string status)
    {
        try
        {
            _database.AddProduct(barcode, productName, categoryId, purchasePrice, sellingPrice, quantityInStock, unit, expiryDate, supplierId, vat, status);
            return RedirectToAction(nameof(Index), new { message = "Product saved successfully." });
        }
        catch (Exception ex)
        {
            return RedirectToAction(nameof(Index), new { message = ex.Message });
        }
    }

    [HttpPost]
    public IActionResult CreateCategory(string categoryName)
    {
        _database.AddCategory(categoryName);
        return RedirectToAction(nameof(Index), new { message = "Category saved successfully." });
    }

    [HttpPost]
    public IActionResult CreateSupplier(string supplierName, string phone, string email, string address, string companyName)
    {
        _database.AddSupplier(supplierName, phone, email, address, companyName);
        return RedirectToAction(nameof(Index), new { message = "Supplier saved successfully." });
    }

    [HttpPost]
    public IActionResult CreateStaff(string firstName, string lastName, string role, string phone, string email, decimal salary, string schedule, string status, string username, string password)
    {
        _database.AddStaff(firstName, lastName, role, phone, email, salary, schedule, status, username, password);
        return RedirectToAction(nameof(Index), new { message = "Staff member saved successfully." });
    }

    [HttpPost]
    public IActionResult RecordSale(string productSearch, decimal quantity, decimal cashReceived, string paymentMethod)
    {
        try
        {
            var saleId = _database.RecordSale(productSearch, quantity, cashReceived, paymentMethod);
            return RedirectToAction(nameof(Index), new { message = $"Sale #{saleId} completed and stock was updated." });
        }
        catch (Exception ex)
        {
            return RedirectToAction(nameof(Index), new { message = ex.Message });
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
