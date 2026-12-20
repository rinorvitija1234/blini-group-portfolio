USE PortfolioLibraryDemo;
GO

INSERT INTO Books (Title, Author, ISBN, Category, Quantity, AvailableQty) VALUES
('Kronike ne gur', 'Ismail Kadare', '978-99956-87-01-1', 'Roman', 6, 5),
('Prilli i thyer', 'Ismail Kadare', '978-99956-87-02-8', 'Roman', 4, 4),
('Matematika 10', 'Grup Autoresh', '978-9951-16-120-1', 'Shkollor', 10, 10),
('Bazat e Programimit', 'Arben Dervishi', '978-9951-16-221-5', 'Teknologji', 3, 2);

INSERT INTO Members (FirstName, LastName, MemberType, Email, Phone) VALUES
('Elira', 'Hoxha', 'Student', 'demo4@example.invalid', '000000003'),
('Ardit', 'Krasniqi', 'Student', 'demo5@example.invalid', '000000004'),
('Mira', 'Berisha', 'Teacher', 'demo6@example.invalid', '000000005');

INSERT INTO Loans (BookID, MemberID, LoanDate, ExpectedReturnDate, ActualReturnDate, LoanStatus)
VALUES (1, 1, DATEADD(day, -4, GETDATE()), DATEADD(day, 10, GETDATE()), NULL, 'Active'),
       (4, 3, DATEADD(day, -20, GETDATE()), DATEADD(day, -6, GETDATE()), NULL, 'Active');
