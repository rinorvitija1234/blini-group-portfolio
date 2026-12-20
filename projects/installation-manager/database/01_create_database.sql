SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID('PortfolioElectricalDemo') IS NULL
BEGIN
    CREATE DATABASE PortfolioElectricalDemo;
END
GO

USE PortfolioElectricalDemo;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE TABLE Roles (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE Employees (
    EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(160) NOT NULL,
    Position NVARCHAR(80) NOT NULL,
    Phone NVARCHAR(50) NULL,
    Salary DECIMAL(18,2) NULL,
    ScheduleInfo NVARCHAR(250) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT 1
);

CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(80) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(128) NOT NULL,
    RoleId INT NOT NULL FOREIGN KEY REFERENCES Roles(RoleId),
    EmployeeId INT NULL FOREIGN KEY REFERENCES Employees(EmployeeId),
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);

CREATE TABLE Clients (
    ClientId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(180) NOT NULL,
    Phone NVARCHAR(60) NULL,
    Email NVARCHAR(120) NULL,
    Address NVARCHAR(250) NULL,
    ClientType NVARCHAR(30) NOT NULL CONSTRAINT CK_Clients_Type CHECK (ClientType IN ('Privat','Biznes')),
    Balance DECIMAL(18,2) NOT NULL CONSTRAINT DF_Clients_Balance DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Clients_CreatedAt DEFAULT SYSUTCDATETIME()
);

CREATE TABLE Suppliers (
    SupplierId INT IDENTITY(1,1) PRIMARY KEY,
    SupplierName NVARCHAR(160) NOT NULL,
    Phone NVARCHAR(60) NULL,
    Email NVARCHAR(120) NULL,
    Address NVARCHAR(250) NULL
);

CREATE TABLE Materials (
    MaterialId INT IDENTITY(1,1) PRIMARY KEY,
    MaterialName NVARCHAR(160) NOT NULL,
    Code NVARCHAR(80) NOT NULL UNIQUE,
    QuantityInStock DECIMAL(18,2) NOT NULL CONSTRAINT DF_Materials_Qty DEFAULT 0,
    PurchasePrice DECIMAL(18,2) NULL,
    SalePrice DECIMAL(18,2) NULL,
    SupplierId INT NULL FOREIGN KEY REFERENCES Suppliers(SupplierId),
    EntryDate DATE NULL
);

CREATE TABLE Projects (
    ProjectId INT IDENTITY(1,1) PRIMARY KEY,
    ProjectName NVARCHAR(180) NOT NULL,
    ClientId INT NOT NULL FOREIGN KEY REFERENCES Clients(ClientId),
    WorkAddress NVARCHAR(250) NULL,
    StartDate DATE NULL,
    EndDate DATE NULL,
    Status NVARCHAR(40) NOT NULL CONSTRAINT CK_Projects_Status CHECK (Status IN ('Ne pritje','Duke u punuar','Perfunduar','Anuluar')),
    Description NVARCHAR(MAX) NULL,
    TotalPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_Projects_Total DEFAULT 0
);

CREATE TABLE ProjectEmployees (
    ProjectEmployeeId INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId INT NOT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    EmployeeId INT NOT NULL FOREIGN KEY REFERENCES Employees(EmployeeId),
    AssignedAt DATETIME2 NOT NULL CONSTRAINT DF_ProjectEmployees_AssignedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_ProjectEmployees UNIQUE(ProjectId, EmployeeId)
);

CREATE TABLE Tasks (
    TaskId INT IDENTITY(1,1) PRIMARY KEY,
    TaskDate DATE NOT NULL,
    StartTime TIME NULL,
    EmployeeId INT NOT NULL FOREIGN KEY REFERENCES Employees(EmployeeId),
    ProjectId INT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    Location NVARCHAR(250) NULL,
    TaskTitle NVARCHAR(200) NOT NULL,
    Status NVARCHAR(40) NOT NULL CONSTRAINT CK_Tasks_Status CHECK (Status IN ('Ne pritje','Duke u punuar','Perfunduar','Anuluar'))
);

CREATE TABLE Offers (
    OfferId INT IDENTITY(1,1) PRIMARY KEY,
    OfferNumber NVARCHAR(50) NOT NULL UNIQUE,
    ClientId INT NOT NULL FOREIGN KEY REFERENCES Clients(ClientId),
    OfferDate DATE NOT NULL,
    Description NVARCHAR(MAX) NULL,
    MaterialCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_Offers_Material DEFAULT 0,
    LaborCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_Offers_Labor DEFAULT 0,
    VatAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Offers_Vat DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Offers_Total DEFAULT 0,
    Status NVARCHAR(40) NOT NULL CONSTRAINT CK_Offers_Status CHECK (Status IN ('Pranuar','Refuzuar','Ne pritje'))
);

