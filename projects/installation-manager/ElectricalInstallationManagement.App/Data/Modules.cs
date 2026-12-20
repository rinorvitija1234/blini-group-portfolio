using System.Data;

namespace ElectricalInstallationManagement.App.Data;

public static class Modules
{
    public static IReadOnlyList<ModuleDefinition> All { get; } =
    [
        new("clients", "Klientet", "Clients", "ClientId",
            "SELECT ClientId, FullName AS Klienti, Phone AS Telefoni, Email, Address AS Adresa, ClientType AS Tipi, Balance AS Borxhi FROM Clients ORDER BY FullName",
            [
                new("FullName", "Emri / Firma", SqlDbType.NVarChar, true),
                new("Phone", "Telefoni", SqlDbType.NVarChar),
                new("Email", "Email", SqlDbType.NVarChar),
                new("Address", "Adresa", SqlDbType.NVarChar),
                new("ClientType", "Privat/Biznes", SqlDbType.NVarChar, true)
            ],
            ["Admin", "Menaxher", "Financa"]),

        new("employees", "Punetoret", "Employees", "EmployeeId",
            "SELECT EmployeeId, FullName AS Punetori, Position AS Pozita, Phone AS Telefoni, Salary AS Paga, ScheduleInfo AS Orari, IsActive AS Aktiv FROM Employees ORDER BY FullName",
            [
                new("FullName", "Emri dhe mbiemri", SqlDbType.NVarChar, true),
                new("Position", "Pozita", SqlDbType.NVarChar, true),
                new("Phone", "Telefoni", SqlDbType.NVarChar),
                new("Salary", "Paga", SqlDbType.Decimal),
                new("ScheduleInfo", "Orari", SqlDbType.NVarChar),
                new("IsActive", "Aktiv (1/0)", SqlDbType.Bit)
            ],
            ["Admin", "Menaxher"]),

        new("projects", "Projektet", "Projects", "ProjectId",
            "SELECT p.ProjectId, p.ProjectName AS Projekti, c.FullName AS Klienti, p.WorkAddress AS Lokacioni, p.StartDate AS Fillimi, p.EndDate AS Mbarimi, p.Status, p.TotalPrice AS Cmimi FROM Projects p INNER JOIN Clients c ON c.ClientId = p.ClientId ORDER BY p.StartDate DESC",
            [
                new("ProjectName", "Emri i projektit", SqlDbType.NVarChar, true),
                new("ClientId", "Klienti", SqlDbType.Int, true, "SELECT ClientId AS Id, FullName AS Name FROM Clients ORDER BY FullName"),
                new("WorkAddress", "Adresa e punes", SqlDbType.NVarChar),
                new("StartDate", "Data e fillimit", SqlDbType.Date),
                new("EndDate", "Data e perfundimit", SqlDbType.Date),
                new("Status", "Statusi", SqlDbType.NVarChar, true),
                new("Description", "Pershkrimi", SqlDbType.NVarChar),
                new("TotalPrice", "Cmimi total", SqlDbType.Decimal)
            ],
            ["Admin", "Menaxher"]),

        new("projectemployees", "Caktimi i punetoreve", "ProjectEmployees", "ProjectEmployeeId",
            "SELECT pe.ProjectEmployeeId, p.ProjectName AS Projekti, e.FullName AS Punetori, pe.AssignedAt AS Caktuar FROM ProjectEmployees pe INNER JOIN Projects p ON p.ProjectId = pe.ProjectId INNER JOIN Employees e ON e.EmployeeId = pe.EmployeeId ORDER BY pe.AssignedAt DESC",
            [
                new("ProjectId", "Projekti", SqlDbType.Int, true, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("EmployeeId", "Punetori", SqlDbType.Int, true, "SELECT EmployeeId AS Id, FullName AS Name FROM Employees WHERE IsActive = 1 ORDER BY FullName")
            ],
            ["Admin", "Menaxher"]),

        new("tasks", "Orari dhe detyrat", "Tasks", "TaskId",
            "SELECT t.TaskId, t.TaskDate AS Data, t.StartTime AS Ora, e.FullName AS Punetori, p.ProjectName AS Projekti, t.Location AS Lokacioni, t.TaskTitle AS Detyra, t.Status FROM Tasks t LEFT JOIN Employees e ON e.EmployeeId = t.EmployeeId LEFT JOIN Projects p ON p.ProjectId = t.ProjectId ORDER BY t.TaskDate DESC",
            [
                new("TaskDate", "Data", SqlDbType.Date, true),
                new("StartTime", "Ora", SqlDbType.Time),
                new("EmployeeId", "Punetori", SqlDbType.Int, true, "SELECT EmployeeId AS Id, FullName AS Name FROM Employees WHERE IsActive = 1 ORDER BY FullName"),
                new("ProjectId", "Projekti", SqlDbType.Int, false, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("Location", "Lokacioni", SqlDbType.NVarChar),
                new("TaskTitle", "Detyra", SqlDbType.NVarChar, true),
                new("Status", "Statusi", SqlDbType.NVarChar, true)
            ],
            ["Admin", "Menaxher", "Punetor", "Elektricist"]),

        new("materials", "Depoja", "Materials", "MaterialId",
            "SELECT m.MaterialId, m.Code AS Kodi, m.MaterialName AS Materiali, m.QuantityInStock AS Sasia, m.PurchasePrice AS Blerja, m.SalePrice AS Shitja, s.SupplierName AS Furnitori, m.EntryDate AS Hyrja FROM Materials m LEFT JOIN Suppliers s ON s.SupplierId = m.SupplierId ORDER BY m.MaterialName",
            [
                new("MaterialName", "Emri i materialit", SqlDbType.NVarChar, true),
                new("Code", "Kodi", SqlDbType.NVarChar, true),
                new("QuantityInStock", "Sasia ne depo", SqlDbType.Decimal, true),
                new("PurchasePrice", "Cmimi bleres", SqlDbType.Decimal),
                new("SalePrice", "Cmimi shites", SqlDbType.Decimal),
                new("SupplierId", "Furnitori", SqlDbType.Int, false, "SELECT SupplierId AS Id, SupplierName AS Name FROM Suppliers ORDER BY SupplierName"),
                new("EntryDate", "Data e hyrjes", SqlDbType.Date)
            ],
            ["Admin", "Menaxher"]),

        new("projectmaterials", "Materialet ne projekt", "ProjectMaterials", "ProjectMaterialId",
            "SELECT pm.ProjectMaterialId, p.ProjectName AS Projekti, m.MaterialName AS Materiali, pm.QuantityUsed AS Sasia, pm.UnitSalePrice AS Cmimi, pm.UsedAt AS Data FROM ProjectMaterials pm INNER JOIN Projects p ON p.ProjectId = pm.ProjectId INNER JOIN Materials m ON m.MaterialId = pm.MaterialId ORDER BY pm.UsedAt DESC",
            [
                new("ProjectId", "Projekti", SqlDbType.Int, true, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("MaterialId", "Materiali", SqlDbType.Int, true, "SELECT MaterialId AS Id, MaterialName AS Name FROM Materials ORDER BY MaterialName"),
                new("QuantityUsed", "Sasia e perdorur", SqlDbType.Decimal, true),
                new("UnitSalePrice", "Cmimi shites/njesi", SqlDbType.Decimal, true)
            ],
            ["Admin", "Menaxher", "Punetor", "Elektricist"]),

        new("suppliers", "Furnitoret", "Suppliers", "SupplierId",
            "SELECT SupplierId, SupplierName AS Furnitori, Phone AS Telefoni, Email, Address AS Adresa FROM Suppliers ORDER BY SupplierName",
            [
                new("SupplierName", "Emri i furnitorit", SqlDbType.NVarChar, true),
                new("Phone", "Telefoni", SqlDbType.NVarChar),
                new("Email", "Email", SqlDbType.NVarChar),
                new("Address", "Adresa", SqlDbType.NVarChar)
            ],
            ["Admin", "Menaxher"]),

        new("offers", "Ofertat", "Offers", "OfferId",
            "SELECT o.OfferId, o.OfferNumber AS Oferta, c.FullName AS Klienti, o.MaterialCost AS Materialet, o.LaborCost AS Puna, o.VatAmount AS TVSH, o.TotalAmount AS Totali, o.Status FROM Offers o INNER JOIN Clients c ON c.ClientId = o.ClientId ORDER BY o.OfferDate DESC",
            [
                new("OfferNumber", "Numri i ofertes", SqlDbType.NVarChar, true),
                new("ClientId", "Klienti", SqlDbType.Int, true, "SELECT ClientId AS Id, FullName AS Name FROM Clients ORDER BY FullName"),
                new("OfferDate", "Data", SqlDbType.Date, true),
                new("Description", "Pershkrimi i punes", SqlDbType.NVarChar),
                new("MaterialCost", "Cmimi i materialeve", SqlDbType.Decimal),
                new("LaborCost", "Cmimi i punes", SqlDbType.Decimal),
                new("VatAmount", "TVSH", SqlDbType.Decimal),
                new("TotalAmount", "Totali", SqlDbType.Decimal),
                new("Status", "Statusi", SqlDbType.NVarChar, true)
            ],
            ["Admin", "Menaxher", "Financa"]),

        new("invoices", "Faturat", "Invoices", "InvoiceId",
            "SELECT i.InvoiceId, i.InvoiceNumber AS Fatura, c.FullName AS Klienti, i.InvoiceDate AS Data, i.TotalAmount AS Totali, i.PaidAmount AS Paguar, i.BalanceDue AS Borxhi, i.Status FROM Invoices i INNER JOIN Clients c ON c.ClientId = i.ClientId ORDER BY i.InvoiceDate DESC",
            [
                new("InvoiceNumber", "Numri i fatures", SqlDbType.NVarChar, true),
                new("ClientId", "Klienti", SqlDbType.Int, true, "SELECT ClientId AS Id, FullName AS Name FROM Clients ORDER BY FullName"),
                new("ProjectId", "Projekti", SqlDbType.Int, false, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("InvoiceDate", "Data e fatures", SqlDbType.Date, true),
                new("ServiceDescription", "Projekti / sherbimi", SqlDbType.NVarChar),
                new("MaterialsAmount", "Materialet", SqlDbType.Decimal),
                new("LaborAmount", "Puna", SqlDbType.Decimal),
                new("TotalAmount", "Totali", SqlDbType.Decimal, true),
                new("PaidAmount", "Pagesa e kryer", SqlDbType.Decimal),
                new("Status", "Statusi", SqlDbType.NVarChar, true)
            ],
            ["Admin", "Menaxher", "Financa"]),

        new("payments", "Pagesat", "Payments", "PaymentId",
            "SELECT pay.PaymentId, i.InvoiceNumber AS Fatura, c.FullName AS Klienti, pay.PaymentDate AS Data, pay.Amount AS Shuma, pay.PaymentMethod AS Metoda, pay.Notes AS Shenime FROM Payments pay INNER JOIN Invoices i ON i.InvoiceId = pay.InvoiceId INNER JOIN Clients c ON c.ClientId = i.ClientId ORDER BY pay.PaymentDate DESC",
            [
                new("InvoiceId", "Fatura", SqlDbType.Int, true, "SELECT InvoiceId AS Id, InvoiceNumber AS Name FROM Invoices ORDER BY InvoiceDate DESC"),
                new("PaymentDate", "Data", SqlDbType.Date, true),
                new("Amount", "Shuma", SqlDbType.Decimal, true),
                new("PaymentMethod", "Metoda", SqlDbType.NVarChar),
                new("Notes", "Shenime", SqlDbType.NVarChar)
            ],
            ["Admin", "Menaxher", "Financa"]),

        new("workhours", "Oret e punes", "WorkHours", "WorkHourId",
            "SELECT w.WorkHourId, e.FullName AS Punetori, p.ProjectName AS Projekti, w.WorkDate AS Data, w.HoursWorked AS Ore, w.Description AS Pershkrimi FROM WorkHours w INNER JOIN Employees e ON e.EmployeeId = w.EmployeeId LEFT JOIN Projects p ON p.ProjectId = w.ProjectId ORDER BY w.WorkDate DESC",
            [
                new("EmployeeId", "Punetori", SqlDbType.Int, true, "SELECT EmployeeId AS Id, FullName AS Name FROM Employees WHERE IsActive = 1 ORDER BY FullName"),
                new("ProjectId", "Projekti", SqlDbType.Int, false, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("WorkDate", "Data", SqlDbType.Date, true),
                new("HoursWorked", "Oret", SqlDbType.Decimal, true),
                new("Description", "Pershkrimi", SqlDbType.NVarChar)
            ],
            ["Admin", "Menaxher", "Punetor", "Elektricist"]),

        new("workphotos", "Fotot e punes", "WorkPhotos", "WorkPhotoId",
            "SELECT wp.WorkPhotoId, p.ProjectName AS Projekti, e.FullName AS Punetori, wp.FilePath AS Foto, wp.Caption AS Pershkrimi, wp.UploadedAt AS Ngarkuar FROM WorkPhotos wp INNER JOIN Projects p ON p.ProjectId = wp.ProjectId LEFT JOIN Employees e ON e.EmployeeId = wp.EmployeeId ORDER BY wp.UploadedAt DESC",
            [
                new("ProjectId", "Projekti", SqlDbType.Int, true, "SELECT ProjectId AS Id, ProjectName AS Name FROM Projects ORDER BY ProjectName"),
                new("EmployeeId", "Punetori", SqlDbType.Int, false, "SELECT EmployeeId AS Id, FullName AS Name FROM Employees WHERE IsActive = 1 ORDER BY FullName"),
                new("FilePath", "Rruga e fotos", SqlDbType.NVarChar, true),
                new("Caption", "Pershkrimi", SqlDbType.NVarChar)
            ],
            ["Admin", "Menaxher", "Punetor", "Elektricist"])
    ];
}
