USE PortfolioElectricalDemo;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

INSERT INTO Roles (RoleName)
SELECT v.RoleName
FROM (VALUES ('Admin'), ('Menaxher'), ('Elektricist'), ('Punetor'), ('Financa')) v(RoleName)
WHERE NOT EXISTS (SELECT 1 FROM Roles r WHERE r.RoleName = v.RoleName);

IF NOT EXISTS (SELECT 1 FROM Employees WHERE FullName = 'Administrator')
BEGIN
    INSERT INTO Employees (FullName, Position, Phone, Salary, ScheduleInfo)
    VALUES ('Administrator', 'Menaxher', '000000025', 0, 'Full time');
END

IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = 'admin')
BEGIN
    INSERT INTO Users (Username, PasswordHash, RoleId, EmployeeId)
    SELECT 'admin',
           '3EB3FE66B31E3B4D10FA70B5CAD49C7112294AF6AE4E476A1C405155D45AA121',
           r.RoleId,
           e.EmployeeId
    FROM Roles r
    CROSS JOIN Employees e
    WHERE r.RoleName = 'Admin' AND e.FullName = 'Administrator';
END

IF NOT EXISTS (SELECT 1 FROM Suppliers WHERE SupplierName = 'Elektro Furnizimi')
BEGIN
    INSERT INTO Suppliers (SupplierName, Phone, Email, Address)
    VALUES ('Elektro Furnizimi', '000000026', 'demo28@example.invalid', 'Prishtine');
END

IF NOT EXISTS (SELECT 1 FROM Materials WHERE Code = 'KAB-3X25')
BEGIN
    INSERT INTO Materials (MaterialName, Code, QuantityInStock, PurchasePrice, SalePrice, SupplierId, EntryDate)
    SELECT 'Kabllo 3x2.5', 'KAB-3X25', 300, 0.55, 0.85, SupplierId, CAST(GETDATE() AS DATE)
    FROM Suppliers WHERE SupplierName = 'Elektro Furnizimi';

    INSERT INTO Materials (MaterialName, Code, QuantityInStock, PurchasePrice, SalePrice, SupplierId, EntryDate)
    SELECT 'Priza standard', 'PRZ-STD', 120, 1.20, 2.00, SupplierId, CAST(GETDATE() AS DATE)
    FROM Suppliers WHERE SupplierName = 'Elektro Furnizimi';
END

IF NOT EXISTS (SELECT 1 FROM Materials WHERE Code = 'AUT-16A')
BEGIN
    INSERT INTO Materials (MaterialName, Code, QuantityInStock, PurchasePrice, SalePrice, SupplierId, EntryDate)
    SELECT 'Automat 16A', 'AUT-16A', 7, 3.20, 5.50, SupplierId, CAST(GETDATE() AS DATE)
    FROM Suppliers WHERE SupplierName = 'Elektro Furnizimi';
END

IF NOT EXISTS (SELECT 1 FROM Clients WHERE FullName = 'Klient Demo')
BEGIN
    INSERT INTO Clients (FullName, Phone, Email, Address, ClientType)
    VALUES ('Klient Demo', '000000027', 'demo29@example.invalid', 'Prizren', 'Privat');
END

IF NOT EXISTS (SELECT 1 FROM Clients WHERE FullName = 'NTP Drita')
BEGIN
    INSERT INTO Clients (FullName, Phone, Email, Address, ClientType)
    VALUES ('NTP Drita', '000000028', 'demo30@example.invalid', 'Prishtine', 'Biznes');
END

IF NOT EXISTS (SELECT 1 FROM Employees WHERE FullName = 'Arben Krasniqi')
BEGIN
    INSERT INTO Employees (FullName, Position, Phone, Salary, ScheduleInfo)
    VALUES ('Arben Krasniqi', 'Elektricist', '000000002', 650, 'Hene-Premte 08:00-16:00'),
           ('Ilir Berisha', 'Ndihmes', '000000029', 450, 'Hene-Premte 08:00-16:00');
END

