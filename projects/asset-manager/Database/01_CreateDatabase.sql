CREATE DATABASE PortfolioAssetDemo;
GO
USE PortfolioAssetDemo;
GO

CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(80) NOT NULL UNIQUE,
    Description NVARCHAR(255)
);

CREATE TABLE Assets (
    AssetID INT IDENTITY(1,1) PRIMARY KEY,
    AssetName NVARCHAR(100) NOT NULL,
    CategoryID INT NOT NULL,
    SerialNumber NVARCHAR(100) NOT NULL UNIQUE,
    Brand NVARCHAR(80),
    Model NVARCHAR(80),
    PurchaseDate DATE,
    PurchasePrice DECIMAL(10,2),
    Location NVARCHAR(100),
    Status NVARCHAR(30) NOT NULL,
    Notes NVARCHAR(255),
    CONSTRAINT FK_Assets_Categories FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
);

CREATE TABLE Borrowers (
    BorrowerID INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(80) NOT NULL,
    LastName NVARCHAR(80) NOT NULL,
    BorrowerType NVARCHAR(30) NOT NULL,
    Email NVARCHAR(100),
    Phone NVARCHAR(30),
    ClassOrDepartment NVARCHAR(100)
);

CREATE TABLE Loans (
    LoanID INT IDENTITY(1,1) PRIMARY KEY,
    AssetID INT NOT NULL,
    BorrowerID INT NOT NULL,
    IssuedByUserID INT NOT NULL,
    LoanDate DATE NOT NULL,
    ExpectedReturnDate DATE NOT NULL,
    ActualReturnDate DATE,
    ReturnCondition NVARCHAR(50),
    LoanStatus NVARCHAR(30) NOT NULL,
    Notes NVARCHAR(255),
    CONSTRAINT FK_Loans_Assets FOREIGN KEY (AssetID) REFERENCES Assets(AssetID),
    CONSTRAINT FK_Loans_Borrowers FOREIGN KEY (BorrowerID) REFERENCES Borrowers(BorrowerID),
    CONSTRAINT FK_Loans_Users FOREIGN KEY (IssuedByUserID) REFERENCES Users(UserID)
);

CREATE TABLE MaintenanceTickets (
    TicketID INT IDENTITY(1,1) PRIMARY KEY,
    AssetID INT NOT NULL,
    ReportedByUserID INT NOT NULL,
    ProblemDescription NVARCHAR(500) NOT NULL,
    Priority NVARCHAR(30) NOT NULL,
    TicketStatus NVARCHAR(30) NOT NULL,
    OpenDate DATE NOT NULL,
    ResolvedDate DATE,
    RepairCost DECIMAL(10,2),
    ResolutionNotes NVARCHAR(500),
    CONSTRAINT FK_MaintenanceTickets_Assets FOREIGN KEY (AssetID) REFERENCES Assets(AssetID),
    CONSTRAINT FK_MaintenanceTickets_Users FOREIGN KEY (ReportedByUserID) REFERENCES Users(UserID)
);
