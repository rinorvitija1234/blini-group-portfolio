SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID(N'PortfolioAppointmentsDemo') IS NULL
BEGIN
    CREATE DATABASE PortfolioAppointmentsDemo;
END
GO

USE PortfolioAppointmentsDemo;
GO

IF OBJECT_ID(N'dbo.Payments', N'U') IS NOT NULL DROP TABLE dbo.Payments;
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL DROP TABLE dbo.Invoices;
IF OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL DROP TABLE dbo.Rooms;
IF OBJECT_ID(N'dbo.Prescriptions', N'U') IS NOT NULL DROP TABLE dbo.Prescriptions;
IF OBJECT_ID(N'dbo.MedicalRecords', N'U') IS NOT NULL DROP TABLE dbo.MedicalRecords;
IF OBJECT_ID(N'dbo.Appointments', N'U') IS NOT NULL DROP TABLE dbo.Appointments;
IF OBJECT_ID(N'dbo.Nurses', N'U') IS NOT NULL DROP TABLE dbo.Nurses;
IF OBJECT_ID(N'dbo.Doctors', N'U') IS NOT NULL DROP TABLE dbo.Doctors;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Staff', N'U') IS NOT NULL DROP TABLE dbo.Staff;
IF OBJECT_ID(N'dbo.Patients', N'U') IS NOT NULL DROP TABLE dbo.Patients;
IF OBJECT_ID(N'dbo.Departments', N'U') IS NOT NULL DROP TABLE dbo.Departments;
GO

CREATE TABLE dbo.Departments
(
    DepartmentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Departments PRIMARY KEY,
    DepartmentName NVARCHAR(80) NOT NULL CONSTRAINT UQ_Departments_DepartmentName UNIQUE,
    Description NVARCHAR(200) NULL
);
GO

CREATE TABLE dbo.Patients
(
    PatientID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Patients PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    DateOfBirth DATE NOT NULL,
    Gender NVARCHAR(20) NOT NULL,
    PhoneNumber NVARCHAR(30) NULL,
    Address NVARCHAR(150) NULL,
    BloodType NVARCHAR(10) NULL,
    EmergencyContact NVARCHAR(100) NULL,
    MedicalHistory NVARCHAR(MAX) NULL,
    Allergies NVARCHAR(300) NULL,
    RegistrationDate DATETIME NOT NULL CONSTRAINT DF_Patients_RegistrationDate DEFAULT (GETDATE())
);
GO

CREATE TABLE dbo.Staff
(
    StaffID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Staff PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    PhoneNumber NVARCHAR(30) NULL,
    Email NVARCHAR(100) NULL,
    Role NVARCHAR(30) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Staff_Status DEFAULT (N'Active'),
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Staff_CreatedAt DEFAULT (GETDATE())
);
GO

CREATE TABLE dbo.Users
(
    UserID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash CHAR(64) NOT NULL,
    Role NVARCHAR(30) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Status DEFAULT (N'Active'),
    StaffID INT NULL,
    DoctorID INT NULL,
    NurseID INT NULL,
    LastLoginAt DATETIME NULL
);
GO

CREATE TABLE dbo.Doctors
(
    DoctorID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Doctors PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Specialization NVARCHAR(80) NOT NULL,
    PhoneNumber NVARCHAR(30) NULL,
    Email NVARCHAR(100) NULL,
    DepartmentID INT NOT NULL,
    WorkingSchedule NVARCHAR(100) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Doctors_Status DEFAULT (N'Active'),
    StaffID INT NULL,
    CONSTRAINT FK_Doctors_Departments FOREIGN KEY (DepartmentID) REFERENCES dbo.Departments(DepartmentID),
    CONSTRAINT FK_Doctors_Staff FOREIGN KEY (StaffID) REFERENCES dbo.Staff(StaffID)
);
GO

CREATE TABLE dbo.Nurses
(
    NurseID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Nurses PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    PhoneNumber NVARCHAR(30) NULL,
    DepartmentID INT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Nurses_Status DEFAULT (N'Active'),
    StaffID INT NULL,
    CONSTRAINT FK_Nurses_Departments FOREIGN KEY (DepartmentID) REFERENCES dbo.Departments(DepartmentID),
    CONSTRAINT FK_Nurses_Staff FOREIGN KEY (StaffID) REFERENCES dbo.Staff(StaffID)
);
GO

ALTER TABLE dbo.Users ADD CONSTRAINT FK_Users_Staff FOREIGN KEY (StaffID) REFERENCES dbo.Staff(StaffID);
ALTER TABLE dbo.Users ADD CONSTRAINT FK_Users_Doctors FOREIGN KEY (DoctorID) REFERENCES dbo.Doctors(DoctorID);
ALTER TABLE dbo.Users ADD CONSTRAINT FK_Users_Nurses FOREIGN KEY (NurseID) REFERENCES dbo.Nurses(NurseID);
GO

