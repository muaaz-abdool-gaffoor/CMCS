-- CMCS Database Creation Script
-- SQL Server LocalDB

USE master;
GO

-- Dropping databse because issue from prev testing
IF EXISTS (SELECT name FROM sys.databases WHERE name = 'CMCSDatabase')
BEGIN
    ALTER DATABASE CMCSDatabase SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CMCSDatabase;
END
GO

-- Create database
CREATE DATABASE CMCSDatabase;
GO

USE CMCSDatabase;
GO

-- Create Users table
CREATE TABLE Users (
    UserId INT PRIMARY KEY IDENTITY(1,1),
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(50) NOT NULL,
    HourlyRate DECIMAL(18,2) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedDate DATETIME2 NOT NULL DEFAULT GETDATE(),
    LastLoginDate DATETIME2 NULL
);
GO

-- Create Claims table
CREATE TABLE Claims (
    ClaimId INT PRIMARY KEY IDENTITY(1,1),
    LecturerId INT NOT NULL,
    PeriodStart DATETIME2 NOT NULL,
    PeriodEnd DATETIME2 NOT NULL,
    HoursWorked DECIMAL(18,2) NOT NULL,
    HourlyRate DECIMAL(18,2) NOT NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    AdditionalNotes NVARCHAR(1000) NULL,
    SupportingDocumentPath NVARCHAR(500) NULL,
    SupportingDocumentName NVARCHAR(255) NULL,
    Status INT NOT NULL DEFAULT 0,
    SubmittedDate DATETIME2 NOT NULL DEFAULT GETDATE(),
    VerifiedByUserId INT NULL,
    VerifiedDate DATETIME2 NULL,
    ApprovedByUserId INT NULL,
    ApprovedDate DATETIME2 NULL,
    CoordinatorComments NVARCHAR(500) NULL,
    ManagerComments NVARCHAR(500) NULL,
    CONSTRAINT FK_Claims_Lecturer FOREIGN KEY (LecturerId) REFERENCES Users(UserId),
    CONSTRAINT FK_Claims_VerifiedBy FOREIGN KEY (VerifiedByUserId) REFERENCES Users(UserId),
    CONSTRAINT FK_Claims_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES Users(UserId)
);
GO

-- Insert default HR user
-- Password: HR@2024 (hashed with SHA256)
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, IsActive, CreatedDate)
VALUES ('System', 'Administrator', 'hr@cmcs.com', 
        CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'HR@2024'), 2),
        'HR', 1, GETDATE());
GO

-- Insert sample Coordinator
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, IsActive, CreatedDate)
VALUES ('Sarah', 'Smith', 'coordinator@cmcs.com', 
        CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'Coord@2024'), 2),
        'Coordinator', 1, GETDATE());
GO

-- Insert sample Manager
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, IsActive, CreatedDate)
VALUES ('John', 'Johnson', 'manager@cmcs.com', 
        CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'Manager@2024'), 2),
        'Manager', 1, GETDATE());
GO

-- Insert sample Lecturers
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, HourlyRate, IsActive, CreatedDate)
VALUES 
    ('David', 'Brown', 'david.brown@cmcs.com', 
     CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'Lecturer@2024'), 2),
     'Lecturer', 250.00, 1, GETDATE()),
    ('Emily', 'Wilson', 'emily.wilson@cmcs.com', 
     CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'Lecturer@2024'), 2),
     'Lecturer', 300.00, 1, GETDATE());
GO

PRINT 'Database created successfully!';
PRINT 'Default Users:';
PRINT '  HR: hr@cmcs.com / HR@2024';
PRINT '  Coordinator: coordinator@cmcs.com / Coord@2024';
PRINT '  Manager: manager@cmcs.com / Manager@2024';
PRINT '  Lecturers: david.brown@cmcs.com / Lecturer@2024';
PRINT '            emily.wilson@cmcs.com / Lecturer@2024';
GO