CREATE TABLE Invoices (
    InvoiceId INT IDENTITY(1,1) PRIMARY KEY,
    InvoiceNumber NVARCHAR(50) NOT NULL UNIQUE,
    ClientId INT NOT NULL FOREIGN KEY REFERENCES Clients(ClientId),
    ProjectId INT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    InvoiceDate DATE NOT NULL,
    ServiceDescription NVARCHAR(MAX) NULL,
    MaterialsAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_Materials DEFAULT 0,
    LaborAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_Labor DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL,
    PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_Paid DEFAULT 0,
    BalanceDue AS (TotalAmount - PaidAmount) PERSISTED,
    Status NVARCHAR(40) NOT NULL CONSTRAINT CK_Invoices_Status CHECK (Status IN ('Paguar','Pjeserisht paguar','Pa paguar'))
);

CREATE TABLE Payments (
    PaymentId INT IDENTITY(1,1) PRIMARY KEY,
    InvoiceId INT NOT NULL FOREIGN KEY REFERENCES Invoices(InvoiceId),
    PaymentDate DATE NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(60) NULL,
    Notes NVARCHAR(250) NULL
);

CREATE TABLE ProjectMaterials (
    ProjectMaterialId INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId INT NOT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    MaterialId INT NOT NULL FOREIGN KEY REFERENCES Materials(MaterialId),
    QuantityUsed DECIMAL(18,2) NOT NULL,
    UnitSalePrice DECIMAL(18,2) NOT NULL,
    UsedAt DATETIME2 NOT NULL CONSTRAINT DF_ProjectMaterials_UsedAt DEFAULT SYSUTCDATETIME()
);

CREATE TABLE WorkHours (
    WorkHourId INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeId INT NOT NULL FOREIGN KEY REFERENCES Employees(EmployeeId),
    ProjectId INT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    WorkDate DATE NOT NULL,
    HoursWorked DECIMAL(8,2) NOT NULL,
    Description NVARCHAR(300) NULL
);

CREATE TABLE WorkPhotos (
    WorkPhotoId INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId INT NOT NULL FOREIGN KEY REFERENCES Projects(ProjectId),
    EmployeeId INT NULL FOREIGN KEY REFERENCES Employees(EmployeeId),
    FilePath NVARCHAR(500) NOT NULL,
    Caption NVARCHAR(250) NULL,
    UploadedAt DATETIME2 NOT NULL CONSTRAINT DF_WorkPhotos_UploadedAt DEFAULT SYSUTCDATETIME()
);

CREATE TABLE AuditLogs (
    AuditLogId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    ActionType NVARCHAR(40) NOT NULL,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId INT NULL,
    Description NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE OR ALTER TRIGGER TRG_Payments_RecalculateInvoice
ON Payments
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH ChangedInvoices AS (
        SELECT InvoiceId FROM inserted
        UNION
        SELECT InvoiceId FROM deleted
    )
    UPDATE i
    SET PaidAmount = COALESCE(p.TotalPaid, 0),
        Status = CASE
            WHEN COALESCE(p.TotalPaid, 0) >= i.TotalAmount THEN 'Paguar'
            WHEN COALESCE(p.TotalPaid, 0) > 0 THEN 'Pjeserisht paguar'
            ELSE 'Pa paguar'
        END
    FROM Invoices i
    INNER JOIN ChangedInvoices c ON c.InvoiceId = i.InvoiceId
    OUTER APPLY (SELECT SUM(Amount) AS TotalPaid FROM Payments WHERE InvoiceId = i.InvoiceId) p;
END
GO

CREATE OR ALTER TRIGGER TRG_Invoices_RecalculateClientBalance
ON Invoices
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH ChangedClients AS (
        SELECT ClientId FROM inserted
        UNION
        SELECT ClientId FROM deleted
    )
    UPDATE c
    SET Balance = COALESCE(x.Balance, 0)
    FROM Clients c
    INNER JOIN ChangedClients cc ON cc.ClientId = c.ClientId
    OUTER APPLY (SELECT SUM(BalanceDue) AS Balance FROM Invoices WHERE ClientId = c.ClientId) x;
END
GO

CREATE OR ALTER TRIGGER TRG_ProjectMaterials_UpdateStock
ON ProjectMaterials
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE m
    SET QuantityInStock = QuantityInStock - x.QuantityDelta
    FROM Materials m
    INNER JOIN (
        SELECT MaterialId, SUM(QuantityDelta) AS QuantityDelta
        FROM (
            SELECT MaterialId, QuantityUsed AS QuantityDelta FROM inserted
            UNION ALL
            SELECT MaterialId, -QuantityUsed AS QuantityDelta FROM deleted
        ) d
        GROUP BY MaterialId
    ) x ON x.MaterialId = m.MaterialId;
END
GO