CREATE TABLE dbo.Appointments
(
    AppointmentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointments PRIMARY KEY,
    PatientID INT NOT NULL,
    DoctorID INT NOT NULL,
    AppointmentDate DATE NOT NULL,
    AppointmentTime TIME(0) NOT NULL,
    Reason NVARCHAR(200) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT (N'Pending'),
    CheckInTime DATETIME NULL,
    Diagnosis NVARCHAR(MAX) NULL,
    Therapy NVARCHAR(MAX) NULL,
    Recommendation NVARCHAR(MAX) NULL,
    Prescription NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientID) REFERENCES dbo.Patients(PatientID),
    CONSTRAINT FK_Appointments_Doctors FOREIGN KEY (DoctorID) REFERENCES dbo.Doctors(DoctorID),
    CONSTRAINT UQ_Appointments_DoctorSlot UNIQUE (DoctorID, AppointmentDate, AppointmentTime)
);
GO

CREATE TABLE dbo.MedicalRecords
(
    MedicalRecordID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalRecords PRIMARY KEY,
    PatientID INT NOT NULL,
    DoctorID INT NOT NULL,
    AppointmentID INT NULL,
    Diagnosis NVARCHAR(MAX) NULL,
    Therapy NVARCHAR(MAX) NULL,
    Recommendation NVARCHAR(MAX) NULL,
    RecordDate DATETIME NOT NULL CONSTRAINT DF_MedicalRecords_RecordDate DEFAULT (GETDATE()),
    CONSTRAINT FK_MedicalRecords_Patients FOREIGN KEY (PatientID) REFERENCES dbo.Patients(PatientID),
    CONSTRAINT FK_MedicalRecords_Doctors FOREIGN KEY (DoctorID) REFERENCES dbo.Doctors(DoctorID),
    CONSTRAINT FK_MedicalRecords_Appointments FOREIGN KEY (AppointmentID) REFERENCES dbo.Appointments(AppointmentID)
);
GO

CREATE TABLE dbo.Prescriptions
(
    PrescriptionID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Prescriptions PRIMARY KEY,
    PatientID INT NOT NULL,
    DoctorID INT NOT NULL,
    AppointmentID INT NULL,
    PrescriptionText NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Prescriptions_CreatedAt DEFAULT (GETDATE()),
    CONSTRAINT FK_Prescriptions_Patients FOREIGN KEY (PatientID) REFERENCES dbo.Patients(PatientID),
    CONSTRAINT FK_Prescriptions_Doctors FOREIGN KEY (DoctorID) REFERENCES dbo.Doctors(DoctorID),
    CONSTRAINT FK_Prescriptions_Appointments FOREIGN KEY (AppointmentID) REFERENCES dbo.Appointments(AppointmentID)
);
GO

CREATE TABLE dbo.Rooms
(
    RoomID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Rooms PRIMARY KEY,
    RoomNumber NVARCHAR(20) NOT NULL CONSTRAINT UQ_Rooms_RoomNumber UNIQUE,
    RoomType NVARCHAR(40) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Rooms_Status DEFAULT (N'Available'),
    PatientID INT NULL,
    NurseNotes NVARCHAR(300) NULL,
    CONSTRAINT FK_Rooms_Patients FOREIGN KEY (PatientID) REFERENCES dbo.Patients(PatientID)
);
GO

CREATE TABLE dbo.Invoices
(
    InvoiceID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
    PatientID INT NOT NULL,
    AppointmentID INT NULL,
    ServiceName NVARCHAR(100) NOT NULL,
    Amount DECIMAL(10,2) NOT NULL,
    PaidAmount DECIMAL(10,2) NOT NULL CONSTRAINT DF_Invoices_PaidAmount DEFAULT (0),
    ChangeAmount DECIMAL(10,2) NOT NULL CONSTRAINT DF_Invoices_ChangeAmount DEFAULT (0),
    PaymentStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_Invoices_PaymentStatus DEFAULT (N'Unpaid'),
    InvoiceDate DATETIME NOT NULL CONSTRAINT DF_Invoices_InvoiceDate DEFAULT (GETDATE()),
    CONSTRAINT FK_Invoices_Patients FOREIGN KEY (PatientID) REFERENCES dbo.Patients(PatientID),
    CONSTRAINT FK_Invoices_Appointments FOREIGN KEY (AppointmentID) REFERENCES dbo.Appointments(AppointmentID)
);
GO

