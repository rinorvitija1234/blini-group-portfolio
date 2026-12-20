USE PortfolioAssetDemo;
GO

INSERT INTO Users (FullName, Username, PasswordHash, Role, IsActive) VALUES
('System Administrator', 'admin', 'admin123', 'Admin', 1),
('Staff User', 'staff', 'staff123', 'Staff', 1);

INSERT INTO Categories (CategoryName, Description) VALUES
('Laptop', 'Portable computers used by students and staff'),
('Projector', 'Classroom projection devices'),
('Router', 'Network routing equipment'),
('Switch', 'Network switching equipment'),
('Printer', 'Printing devices'),
('Camera', 'Photo and video recording devices'),
('Cable', 'HDMI, USB and network cables'),
('Lab Equipment', 'Equipment used in IT laboratories');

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

INSERT INTO Loans (AssetID, BorrowerID, IssuedByUserID, LoanDate, ExpectedReturnDate, ActualReturnDate, ReturnCondition, LoanStatus, Notes) VALUES
(2, 1, 1, '2026-05-10', '2026-05-25', NULL, NULL, 'Active', 'For classroom use'),
(5, 2, 1, '2026-05-01', '2026-05-15', NULL, NULL, 'Active', 'Late return test'),
(1, 3, 2, '2026-04-10', '2026-04-12', '2026-04-12', 'Good', 'Returned', ''),
(4, 4, 2, '2026-04-20', '2026-04-21', '2026-04-21', 'Good', 'Returned', ''),
(9, 5, 1, '2026-04-24', '2026-04-30', '2026-04-30', 'Good', 'Returned', '');

INSERT INTO MaintenanceTickets (AssetID, ReportedByUserID, ProblemDescription, Priority, TicketStatus, OpenDate, ResolvedDate, RepairCost, ResolutionNotes) VALUES
(7, 1, 'Switch fan is noisy and overheating.', 'High', 'Open', '2026-05-14', NULL, 0, NULL),
(13, 2, 'Nozzle clogged during printing.', 'Medium', 'In Progress', '2026-05-12', NULL, 25.00, 'Replacement nozzle ordered'),
(11, 1, 'USB-C port is physically damaged.', 'High', 'Open', '2026-05-09', NULL, 0, NULL);