IF NOT EXISTS (SELECT 1 FROM Projects WHERE ProjectName = 'Instalim elektrik - Banesa Demo')
BEGIN
    INSERT INTO Projects (ProjectName, ClientId, WorkAddress, StartDate, EndDate, Status, Description, TotalPrice)
    SELECT 'Instalim elektrik - Banesa Demo', ClientId, 'Prizren, Lagjja Ortakoll', DATEADD(DAY, -3, CAST(GETDATE() AS DATE)), NULL,
           'Duke u punuar', 'Instalim i prizave, ndricimit dhe automateve per banese.', 850.00
    FROM Clients WHERE FullName = 'Klient Demo';
END

IF NOT EXISTS (SELECT 1 FROM Projects WHERE ProjectName = 'Servis ndricimi - NTP Drita')
BEGIN
    INSERT INTO Projects (ProjectName, ClientId, WorkAddress, StartDate, EndDate, Status, Description, TotalPrice)
    SELECT 'Servis ndricimi - NTP Drita', ClientId, 'Prishtine, Zona Industriale', CAST(GETDATE() AS DATE), NULL,
           'Ne pritje', 'Kontroll dhe nderrim i ndricimit ne objekt afarist.', 420.00
    FROM Clients WHERE FullName = 'NTP Drita';
END

IF NOT EXISTS (SELECT 1 FROM ProjectEmployees)
BEGIN
    INSERT INTO ProjectEmployees (ProjectId, EmployeeId)
    SELECT p.ProjectId, e.EmployeeId
    FROM Projects p
    CROSS JOIN Employees e
    WHERE p.ProjectName = 'Instalim elektrik - Banesa Demo'
      AND e.FullName IN ('Arben Krasniqi', 'Ilir Berisha');
END

IF NOT EXISTS (SELECT 1 FROM Tasks WHERE TaskTitle = 'Montimi i prizave dhe ndricimit')
BEGIN
    INSERT INTO Tasks (TaskDate, StartTime, EmployeeId, ProjectId, Location, TaskTitle, Status)
    SELECT CAST(GETDATE() AS DATE), '08:30', e.EmployeeId, p.ProjectId, p.WorkAddress, 'Montimi i prizave dhe ndricimit', 'Duke u punuar'
    FROM Employees e
    CROSS JOIN Projects p
    WHERE e.FullName = 'Arben Krasniqi' AND p.ProjectName = 'Instalim elektrik - Banesa Demo';
END

IF NOT EXISTS (SELECT 1 FROM Invoices WHERE InvoiceNumber = 'FAT-2026-0001')
BEGIN
    INSERT INTO Invoices (InvoiceNumber, ClientId, ProjectId, InvoiceDate, ServiceDescription, MaterialsAmount, LaborAmount, TotalAmount, PaidAmount, Status)
    SELECT 'FAT-2026-0001', c.ClientId, p.ProjectId, CAST(GETDATE() AS DATE),
           'Instalim elektrik - faza e pare', 230.00, 370.00, 600.00, 0, 'Pa paguar'
    FROM Clients c
    INNER JOIN Projects p ON p.ClientId = c.ClientId
    WHERE c.FullName = 'Klient Demo' AND p.ProjectName = 'Instalim elektrik - Banesa Demo';
END

IF NOT EXISTS (SELECT 1 FROM Invoices WHERE InvoiceNumber = 'FAT-2026-0002')
BEGIN
    INSERT INTO Invoices (InvoiceNumber, ClientId, ProjectId, InvoiceDate, ServiceDescription, MaterialsAmount, LaborAmount, TotalAmount, PaidAmount, Status)
    SELECT 'FAT-2026-0002', c.ClientId, p.ProjectId, DATEADD(DAY, -1, CAST(GETDATE() AS DATE)),
           'Servis ndricimi dhe kontroll teknik', 120.00, 180.00, 300.00, 0, 'Pa paguar'
    FROM Clients c
    INNER JOIN Projects p ON p.ClientId = c.ClientId
    WHERE c.FullName = 'NTP Drita' AND p.ProjectName = 'Servis ndricimi - NTP Drita';
END

IF NOT EXISTS (SELECT 1 FROM Payments WHERE Notes = 'Pagese demo')
BEGIN
    INSERT INTO Payments (InvoiceId, PaymentDate, Amount, PaymentMethod, Notes)
    SELECT InvoiceId, CAST(GETDATE() AS DATE), 150.00, 'Cash', 'Pagese demo'
    FROM Invoices WHERE InvoiceNumber = 'FAT-2026-0002';
END
GO