CREATE TABLE dbo.Payments
(
    PaymentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    InvoiceID INT NOT NULL,
    PaymentDate DATETIME NOT NULL CONSTRAINT DF_Payments_PaymentDate DEFAULT (GETDATE()),
    Amount DECIMAL(10,2) NOT NULL,
    PaymentMethod NVARCHAR(30) NOT NULL CONSTRAINT DF_Payments_PaymentMethod DEFAULT (N'Cash'),
    CONSTRAINT FK_Payments_Invoices FOREIGN KEY (InvoiceID) REFERENCES dbo.Invoices(InvoiceID)
);
GO

INSERT INTO dbo.Departments (DepartmentName, Description)
VALUES
    (N'Emergency', N'Emergency care'),
    (N'Cardiology', N'Heart and vascular treatments'),
    (N'Pediatrics', N'Children care'),
    (N'Surgery', N'Operations and theatre'),
    (N'Dermatology', N'Skin treatments'),
    (N'Neurology', N'Brain and nerve care');

INSERT INTO dbo.Staff (FullName, PhoneNumber, Email, Role)
VALUES
    (N'System Administrator', N'000000006', N'demo10@example.invalid', N'Admin'),
    (N'Dr. Arben Krasniqi', N'000000007', N'demo11@example.invalid', N'Doctor'),
    (N'Elira Hoxha', N'000000008', N'demo12@example.invalid', N'Receptionist'),
    (N'Nurse Hana Berisha', N'000000009', N'demo13@example.invalid', N'Nurse');

INSERT INTO dbo.Doctors (FirstName, LastName, Specialization, PhoneNumber, Email, DepartmentID, WorkingSchedule, StaffID)
VALUES
    (N'Arben', N'Krasniqi', N'Cardiologist', N'000000007', N'demo11@example.invalid', 2, N'Mon-Fri 08:00-16:00', 2);

INSERT INTO dbo.Nurses (FirstName, LastName, PhoneNumber, DepartmentID, StaffID)
VALUES
    (N'Hana', N'Berisha', N'000000009', 2, 4);

INSERT INTO dbo.Users (Username, PasswordHash, Role, FullName, StaffID)
VALUES
    (N'admin', N'052257aa07565e7d8a9d8163874e89097cedd3d74e1417b4446db8690b4a83fa', N'Admin', N'System Administrator', 1),
    (N'doctor', N'5051270a1adf52416468babf8a49cc36df55630691eac45b2d03f67fa3e01949', N'Doctor', N'Dr. Arben Krasniqi', 2),
    (N'reception', N'9585b255168b2e880533dfee968b06a8c829b086fb1848e9e08da18f020c9ceb', N'Receptionist', N'Elira Hoxha', 3),
    (N'nurse', N'ed548a740fe4182e15453de1f2c3d2eb78e3c7e7f10cd5e0a4a5411add257d5a', N'Nurse', N'Nurse Hana Berisha', 4);

UPDATE dbo.Users SET DoctorID = 1 WHERE Username = N'doctor';
UPDATE dbo.Users SET NurseID = 1 WHERE Username = N'nurse';

INSERT INTO dbo.Patients
    (FirstName, LastName, DateOfBirth, Gender, PhoneNumber, Address, BloodType, EmergencyContact, MedicalHistory, Allergies)
VALUES
    (N'Blerim', N'Rama', '1990-04-12', N'Male', N'000000010', N'Prishtine', N'A+', N'Vjollca Rama 000000011', N'Hypertension', N'Penicillin'),
    (N'Sara', N'Gashi', '2012-09-01', N'Female', N'000000012', N'Ferizaj', N'O+', N'Arian Gashi 000000013', N'Asthma', N'None');

INSERT INTO dbo.Appointments (PatientID, DoctorID, AppointmentDate, AppointmentTime, Reason, Status)
VALUES
    (1, 1, CONVERT(date, GETDATE()), '09:00', N'Chest pain checkup', N'Pending'),
    (2, 1, CONVERT(date, GETDATE()), '10:00', N'Routine control', N'Pending');

INSERT INTO dbo.Rooms (RoomNumber, RoomType, Status, PatientID, NurseNotes)
VALUES
    (N'101', N'Standard', N'Available', NULL, NULL),
    (N'102', N'ICU', N'Occupied', 1, N'Blood pressure monitored'),
    (N'103', N'Standard', N'Cleaning', NULL, NULL);

INSERT INTO dbo.Invoices (PatientID, AppointmentID, ServiceName, Amount, PaidAmount, ChangeAmount, PaymentStatus)
VALUES
    (1, 1, N'Cardiology Consultation', 25.00, 30.00, 5.00, N'Paid'),
    (2, 2, N'Routine Pediatric Visit', 20.00, 0.00, 0.00, N'Unpaid');

INSERT INTO dbo.Payments (InvoiceID, Amount)
VALUES
    (1, 30.00);
GO
