CREATE DATABASE TaskManagerDB;
GO

USE TaskManagerDB;
select * from sys.tables;
GO

CREATE TABLE Users(
	Id INT IDENTITY(1,1) PRIMARY KEY,
	FullName NVARCHAR(200) NOT NULL,
	Email NVARCHAR(260) NOT NULL,
	PasswordHash NVARCHAR(500) NOT NULL,
	Role NVARCHAR(50) NOT NULL,
	IsActive BIT NOT NULL DEFAULT 1,
	FirstTimeLogin BIT NOT NULL DEFAULT 1,
	CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

SELECT * FROM Users;

CREATE UNIQUE INDEX IX_Users_Email ON Users(Email);
GO

CREATE TABLE Tasks (
    Id INT IDENTITY(1,1) PRIMARY KEY,

    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,

    CategoryTag NVARCHAR(100) NULL,

    Priority NVARCHAR(20) NOT NULL,
    Status NVARCHAR(20) NOT NULL,

    Deadline DATETIME2 NOT NULL,

    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,

    CreatorId INT NOT NULL,
    AssigneeId INT NOT NULL,

    IsDeleted BIT NOT NULL DEFAULT 0,
    DeletedAt DATETIME2 NULL,
    DeletedByUserId INT NULL
);

ALTER TABLE Tasks
ADD CONSTRAINT FK_Tasks_Creator
FOREIGN KEY (CreatorId) REFERENCES Users(Id)
ON DELETE NO ACTION;

ALTER TABLE Tasks
ADD CONSTRAINT FK_Tasks_Assignee
FOREIGN KEY (AssigneeId) REFERENCES Users(Id)
ON DELETE NO ACTION;

ALTER TABLE Tasks
ADD CONSTRAINT FK_Tasks_DeletedByUser
FOREIGN KEY (DeletedByUserId) REFERENCES Users(Id)
ON DELETE NO ACTION;

CREATE INDEX IX_Tasks_Status ON Tasks(Status);
CREATE INDEX IX_Tasks_AssigneeId ON Tasks(AssigneeId);

SELECT * FROM Tasks;
GO


CREATE TABLE Logs (
    Id INT IDENTITY(1,1) PRIMARY KEY,

    TaskItemId INT NOT NULL,

    ActionType NVARCHAR(50) NOT NULL,

    PreviousStatus NVARCHAR(20) NULL,
    CurrentStatus NVARCHAR(20) NULL,

    Comment NVARCHAR(MAX) NULL,

    UpdatedByUserId INT NOT NULL,

    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    TimeTakenHours INT NULL
);

ALTER TABLE Logs
ADD CONSTRAINT FK_Logs_Task
FOREIGN KEY (TaskItemId) REFERENCES Tasks(Id)
ON DELETE NO ACTION;

ALTER TABLE Logs
ADD CONSTRAINT FK_Logs_User
FOREIGN KEY (UpdatedByUserId) REFERENCES Users(Id)
ON DELETE NO ACTION;

CREATE INDEX IX_Logs_Task_Status 
ON Logs(TaskItemId, CurrentStatus);

SELECT * FROM Logs;
GO

CREATE TABLE Reports (
    Id INT IDENTITY(1,1) PRIMARY KEY,

    Type NVARCHAR(50) NOT NULL,
    ReferenceId INT NOT NULL,

    FilePath NVARCHAR(500) NOT NULL,

    GeneratedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    GeneratedByUserId INT NOT NULL
);

ALTER TABLE Reports
ADD CONSTRAINT FK_Reports_User
FOREIGN KEY (GeneratedByUserId) REFERENCES Users(Id)
ON DELETE NO ACTION;

SELECT * FROM Reports;
GO

CREATE TABLE Notifications (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    Message NVARCHAR(500) NOT NULL,
    Type NVARCHAR(50) NOT NULL,
    ReferenceId INT NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);


DECLARE @sql NVARCHAR(MAX) = '';

SELECT @sql = @sql + 
    'ALTER TABLE ' + QUOTENAME(t.name) + ' DROP CONSTRAINT ' + QUOTENAME(dc.name) + ';' + CHAR(13) +
    'ALTER TABLE ' + QUOTENAME(t.name) + ' ADD CONSTRAINT ' + QUOTENAME('DF_' + t.name + '_' + c.name) + 
    ' DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR ' + QUOTENAME(c.name) + ';' + CHAR(13)
FROM sys.default_constraints dc
JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
JOIN sys.tables t ON dc.parent_object_id = t.object_id
WHERE dc.definition LIKE '%GETUTCDATE%'
  AND dc.definition NOT LIKE '%DATEADD%';

PRINT @sql;
EXEC sp_executesql @sql;

ALTER TABLE Notifications
ADD CONSTRAINT FK_Notifications_User
FOREIGN KEY (UserId) REFERENCES Users(Id)
ON DELETE NO ACTION;

CREATE INDEX IX_Notifications_UserId ON Notifications(UserId, IsRead);

ALTER TABLE Tasks
ADD IsFrozen BIT NOT NULL DEFAULT 0;
GO

CREATE TABLE TaskAssignees (
    TaskId INT NOT NULL,
    UserId INT NOT NULL,
    CONSTRAINT PK_TaskAssignees PRIMARY KEY (TaskId, UserId)
);

ALTER TABLE TaskAssignees
ADD CONSTRAINT FK_TaskAssignees_Task
FOREIGN KEY (TaskId) REFERENCES Tasks(Id)
ON DELETE NO ACTION;

ALTER TABLE TaskAssignees
ADD CONSTRAINT FK_TaskAssignees_User
FOREIGN KEY (UserId) REFERENCES Users(Id)
ON DELETE NO ACTION;

CREATE INDEX IX_TaskAssignees_UserId ON TaskAssignees(UserId);
GO

INSERT INTO TaskAssignees (TaskId, UserId)
SELECT Id, AssigneeId FROM Tasks WHERE IsDeleted = 0;
GO

ALTER TABLE Users DROP CONSTRAINT DF_Users_CreatedAt;
ALTER TABLE Users ADD CONSTRAINT DF_Users_CreatedAt DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR CreatedAt;

ALTER TABLE Tasks DROP CONSTRAINT DF_Tasks_CreatedAt;
ALTER TABLE Tasks ADD CONSTRAINT DF_Tasks_CreatedAt DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR CreatedAt;

ALTER TABLE Logs DROP CONSTRAINT DF_Logs_UpdatedAt;
ALTER TABLE Logs ADD CONSTRAINT DF_Logs_UpdatedAt DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR UpdatedAt;

ALTER TABLE Reports DROP CONSTRAINT DF_Reports_GeneratedAt;
ALTER TABLE Reports ADD CONSTRAINT DF_Reports_GeneratedAt DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR GeneratedAt;

ALTER TABLE Notifications DROP CONSTRAINT DF_Notifications_CreatedAt;
ALTER TABLE Notifications ADD CONSTRAINT DF_Notifications_CreatedAt DEFAULT DATEADD(MINUTE, 330, GETUTCDATE()) FOR CreatedAt;

exec sp_help Tasks;



SELECT * FROM Logs;
select * from Users;
Select * from Tasks;
select * from Reports;
select * from Notifications;
SELECT * FROM TaskAssignees;
SELECT * FROM Tasks;


