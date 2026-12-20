using System.Data;
using Microsoft.Data.SqlClient;

namespace SmartAssetManager;

public sealed class DatabaseConnection
{
    public const string DatabaseName = "PortfolioAssetDemo";
    private const string MasterConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Trust Server Certificate=True";
    private const string AppConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=PortfolioAssetDemo;Integrated Security=True;Trust Server Certificate=True";

    public SqlConnection GetConnection() => new(AppConnectionString);

    public static void EnsureDatabase()
    {
        using var master = new SqlConnection(MasterConnectionString);
        master.Open();
        using (var cmd = new SqlCommand($"IF DB_ID('{DatabaseName}') IS NULL CREATE DATABASE {DatabaseName};", master))
        {
            cmd.ExecuteNonQuery();
        }

        var db = new DatabaseConnection();
        db.Execute(SchemaSql);
        db.Execute(SeedSql);
    }

    public DataTable GetTable(string query, params SqlParameter[] parameters)
    {
        using var con = GetConnection();
        using var cmd = new SqlCommand(query, con);
        cmd.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public int Execute(string query, params SqlParameter[] parameters)
    {
        using var con = GetConnection();
        using var cmd = new SqlCommand(query, con);
        cmd.Parameters.AddRange(parameters);
        con.Open();
        return cmd.ExecuteNonQuery();
    }

    public object? Scalar(string query, params SqlParameter[] parameters)
    {
        using var con = GetConnection();
        using var cmd = new SqlCommand(query, con);
        cmd.Parameters.AddRange(parameters);
        con.Open();
        return cmd.ExecuteScalar();
    }

    public int ExecuteTransaction(params (string Query, SqlParameter[] Parameters)[] commands)
    {
        using var con = GetConnection();
        con.Open();
        using var tx = con.BeginTransaction();
        try
        {
            var affected = 0;
            foreach (var item in commands)
            {
                using var cmd = new SqlCommand(item.Query, con, tx);
                cmd.Parameters.AddRange(item.Parameters);
                affected += cmd.ExecuteNonQuery();
            }
            tx.Commit();
            return affected;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private const string SchemaSql = """
IF OBJECT_ID('dbo.MaintenanceTickets', 'U') IS NULL
BEGIN
CREATE TABLE MaintenanceTickets (
    TicketID INT IDENTITY(1,1) PRIMARY KEY,
    AssetID INT NOT NULL,
    ReportedByUserID INT NOT NULL,
    ProblemDescription NVARCHAR(500) NOT NULL,
    Priority NVARCHAR(30) NOT NULL,
    TicketStatus NVARCHAR(30) NOT NULL,
    OpenDate DATE NOT NULL,
    ResolvedDate DATE NULL,
    RepairCost DECIMAL(10,2) NULL,
    ResolutionNotes NVARCHAR(500) NULL
);
END;
IF OBJECT_ID('dbo.Loans', 'U') IS NULL
BEGIN
CREATE TABLE Loans (
    LoanID INT IDENTITY(1,1) PRIMARY KEY,
    AssetID INT NOT NULL,
    BorrowerID INT NOT NULL,
    IssuedByUserID INT NOT NULL,
    LoanDate DATE NOT NULL,
    ExpectedReturnDate DATE NOT NULL,
    ActualReturnDate DATE NULL,
    ReturnCondition NVARCHAR(50) NULL,
    LoanStatus NVARCHAR(30) NOT NULL,
    Notes NVARCHAR(255) NULL
);
END;
IF OBJECT_ID('dbo.Assets', 'U') IS NULL
BEGIN
CREATE TABLE Assets (
    AssetID INT IDENTITY(1,1) PRIMARY KEY,
    AssetName NVARCHAR(100) NOT NULL,
    CategoryID INT NOT NULL,
    SerialNumber NVARCHAR(100) NOT NULL UNIQUE,
    Brand NVARCHAR(80) NULL,
    Model NVARCHAR(80) NULL,
    PurchaseDate DATE NULL,
    PurchasePrice DECIMAL(10,2) NULL,
    Location NVARCHAR(100) NULL,
    Status NVARCHAR(30) NOT NULL,
    Notes NVARCHAR(255) NULL
);
END;
IF OBJECT_ID('dbo.Borrowers', 'U') IS NULL
BEGIN
CREATE TABLE Borrowers (
    BorrowerID INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(80) NOT NULL,
    LastName NVARCHAR(80) NOT NULL,
    BorrowerType NVARCHAR(30) NOT NULL,
    Email NVARCHAR(100) NULL,
    Phone NVARCHAR(30) NULL,
    ClassOrDepartment NVARCHAR(100) NULL
);
END;
IF OBJECT_ID('dbo.Categories', 'U') IS NULL
BEGIN
CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(80) NOT NULL UNIQUE,
    Description NVARCHAR(255) NULL
);
END;
IF OBJECT_ID('dbo.Users', 'U') IS NULL
BEGIN
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1
);
END;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Assets_Categories')
    ALTER TABLE Assets ADD CONSTRAINT FK_Assets_Categories FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Loans_Assets')
    ALTER TABLE Loans ADD CONSTRAINT FK_Loans_Assets FOREIGN KEY (AssetID) REFERENCES Assets(AssetID);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Loans_Borrowers')
    ALTER TABLE Loans ADD CONSTRAINT FK_Loans_Borrowers FOREIGN KEY (BorrowerID) REFERENCES Borrowers(BorrowerID);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Loans_Users')
    ALTER TABLE Loans ADD CONSTRAINT FK_Loans_Users FOREIGN KEY (IssuedByUserID) REFERENCES Users(UserID);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_MaintenanceTickets_Assets')
    ALTER TABLE MaintenanceTickets ADD CONSTRAINT FK_MaintenanceTickets_Assets FOREIGN KEY (AssetID) REFERENCES Assets(AssetID);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_MaintenanceTickets_Users')
    ALTER TABLE MaintenanceTickets ADD CONSTRAINT FK_MaintenanceTickets_Users FOREIGN KEY (ReportedByUserID) REFERENCES Users(UserID);
""";

    private const string SeedSql = """
IF NOT EXISTS (SELECT 1 FROM Users)
INSERT INTO Users (FullName, Username, PasswordHash, Role, IsActive) VALUES
('System Administrator', 'admin', 'admin123', 'Admin', 1),
('Staff User', 'staff', 'staff123', 'Staff', 1);

IF NOT EXISTS (SELECT 1 FROM Categories)
INSERT INTO Categories (CategoryName, Description) VALUES
('Laptop', 'Portable computers used by students and staff'),
('Projector', 'Classroom projection devices'),
('Router', 'Network routing equipment'),
('Switch', 'Network switching equipment'),
('Printer', 'Printing devices'),
('Camera', 'Photo and video recording devices'),
('Cable', 'HDMI, USB and network cables'),
('Lab Equipment', 'Equipment used in IT laboratories');

IF NOT EXISTS (SELECT 1 FROM Borrowers)
INSERT INTO Borrowers (FirstName, LastName, BorrowerType, Email, Phone, ClassOrDepartment) VALUES
('Arben', 'Gashi', 'Teacher', 'demo14@example.invalid', '000000003', 'IT Department'),
('Drita', 'Hoxha', 'Teacher', 'demo15@example.invalid', '000000004', 'Science Department'),
('Elira', 'Krasniqi', 'Student', 'demo16@example.invalid', '000000014', 'XI/1'),
('Blerim', 'Maliqi', 'Staff', 'demo17@example.invalid', '000000015', 'Administration'),
('Nora', 'Berisha', 'Student', 'demo18@example.invalid', '000000016', 'X/2'),
('Gent', 'Ahmeti', 'Student', 'demo19@example.invalid', '000000017', 'XII/1'),
('Luan', 'Kelmendi', 'Teacher', 'demo20@example.invalid', '000000018', 'Math Department'),
('Mira', 'Rexha', 'Staff', 'demo21@example.invalid', '000000019', 'Library'),
('Arian', 'Morina', 'External', 'demo22@example.invalid', '000000020', 'Partner'),
('Teuta', 'Koci', 'Teacher', 'demo23@example.invalid', '000000021', 'Language Department');

IF NOT EXISTS (SELECT 1 FROM Assets)
INSERT INTO Assets (AssetName, CategoryID, SerialNumber, Brand, Model, PurchaseDate, PurchasePrice, Location, Status, Notes) VALUES
('Laptop Dell 5420', 1, 'DL5420-001', 'Dell', 'Latitude 5420', '2024-09-01', 650.00, 'Lab 1', 'Available', 'Good condition'),
('Laptop HP 450', 1, 'HP450-001', 'HP', 'ProBook 450', '2024-02-12', 590.00, 'Lab 2', 'Borrowed', 'Teacher laptop'),
('Laptop Lenovo E14', 1, 'LNE14-001', 'Lenovo', 'ThinkPad E14', '2023-11-07', 610.00, 'Lab 1', 'Available', ''),
('Projector Epson X49', 2, 'EPX49-001', 'Epson', 'X49', '2023-10-15', 420.00, 'Room 203', 'Available', 'Classroom projector'),
('Projector BenQ MX', 2, 'BNQMX-001', 'BenQ', 'MX560', '2022-09-01', 380.00, 'Room 101', 'Borrowed', ''),
('MikroTik Router', 3, 'MT-RB-001', 'MikroTik', 'RB5009', '2024-01-12', 220.00, 'Server Room', 'Available', 'Network device'),
('Cisco Switch 24P', 4, 'CSW24-001', 'Cisco', 'SG350', '2023-03-22', 310.00, 'Server Room', 'In Maintenance', ''),
('HP LaserJet', 5, 'HPLJ-001', 'HP', 'LaserJet Pro', '2022-05-10', 190.00, 'Administration', 'Available', ''),
('Canon Camera', 6, 'CN-CAM-001', 'Canon', 'EOS 250D', '2023-05-20', 500.00, 'Media Room', 'Available', 'Used by media club'),
('HDMI Cable 10m', 7, 'HDMI10-001', 'Generic', '10m', '2025-01-10', 15.00, 'Storage', 'Available', ''),
('USB-C Dock', 7, 'USBCD-001', 'Dell', 'WD19', '2023-08-14', 130.00, 'Lab 2', 'Damaged', 'Broken port'),
('Arduino Kit', 8, 'ARDKIT-001', 'Arduino', 'Starter Kit', '2024-04-01', 85.00, 'Lab 3', 'Available', ''),
('3D Printer', 8, 'PR3D-001', 'Creality', 'Ender 3', '2022-12-18', 260.00, 'Lab 3', 'In Maintenance', ''),
('Document Camera', 6, 'DOCCAM-001', 'Aver', 'U50', '2023-09-30', 210.00, 'Room 105', 'Available', ''),
('Network Cable Tester', 8, 'NETTEST-001', 'Fluke', 'MS2', '2021-06-11', 180.00, 'Server Room', 'Available', '');

IF NOT EXISTS (SELECT 1 FROM Loans)
INSERT INTO Loans (AssetID, BorrowerID, IssuedByUserID, LoanDate, ExpectedReturnDate, ActualReturnDate, ReturnCondition, LoanStatus, Notes) VALUES
(2, 1, 1, '2026-05-10', '2026-05-25', NULL, NULL, 'Active', 'For classroom use'),
(5, 2, 1, '2026-05-01', '2026-05-15', NULL, NULL, 'Active', 'Late return test'),
(1, 3, 2, '2026-04-10', '2026-04-12', '2026-04-12', 'Good', 'Returned', ''),
(4, 4, 2, '2026-04-20', '2026-04-21', '2026-04-21', 'Good', 'Returned', ''),
(9, 5, 1, '2026-04-24', '2026-04-30', '2026-04-30', 'Good', 'Returned', '');

IF NOT EXISTS (SELECT 1 FROM MaintenanceTickets)
INSERT INTO MaintenanceTickets (AssetID, ReportedByUserID, ProblemDescription, Priority, TicketStatus, OpenDate, ResolvedDate, RepairCost, ResolutionNotes) VALUES
(7, 1, 'Switch fan is noisy and overheating.', 'High', 'Open', '2026-05-14', NULL, 0, NULL),
(13, 2, 'Nozzle clogged during printing.', 'Medium', 'In Progress', '2026-05-12', NULL, 25.00, 'Replacement nozzle ordered'),
(11, 1, 'USB-C port is physically damaged.', 'High', 'Open', '2026-05-09', NULL, 0, NULL);
""";
}

public sealed record CurrentUser(int UserId, string FullName, string Username, string Role);
