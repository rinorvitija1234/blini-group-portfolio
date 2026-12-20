CREATE DATABASE PortfolioLibraryDemo;
GO

USE PortfolioLibraryDemo;
GO

CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(100) NOT NULL,
    Role NVARCHAR(20) NOT NULL
);

CREATE TABLE Books (
    BookID INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(150) NOT NULL,
    Author NVARCHAR(100) NOT NULL,
    ISBN NVARCHAR(50) NOT NULL UNIQUE,
    Category NVARCHAR(80),
    Quantity INT NOT NULL,
    AvailableQty INT NOT NULL
);

CREATE TABLE Members (
    MemberID INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(80) NOT NULL,
    LastName NVARCHAR(80) NOT NULL,
    MemberType NVARCHAR(30) NOT NULL,
    Email NVARCHAR(100),
    Phone NVARCHAR(30)
);

CREATE TABLE Loans (
    LoanID INT IDENTITY(1,1) PRIMARY KEY,
    BookID INT NOT NULL,
    MemberID INT NOT NULL,
    LoanDate DATE NOT NULL,
    ExpectedReturnDate DATE NOT NULL,
    ActualReturnDate DATE,
    LoanStatus NVARCHAR(30) NOT NULL,
    FOREIGN KEY (BookID) REFERENCES Books(BookID),
    FOREIGN KEY (MemberID) REFERENCES Members(MemberID)
);

INSERT INTO Users (FullName, Username, Password, Role)
VALUES ('System Admin', 'admin', 'admin123', 'Admin');
