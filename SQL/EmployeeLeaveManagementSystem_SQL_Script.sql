/*
==============================================================================
Employee Leave Management System
Database Setup, Demo Data and Verification Script
==============================================================================

Important:
- Database schema is managed by Entity Framework Core Code First Migrations.
- Run EF migrations first before executing this script:

    Update-Database

- API versioning, standardized API responses, response caching, in-memory
  caching, rate limiting, correlation IDs, request logging and health
  monitoring are application-level features and do not require additional
  database tables.

- This script verifies and seeds the Leave Management, Approval Workflow,
  Reporting, Document Management, Employee Self-Service, and System
  Configuration modules.

The latest migrations should create these tables:

- Departments
- LeavePolicyConfigurations
- LeavePolicyRules
- HolidayCalendars
- CarryForwardHistories
- WorkflowConfigurations
- WorkflowSteps
- LeaveApprovalSteps
- ApprovalDelegations
- DelegationHistories
- AuditLogs
- GeneratedReports
- ReportSchedules
- ReportGenerationHistories
- LeaveAttachments
- EmployeeProfiles
- EmployeeProfileSettings
- LoginHistories
- SystemConfigurations
- FeatureToggles
- ConfigurationHistories

==============================================================================
*/

------------------------------------------------------------
-- Create Database If Missing
------------------------------------------------------------
IF DB_ID('EmployeeLeaveManagementDB') IS NULL
BEGIN
    CREATE DATABASE EmployeeLeaveManagementDB;
END
GO

USE EmployeeLeaveManagementDB;
GO

------------------------------------------------------------
-- Verify Required Leave Policy Engine Tables Exist
------------------------------------------------------------
IF OBJECT_ID('dbo.Departments', 'U') IS NULL
BEGIN
    RAISERROR('Table dbo.Departments is missing. Run Update-Database first.', 16, 1);
    RETURN;
END

IF OBJECT_ID('dbo.LeavePolicyConfigurations', 'U') IS NULL
BEGIN
    RAISERROR('Table dbo.LeavePolicyConfigurations is missing. Run Update-Database first.', 16, 1);
    RETURN;
END

IF OBJECT_ID('dbo.LeavePolicyRules', 'U') IS NULL
BEGIN
    RAISERROR('Table dbo.LeavePolicyRules is missing. Run Update-Database first.', 16, 1);
    RETURN;
END

IF OBJECT_ID('dbo.HolidayCalendars', 'U') IS NULL
BEGIN
    RAISERROR('Table dbo.HolidayCalendars is missing. Run Update-Database first.', 16, 1);
    RETURN;
END

IF OBJECT_ID('dbo.CarryForwardHistories', 'U') IS NULL
BEGIN
    RAISERROR('Table dbo.CarryForwardHistories is missing. Run Update-Database first.', 16, 1);
    RETURN;
END
GO

------------------------------------------------------------
-- Demo Users
------------------------------------------------------------
/*
Demo Credentials:

Admin:
Email    : admin@company.com
Password : Admin@123

Manager:
Email    : manager@company.com
Password : Manager@123

Employee:
Email    : employee@company.com
Password : Employee@123

Note:
PasswordHash values are BCrypt hashes and should match the password values above.
If login fails, create users from API or update hashes from application-generated values.
*/

DECLARE @ManagerId INT;
DECLARE @EmployeeId INT;
DECLARE @AdminId INT;

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'admin@company.com')
BEGIN
    INSERT INTO dbo.Users
    (
        FullName,
        Email,
        PasswordHash,
        Role,
        IsActive,
        ManagerId,
        CreatedDate
    )
    VALUES
    (
        'Admin User',
        'admin@company.com',
        '$2a$05$JfyHjyDw5vuNfL7JdTeM3.lwYRyLsjLtyYyYsiRREE7YO5T.MwrqC',
        'Admin',
        1,
        NULL,
        SYSUTCDATETIME()
    );
END

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'manager@company.com')
BEGIN
    INSERT INTO dbo.Users
    (
        FullName,
        Email,
        PasswordHash,
        Role,
        IsActive,
        ManagerId,
        CreatedDate
    )
    VALUES
    (
        'Manager User',
        'manager@company.com',
        '$2a$05$M6iv6FdJXlnKWHfNMVgYSu8dff6OVQCY0/I3vyaZ47SX1aCfdoPe.',
        'Manager',
        1,
        NULL,
        SYSUTCDATETIME()
    );
END

SELECT @ManagerId = UserId FROM dbo.Users WHERE Email = 'manager@company.com';

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'employee@company.com')
BEGIN
    INSERT INTO dbo.Users
    (
        FullName,
        Email,
        PasswordHash,
        Role,
        IsActive,
        ManagerId,
        CreatedDate
    )
    VALUES
    (
        'Employee User',
        'employee@company.com',
        '$2a$05$xLln1cz6MZUX85zUgRMJp./hhP8zjklyQH1ZH.qQ4AGOot8n1Fj5S',
        'Employee',
        1,
        @ManagerId,
        SYSUTCDATETIME()
    );
END
ELSE
BEGIN
    UPDATE dbo.Users
    SET ManagerId = @ManagerId,
        IsActive = 1,
        UpdatedDate = SYSUTCDATETIME()
    WHERE Email = 'employee@company.com'
      AND Role = 'Employee';
END
GO

------------------------------------------------------------
-- Department Master Data
------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE DepartmentName = 'IT')
BEGIN
    INSERT INTO dbo.Departments
    (
        DepartmentName,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'IT',
        1,
        SYSUTCDATETIME()
    );
END

IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE DepartmentName = 'HR')
BEGIN
    INSERT INTO dbo.Departments
    (
        DepartmentName,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'HR',
        1,
        SYSUTCDATETIME()
    );
END
GO

------------------------------------------------------------
-- Assign Employee To IT Department
------------------------------------------------------------
DECLARE @ITDepartmentId INT;
DECLARE @ManagerId2 INT;

SELECT @ITDepartmentId = DepartmentId FROM dbo.Departments WHERE DepartmentName = 'IT';
SELECT @ManagerId2 = UserId FROM dbo.Users WHERE Email = 'manager@company.com';

UPDATE dbo.Users
SET DepartmentId = @ITDepartmentId,
    ManagerId = @ManagerId2,
    IsActive = 1,
    UpdatedDate = SYSUTCDATETIME()
WHERE Email = 'employee@company.com';
GO

------------------------------------------------------------
-- Legacy LeavePolicies Seed Data
-- Kept for backward compatibility with older modules
------------------------------------------------------------
MERGE dbo.LeavePolicies AS target
USING
(
    SELECT 'CL' AS LeaveType, 'Casual Leave' AS LeaveTypeName, CAST(12.00 AS DECIMAL(6,2)) AS InitialBalance, CAST(1.00 AS DECIMAL(6,2)) AS MonthlyAccrual, 1 AS MinimumNoticeDays, 1 AS IsActive
    UNION ALL
    SELECT 'SL', 'Sick Leave', CAST(8.00 AS DECIMAL(6,2)), CAST(0.50 AS DECIMAL(6,2)), 0, 1
    UNION ALL
    SELECT 'EL', 'Earned Leave', CAST(15.00 AS DECIMAL(6,2)), CAST(1.25 AS DECIMAL(6,2)), 7, 1
) AS source
ON target.LeaveType = source.LeaveType
WHEN MATCHED THEN
    UPDATE SET
        target.LeaveTypeName = source.LeaveTypeName,
        target.InitialBalance = source.InitialBalance,
        target.MonthlyAccrual = source.MonthlyAccrual,
        target.MinimumNoticeDays = source.MinimumNoticeDays,
        target.IsActive = source.IsActive
WHEN NOT MATCHED THEN
    INSERT
    (
        LeaveType,
        LeaveTypeName,
        InitialBalance,
        MonthlyAccrual,
        MinimumNoticeDays,
        IsActive
    )
    VALUES
    (
        source.LeaveType,
        source.LeaveTypeName,
        source.InitialBalance,
        source.MonthlyAccrual,
        source.MinimumNoticeDays,
        source.IsActive
    );
GO

------------------------------------------------------------
-- Organization-Level Leave Policy Configuration
------------------------------------------------------------
DECLARE @OrgPolicyId INT;

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.LeavePolicyConfigurations
    WHERE PolicyName = 'Default Organization Leave Policy'
      AND ScopeType = 'Organization'
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyConfigurations
    (
        PolicyName,
        ScopeType,
        DepartmentId,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'Default Organization Leave Policy',
        'Organization',
        NULL,
        1,
        SYSUTCDATETIME()
    );
END

SELECT TOP 1 @OrgPolicyId = LeavePolicyConfigurationId
FROM dbo.LeavePolicyConfigurations
WHERE PolicyName = 'Default Organization Leave Policy'
  AND ScopeType = 'Organization'
  AND IsActive = 1
ORDER BY LeavePolicyConfigurationId;

-- CL Rule
IF NOT EXISTS
(
    SELECT 1 FROM dbo.LeavePolicyRules
    WHERE LeavePolicyConfigurationId = @OrgPolicyId
      AND LeaveType = 'CL'
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyRules
    (
        LeavePolicyConfigurationId,
        LeaveType,
        LeaveTypeName,
        MaxLeaveDaysPerYear,
        MaxConsecutiveDaysPerRequest,
        MinimumNoticeDays,
        CarryForwardAllowed,
        CarryForwardCapDays,
        IsActive
    )
    VALUES
    (
        @OrgPolicyId,
        'CL',
        'Casual Leave',
        12,
        5,
        1,
        0,
        0,
        1
    );
END

-- SL Rule
IF NOT EXISTS
(
    SELECT 1 FROM dbo.LeavePolicyRules
    WHERE LeavePolicyConfigurationId = @OrgPolicyId
      AND LeaveType = 'SL'
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyRules
    (
        LeavePolicyConfigurationId,
        LeaveType,
        LeaveTypeName,
        MaxLeaveDaysPerYear,
        MaxConsecutiveDaysPerRequest,
        MinimumNoticeDays,
        CarryForwardAllowed,
        CarryForwardCapDays,
        IsActive
    )
    VALUES
    (
        @OrgPolicyId,
        'SL',
        'Sick Leave',
        8,
        3,
        0,
        0,
        0,
        1
    );
END

-- EL Rule
IF NOT EXISTS
(
    SELECT 1 FROM dbo.LeavePolicyRules
    WHERE LeavePolicyConfigurationId = @OrgPolicyId
      AND LeaveType = 'EL'
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyRules
    (
        LeavePolicyConfigurationId,
        LeaveType,
        LeaveTypeName,
        MaxLeaveDaysPerYear,
        MaxConsecutiveDaysPerRequest,
        MinimumNoticeDays,
        CarryForwardAllowed,
        CarryForwardCapDays,
        IsActive
    )
    VALUES
    (
        @OrgPolicyId,
        'EL',
        'Earned Leave',
        15,
        10,
        7,
        1,
        10,
        1
    );
END
GO

------------------------------------------------------------
-- Department-Level Override Policy
-- Demonstrates fallback pattern:
-- Department overrides only CL MaxConsecutiveDaysPerRequest = 3
-- Other CL values fallback from organization policy
------------------------------------------------------------
DECLARE @ITDepartmentId2 INT;
DECLARE @DeptPolicyId INT;

SELECT @ITDepartmentId2 = DepartmentId FROM dbo.Departments WHERE DepartmentName = 'IT';

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.LeavePolicyConfigurations
    WHERE PolicyName = 'IT Department Leave Policy'
      AND ScopeType = 'Department'
      AND DepartmentId = @ITDepartmentId2
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyConfigurations
    (
        PolicyName,
        ScopeType,
        DepartmentId,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'IT Department Leave Policy',
        'Department',
        @ITDepartmentId2,
        1,
        SYSUTCDATETIME()
    );
END

SELECT TOP 1 @DeptPolicyId = LeavePolicyConfigurationId
FROM dbo.LeavePolicyConfigurations
WHERE PolicyName = 'IT Department Leave Policy'
  AND ScopeType = 'Department'
  AND DepartmentId = @ITDepartmentId2
  AND IsActive = 1
ORDER BY LeavePolicyConfigurationId;

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.LeavePolicyRules
    WHERE LeavePolicyConfigurationId = @DeptPolicyId
      AND LeaveType = 'CL'
      AND IsActive = 1
)
BEGIN
    INSERT INTO dbo.LeavePolicyRules
    (
        LeavePolicyConfigurationId,
        LeaveType,
        LeaveTypeName,
        MaxLeaveDaysPerYear,
        MaxConsecutiveDaysPerRequest,
        MinimumNoticeDays,
        CarryForwardAllowed,
        CarryForwardCapDays,
        IsActive
    )
    VALUES
    (
        @DeptPolicyId,
        'CL',
        'Casual Leave',
        NULL,
        3,
        NULL,
        NULL,
        NULL,
        1
    );
END
ELSE
BEGIN
    UPDATE dbo.LeavePolicyRules
    SET MaxLeaveDaysPerYear = NULL,
        MaxConsecutiveDaysPerRequest = 3,
        MinimumNoticeDays = NULL,
        CarryForwardAllowed = NULL,
        CarryForwardCapDays = NULL,
        IsActive = 1
    WHERE LeavePolicyConfigurationId = @DeptPolicyId
      AND LeaveType = 'CL';
END
GO

------------------------------------------------------------
-- Holiday Calendar Demo Data
------------------------------------------------------------
DECLARE @ITDepartmentId3 INT;
SELECT @ITDepartmentId3 = DepartmentId FROM dbo.Departments WHERE DepartmentName = 'IT';

IF NOT EXISTS
(
    SELECT 1 FROM dbo.HolidayCalendars
    WHERE HolidayName = 'Independence Day'
      AND HolidayDate = '2026-08-15'
)
BEGIN
    INSERT INTO dbo.HolidayCalendars
    (
        HolidayName,
        HolidayDate,
        ScopeType,
        DepartmentId,
        Region,
        IsOptional,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'Independence Day',
        '2026-08-15',
        'Global',
        NULL,
        NULL,
        0,
        1,
        SYSUTCDATETIME()
    );
END

IF NOT EXISTS
(
    SELECT 1 FROM dbo.HolidayCalendars
    WHERE HolidayName = 'IT Maintenance Holiday'
      AND HolidayDate = '2026-08-20'
)
BEGIN
    INSERT INTO dbo.HolidayCalendars
    (
        HolidayName,
        HolidayDate,
        ScopeType,
        DepartmentId,
        Region,
        IsOptional,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'IT Maintenance Holiday',
        '2026-08-20',
        'Department',
        @ITDepartmentId3,
        NULL,
        0,
        1,
        SYSUTCDATETIME()
    );
END

IF NOT EXISTS
(
    SELECT 1 FROM dbo.HolidayCalendars
    WHERE HolidayName = 'Hyderabad Regional Holiday'
      AND HolidayDate = '2026-09-10'
)
BEGIN
    INSERT INTO dbo.HolidayCalendars
    (
        HolidayName,
        HolidayDate,
        ScopeType,
        DepartmentId,
        Region,
        IsOptional,
        IsActive,
        CreatedDate
    )
    VALUES
    (
        'Hyderabad Regional Holiday',
        '2026-09-10',
        'Region',
        NULL,
        'Hyderabad',
        0,
        1,
        SYSUTCDATETIME()
    );
END
GO

------------------------------------------------------------
-- Ensure Initial Leave Balances For Active Employees
------------------------------------------------------------
INSERT INTO dbo.LeaveBalances
(
    UserId,
    LeaveType,
    TotalCredited,
    Used,
    AvailableBalance,
    CreatedDate
)
SELECT
    U.UserId,
    LP.LeaveType,
    LP.InitialBalance,
    0,
    LP.InitialBalance,
    SYSUTCDATETIME()
FROM dbo.Users U
CROSS JOIN LeavePolicies LP
WHERE U.IsActive = 1
  AND U.Role = 'Employee'
  AND LP.IsActive = 1
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.LeaveBalances LB
      WHERE LB.UserId = U.UserId
        AND LB.LeaveType = LP.LeaveType
  );
GO

------------------------------------------------------------
-- Ensure Notification Preferences For All Users
------------------------------------------------------------
IF OBJECT_ID('dbo.NotificationPreferences', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.NotificationPreferences
    (
        UserId,
        EmailNotificationsEnabled,
        RealTimeNotificationsEnabled,
        CreatedDate
    )
    SELECT
        U.UserId,
        1,
        1,
        SYSUTCDATETIME()
    FROM dbo.Users U
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.NotificationPreferences NP
        WHERE NP.UserId = U.UserId
    );
END
GO

------------------------------------------------------------
-- Useful Verification Queries
------------------------------------------------------------

-- Users with Department and Manager
SELECT
    U.UserId,
    U.FullName,
    U.Email,
    U.Role,
    U.IsActive,
    U.DepartmentId,
    D.DepartmentName,
    U.ManagerId
FROM dbo.Users U
LEFT JOIN Departments D
    ON U.DepartmentId = D.DepartmentId
ORDER BY U.UserId;

-- Departments
SELECT
    DepartmentId,
    DepartmentName,
    IsActive,
    CreatedDate
FROM dbo.Departments
ORDER BY DepartmentId;

-- Leave Policy Configurations
SELECT
    LeavePolicyConfigurationId,
    PolicyName,
    ScopeType,
    DepartmentId,
    IsActive,
    CreatedDate,
    UpdatedDate
FROM dbo.LeavePolicyConfigurations
ORDER BY LeavePolicyConfigurationId;

-- Leave Policy Rules
SELECT
    LeavePolicyRuleId,
    LeavePolicyConfigurationId,
    LeaveType,
    LeaveTypeName,
    MaxLeaveDaysPerYear,
    MaxConsecutiveDaysPerRequest,
    MinimumNoticeDays,
    CarryForwardAllowed,
    CarryForwardCapDays,
    IsActive
FROM dbo.LeavePolicyRules
ORDER BY LeavePolicyConfigurationId, LeaveType;

-- Holiday Calendar
SELECT
    HolidayCalendarId,
    HolidayName,
    HolidayDate,
    ScopeType,
    DepartmentId,
    Region,
    IsActive,
    CreatedDate
FROM dbo.HolidayCalendars
ORDER BY HolidayDate;

-- Leave Balances
SELECT
    U.FullName,
    LB.LeaveType,
    LB.TotalCredited,
    LB.Used,
    LB.AvailableBalance,
    LB.CreatedDate,
    LB.UpdatedDate
FROM dbo.LeaveBalances LB
INNER JOIN Users U
    ON LB.UserId = U.UserId
ORDER BY U.UserId, LB.LeaveType;

-- Carry Forward History
SELECT
    CarryForwardHistoryId,
    UserId,
    LeaveType,
    FromYear,
    ToYear,
    UnusedDays,
    CarriedForwardDays,
    ProcessedDate
FROM dbo.CarryForwardHistories
ORDER BY CarryForwardHistoryId DESC;

-- Notifications
SELECT TOP 20
    NotificationId,
    UserId,
    Title,
    Message,
    IsRead,
    CreatedDate
FROM dbo.Notifications
ORDER BY NotificationId DESC;
GO

------------------------------------------------------------
-- Scenario Verification Helpers
------------------------------------------------------------

/*
Scenario 4 - Active Policy Fallback Expected Result:

GET /api/v1/leave-policies/active?leaveType=CL&departmentId=<ITDepartmentId>

Expected:
- MaxLeaveDaysPerYear = 12      from organization policy
- MaxConsecutiveDaysPerRequest = 3 from IT department override
- MinimumNoticeDays = 1         from organization policy
*/

DECLARE @ITDepartmentId4 INT;
DECLARE @OrgPolicyId2 INT;
DECLARE @DeptPolicyId2 INT;

SELECT @ITDepartmentId4 = DepartmentId FROM dbo.Departments WHERE DepartmentName = 'IT';

SELECT TOP 1 @OrgPolicyId2 = LeavePolicyConfigurationId
FROM dbo.LeavePolicyConfigurations
WHERE ScopeType = 'Organization'
  AND IsActive = 1
ORDER BY LeavePolicyConfigurationId;

SELECT TOP 1 @DeptPolicyId2 = LeavePolicyConfigurationId
FROM dbo.LeavePolicyConfigurations
WHERE ScopeType = 'Department'
  AND DepartmentId = @ITDepartmentId4
  AND IsActive = 1
ORDER BY LeavePolicyConfigurationId;

SELECT
    'Organization CL Rule' AS RuleSource,
    R.LeaveType,
    R.MaxLeaveDaysPerYear,
    R.MaxConsecutiveDaysPerRequest,
    R.MinimumNoticeDays,
    R.CarryForwardAllowed,
    R.CarryForwardCapDays
FROM dbo.LeavePolicyRules R
WHERE R.LeavePolicyConfigurationId = @OrgPolicyId2
  AND R.LeaveType = 'CL'

UNION ALL

SELECT
    'Department CL Override Rule' AS RuleSource,
    R.LeaveType,
    R.MaxLeaveDaysPerYear,
    R.MaxConsecutiveDaysPerRequest,
    R.MinimumNoticeDays,
    R.CarryForwardAllowed,
    R.CarryForwardCapDays
FROM dbo.LeavePolicyRules R
WHERE R.LeavePolicyConfigurationId = @DeptPolicyId2
  AND R.LeaveType = 'CL';
GO

------------------------------------------------------------
-- EF Migration History Verification
------------------------------------------------------------
IF OBJECT_ID('dbo.__EFMigrationsHistory', 'U') IS NOT NULL
BEGIN
    SELECT *
    FROM dbo.__EFMigrationsHistory
    ORDER BY MigrationId;
END
ELSE
BEGIN
    PRINT 'dbo.__EFMigrationsHistory was not found. Run Update-Database first.';
END
GO

------------------------------------------------------------
-- Development Reset Commands - Use Carefully
------------------------------------------------------------
/*
WARNING:
Use only in development.

DELETE FROM dbo.CarryForwardHistories;
DELETE FROM dbo.HolidayCalendars;
DELETE FROM dbo.LeavePolicyRules;
DELETE FROM dbo.LeavePolicyConfigurations;
DELETE FROM dbo.Departments;

DBCC CHECKIDENT ('CarryForwardHistories', RESEED, 0);
DBCC CHECKIDENT ('HolidayCalendars', RESEED, 0);
DBCC CHECKIDENT ('LeavePolicyRules', RESEED, 0);
DBCC CHECKIDENT ('LeavePolicyConfigurations', RESEED, 0);
DBCC CHECKIDENT ('Departments', RESEED, 0);
*/

------------------------------------------------------------
-- Audit, Workflow Engine & Delegation Verification
------------------------------------------------------------

-- Verify tables
SELECT name FROM sys.tables
WHERE name IN
(
    'WorkflowConfigurations',
    'WorkflowSteps',
    'LeaveApprovalSteps',
    'ApprovalDelegations',
    'DelegationHistories',
    'AuditLogs'
)
ORDER BY name;

-- Workflow configuration sample verification
SELECT * FROM dbo.WorkflowConfigurations ORDER BY WorkflowConfigurationId DESC;
SELECT * FROM dbo.WorkflowSteps ORDER BY WorkflowConfigurationId, LevelNumber;

-- Leave approval progress verification
SELECT * FROM dbo.LeaveApprovalSteps ORDER BY LeaveId, LevelNumber;

-- Delegation verification
SELECT * FROM dbo.ApprovalDelegations ORDER BY ApprovalDelegationId DESC;
SELECT * FROM dbo.DelegationHistories ORDER BY DelegationHistoryId DESC;

-- Audit log verification
SELECT TOP 50 * FROM dbo.AuditLogs ORDER BY AuditLogId DESC;

/*
Sample workflow configuration flow:
1. Create workflow configuration using Admin API.
2. Apply leave as employee.
3. Check LeaveApprovalSteps for generated approval levels.
4. Approve each pending level using assigned manager/admin.
5. Check workflow progress API.
6. Check AuditLogs for leave and workflow events.
*/

-- Reporting Dashboard, Advanced Reporting & Scheduled Report Generation
------------------------------------------------------------
-- This section supports:
-- Role-based dashboard analytics
-- Advanced report generation in CSV/XLSX formats
-- Daily, weekly and monthly scheduling
-- Generated report metadata and history
-- Manual regeneration and download lifecycle
-- Soft-delete retention and cleanup
------------------------------------------------------------

------------------------------------------------------------
-- Reporting Module Verification
------------------------------------------------------------
-- GeneratedReports is managed by Entity Framework Core migrations.
-- The current application model does not define ReportSchedules or
-- ReportGenerationHistories tables. Scheduled report timing is configured
-- through ReportingSettings in appsettings.json.

IF OBJECT_ID('dbo.GeneratedReports', 'U') IS NULL
BEGIN
    RAISERROR(
        'Table dbo.GeneratedReports is missing. Run Update-Database first.',
        16,
        1
    );
END
ELSE
BEGIN
    SELECT TOP 50
        GeneratedReportId,
        ReportName,
        ReportType,
        GeneratedBy,
        GeneratedByName,
        GeneratedAt,
        PeriodFrom,
        PeriodTo,
        FileFormat,
        FilePath,
        Status,
        GenerationMode,
        FilterJson,
        FailureReason,
        FileSizeBytes,
        IsDeleted,
        DeletedBy,
        DeletedAt
    FROM dbo.GeneratedReports
    ORDER BY GeneratedAt DESC;
END
GO

------------------------------------------------------------
-- Dashboard and Reporting Data Verification
------------------------------------------------------------

-- Organization leave summary
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.LeaveRequests', 'U') IS NOT NULL
BEGIN
    SELECT
        COUNT(DISTINCT CASE
            WHEN U.Role = 'Employee' AND U.IsActive = 1
            THEN U.UserId
        END) AS ActiveEmployees,
        COUNT(L.LeaveId) AS TotalLeaveRequests,
        SUM(CASE WHEN L.Status = 'Approved' THEN 1 ELSE 0 END) AS ApprovedRequests,
        SUM(CASE WHEN L.Status LIKE 'Pending%' THEN 1 ELSE 0 END) AS PendingRequests,
        SUM(CASE WHEN L.Status = 'Rejected' THEN 1 ELSE 0 END) AS RejectedRequests
    FROM dbo.Users U
    LEFT JOIN dbo.LeaveRequests L
        ON L.UserId = U.UserId;
END

-- Department-wise leave statistics
IF OBJECT_ID('dbo.Departments', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Users', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.LeaveRequests', 'U') IS NOT NULL
BEGIN
    SELECT
        D.DepartmentId,
        D.DepartmentName,
        COUNT(DISTINCT U.UserId) AS EmployeeCount,
        COUNT(L.LeaveId) AS TotalRequests,
        SUM(CASE WHEN L.Status = 'Approved' THEN 1 ELSE 0 END) AS ApprovedRequests,
        SUM(CASE WHEN L.Status LIKE 'Pending%' THEN 1 ELSE 0 END) AS PendingRequests,
        SUM(CASE WHEN L.Status = 'Rejected' THEN 1 ELSE 0 END) AS RejectedRequests
    FROM dbo.Departments D
    LEFT JOIN dbo.Users U
        ON U.DepartmentId = D.DepartmentId
       AND U.Role = 'Employee'
       AND U.IsActive = 1
    LEFT JOIN dbo.LeaveRequests L
        ON L.UserId = U.UserId
    GROUP BY D.DepartmentId, D.DepartmentName
    ORDER BY D.DepartmentName;
END

-- Pending approval overview
IF OBJECT_ID('dbo.LeaveApprovalSteps', 'U') IS NOT NULL
BEGIN
    SELECT
        COUNT(*) AS TotalPendingApprovals,
        SUM(CASE
            WHEN LevelNumber = 1 AND Status = 'Pending' THEN 1
            ELSE 0
        END) AS PendingLevel1,
        SUM(CASE
            WHEN LevelNumber > 1 AND Status = 'Pending' THEN 1
            ELSE 0
        END) AS PendingHigherLevels
    FROM dbo.LeaveApprovalSteps
    WHERE Status = 'Pending';
END

-- Monthly leave trends
IF OBJECT_ID('dbo.LeaveRequests', 'U') IS NOT NULL
BEGIN
    SELECT
        YEAR(FromDate) AS LeaveYear,
        MONTH(FromDate) AS LeaveMonth,
        COUNT(*) AS TotalRequests,
        SUM(CASE WHEN Status = 'Approved' THEN 1 ELSE 0 END) AS ApprovedRequests,
        SUM(CASE WHEN Status LIKE 'Pending%' THEN 1 ELSE 0 END) AS PendingRequests,
        SUM(CASE WHEN Status = 'Rejected' THEN 1 ELSE 0 END) AS RejectedRequests
    FROM dbo.LeaveRequests
    WHERE YEAR(FromDate) = YEAR(GETDATE())
    GROUP BY YEAR(FromDate), MONTH(FromDate)
    ORDER BY LeaveYear, LeaveMonth;
END
GO

------------------------------------------------------------
-- Report Lifecycle Verification
------------------------------------------------------------
IF OBJECT_ID('dbo.GeneratedReports', 'U') IS NOT NULL
BEGIN
    SELECT TOP 1 *
    FROM dbo.GeneratedReports
    ORDER BY GeneratedAt DESC;

    SELECT TOP 20
        GeneratedReportId,
        ReportName,
        Status,
        IsDeleted,
        DeletedBy,
        DeletedAt
    FROM dbo.GeneratedReports
    WHERE IsDeleted = 1
    ORDER BY DeletedAt DESC;
END
GO

------------------------------------------------------------
-- Reporting Migration Verification
------------------------------------------------------------
IF OBJECT_ID('dbo.__EFMigrationsHistory', 'U') IS NOT NULL
BEGIN
    SELECT *
    FROM dbo.__EFMigrationsHistory
    WHERE MigrationId LIKE '%Report%'
       OR MigrationId LIKE '%Dashboard%'
    ORDER BY MigrationId DESC;
END
GO

------------------------------------------------------------
-- Development Reset Commands - Reporting Only
-- Use carefully and only in development.
------------------------------------------------------------
/*
DELETE FROM dbo.GeneratedReports;
DBCC CHECKIDENT ('dbo.GeneratedReports', RESEED, 0);
*/


------------------------------------------------------------
-- Leave Attachments
------------------------------------------------------------

IF OBJECT_ID('dbo.LeaveAttachments','U') IS NULL
BEGIN
    CREATE TABLE dbo.LeaveAttachments
    (
        LeaveAttachmentId INT IDENTITY(1,1) PRIMARY KEY,
        DocumentGroupId UNIQUEIDENTIFIER NOT NULL,
        LeaveId INT NOT NULL,
        OriginalFileName NVARCHAR(260) NOT NULL,
        StoredFileName NVARCHAR(260) NOT NULL,
        RelativePath NVARCHAR(1000) NOT NULL,
        FileExtension NVARCHAR(20) NOT NULL,
        ContentType NVARCHAR(150) NOT NULL,
        FileSize BIGINT NOT NULL,

        VersionNumber INT NOT NULL DEFAULT(1),
        IsCurrentVersion BIT NOT NULL DEFAULT(1),
        IsDeleted BIT NOT NULL DEFAULT(0),

        UploadedBy INT NOT NULL,
        UploadedDate DATETIME2 NOT NULL DEFAULT(GETUTCDATE()),

        ReplacedAttachmentId INT NULL,
        DeletedBy INT NULL,
        DeletedDate DATETIME2 NULL
    );
END
GO

------------------------------------------------------------
-- Leave Attachments Foreign Keys
------------------------------------------------------------
IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = 'FK_LeaveAttachments_LeaveRequests'
)
BEGIN
    ALTER TABLE dbo.LeaveAttachments
    ADD CONSTRAINT FK_LeaveAttachments_LeaveRequests
        FOREIGN KEY (LeaveId)
        REFERENCES dbo.LeaveRequests(LeaveId);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = 'FK_LeaveAttachments_UploadedBy_Users'
)
BEGIN
    ALTER TABLE dbo.LeaveAttachments
    ADD CONSTRAINT FK_LeaveAttachments_UploadedBy_Users
        FOREIGN KEY (UploadedBy)
        REFERENCES dbo.Users(UserId);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = 'FK_LeaveAttachments_DeletedBy_Users'
)
BEGIN
    ALTER TABLE dbo.LeaveAttachments
    ADD CONSTRAINT FK_LeaveAttachments_DeletedBy_Users
        FOREIGN KEY (DeletedBy)
        REFERENCES dbo.Users(UserId);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = 'FK_LeaveAttachments_ReplacedAttachment'
)
BEGIN
    ALTER TABLE dbo.LeaveAttachments
    ADD CONSTRAINT FK_LeaveAttachments_ReplacedAttachment
        FOREIGN KEY (ReplacedAttachmentId)
        REFERENCES dbo.LeaveAttachments(LeaveAttachmentId);
END
GO

------------------------------------------------------------
-- Leave Attachments Indexes
------------------------------------------------------------
IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_LeaveAttachments_LeaveId'
      AND object_id = OBJECT_ID('dbo.LeaveAttachments')
)
BEGIN
    CREATE INDEX IX_LeaveAttachments_LeaveId
        ON dbo.LeaveAttachments(LeaveId);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_LeaveAttachments_DocumentGroupId'
      AND object_id = OBJECT_ID('dbo.LeaveAttachments')
)
BEGIN
    CREATE INDEX IX_LeaveAttachments_DocumentGroupId
        ON dbo.LeaveAttachments(DocumentGroupId, VersionNumber);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_LeaveAttachments_Active'
      AND object_id = OBJECT_ID('dbo.LeaveAttachments')
)
BEGIN
    CREATE INDEX IX_LeaveAttachments_Active
        ON dbo.LeaveAttachments(LeaveId, IsCurrentVersion, IsDeleted);
END
GO

------------------------------------------------------------
-- Leave Attachments Verification
------------------------------------------------------------
SELECT
    CASE
        WHEN OBJECT_ID('dbo.LeaveAttachments','U') IS NOT NULL
            THEN 'Available'
        ELSE 'Missing'
    END AS LeaveAttachmentsTableStatus;

IF OBJECT_ID('dbo.LeaveAttachments','U') IS NOT NULL
BEGIN
    SELECT TOP 50
        LeaveAttachmentId,
        DocumentGroupId,
        LeaveId,
        OriginalFileName,
        StoredFileName,
        RelativePath,
        FileExtension,
        ContentType,
        FileSize,
        VersionNumber,
        IsCurrentVersion,
        IsDeleted,
        UploadedBy,
        UploadedDate,
        ReplacedAttachmentId,
        DeletedBy,
        DeletedDate
    FROM dbo.LeaveAttachments
    ORDER BY UploadedDate DESC;
END
GO

------------------------------------------------------------
-- Leave Attachments Development Reset Commands
-- Use carefully and only in development.
------------------------------------------------------------
/*
DELETE FROM dbo.LeaveAttachments;
DBCC CHECKIDENT ('dbo.LeaveAttachments', RESEED, 0);
*/

------------------------------------------------------------
-- API Infrastructure and Performance Readiness Verification
------------------------------------------------------------
-- No new database tables are required for API versioning, standardized
-- responses, caching, rate limiting, correlation IDs, request logging,
-- secure error handling or health monitoring.

-- Verify current database and SQL Server instance.
SELECT
    DB_NAME() AS ActiveDatabase,
    @@SERVERNAME AS SqlServerInstance,
    SYSUTCDATETIME() AS VerifiedAtUtc;

-- Verify EF migration history.
IF OBJECT_ID('dbo.__EFMigrationsHistory', 'U') IS NOT NULL
BEGIN
    SELECT *
    FROM dbo.__EFMigrationsHistory
    ORDER BY MigrationId DESC;
END
ELSE
BEGIN
    PRINT 'dbo.__EFMigrationsHistory was not found. Run Update-Database.';
END;

-- Verify core tables used by V1 and V2 business APIs.
SELECT
    RequiredTable.TableName,
    CASE
        WHEN ExistingTable.object_id IS NULL THEN 'Missing'
        ELSE 'Available'
    END AS TableStatus
FROM
(
    VALUES
        ('Users'),
        ('Departments'),
        ('LeaveRequests'),
        ('LeaveBalances'),
        ('LeavePolicies'),
        ('LeavePolicyConfigurations'),
        ('LeavePolicyRules'),
        ('HolidayCalendars'),
        ('WorkflowConfigurations'),
        ('WorkflowSteps'),
        ('LeaveApprovalSteps'),
        ('ApprovalDelegations'),
        ('DelegationHistories'),
        ('AuditLogs'),
        ('Notifications'),
        ('GeneratedReports'),
        ('LeaveAttachments')
) AS RequiredTable(TableName)
LEFT JOIN sys.tables ExistingTable
    ON ExistingTable.name = RequiredTable.TableName
ORDER BY RequiredTable.TableName;

-- Lightweight SQL connectivity check for the health endpoint.
SELECT 1 AS DatabaseHealthCheck;
GO

/* ==========================================================
   System Configuration and Feature Toggle Management
   ========================================================== */

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.SystemConfigurations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SystemConfigurations
    (
        SystemConfigurationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SystemConfigurations PRIMARY KEY,
        ConfigurationKey NVARCHAR(150) NOT NULL,
        ConfigurationValue NVARCHAR(4000) NOT NULL,
        DataType NVARCHAR(30) NOT NULL,
        Category NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsSensitive BIT NOT NULL CONSTRAINT DF_SystemConfigurations_IsSensitive DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_SystemConfigurations_IsActive DEFAULT (1),
        CreatedBy INT NOT NULL,
        CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_SystemConfigurations_CreatedDate DEFAULT SYSUTCDATETIME(),
        UpdatedBy INT NULL,
        UpdatedDate DATETIME2 NULL,
        DeletedBy INT NULL,
        DeletedDate DATETIME2 NULL,
        DeleteReason NVARCHAR(500) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_SystemConfigurations_ConfigurationKey UNIQUE (ConfigurationKey),
        CONSTRAINT CK_SystemConfigurations_DataType CHECK (DataType IN ('String','Integer','Decimal','Boolean','DateTime','Json','StringList'))
    );
END;

IF OBJECT_ID('dbo.FeatureToggles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FeatureToggles
    (
        FeatureToggleId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FeatureToggles PRIMARY KEY,
        FeatureKey NVARCHAR(150) NOT NULL,
        DisplayName NVARCHAR(200) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_FeatureToggles_IsEnabled DEFAULT (0),
        IsCritical BIT NOT NULL CONSTRAINT DF_FeatureToggles_IsCritical DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_FeatureToggles_IsActive DEFAULT (1),
        CreatedBy INT NOT NULL,
        CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_FeatureToggles_CreatedDate DEFAULT SYSUTCDATETIME(),
        UpdatedBy INT NULL,
        UpdatedDate DATETIME2 NULL,
        DeletedBy INT NULL,
        DeletedDate DATETIME2 NULL,
        DeleteReason NVARCHAR(500) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_FeatureToggles_FeatureKey UNIQUE (FeatureKey)
    );
END;

IF OBJECT_ID('dbo.ConfigurationHistories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConfigurationHistories
    (
        ConfigurationHistoryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConfigurationHistories PRIMARY KEY,
        EntityType NVARCHAR(30) NOT NULL,
        EntityId INT NOT NULL,
        ConfigurationKey NVARCHAR(150) NOT NULL,
        ChangeType NVARCHAR(30) NOT NULL,
        PreviousValue NVARCHAR(4000) NULL,
        UpdatedValue NVARCHAR(4000) NULL,
        ChangedBy INT NOT NULL,
        ChangedDate DATETIME2 NOT NULL CONSTRAINT DF_ConfigurationHistories_ChangedDate DEFAULT SYSUTCDATETIME(),
        Reason NVARCHAR(500) NULL
    );
    CREATE INDEX IX_ConfigurationHistories_Key_Date ON dbo.ConfigurationHistories(ConfigurationKey, ChangedDate DESC);
END;

DECLARE @SeedAdminId INT = COALESCE((SELECT TOP (1) UserId FROM dbo.Users WHERE Role = 'Admin' ORDER BY UserId), 1);

MERGE dbo.SystemConfigurations AS target
USING (VALUES
 ('leave.maximumrequestdurationdays','30','Integer','Leave','Global fallback maximum leave request duration in days.'),
 ('leave.defaultnoticeperioddays','1','Integer','Leave','Default notice period when no specific leave policy exists.'),
 ('document.maximumfilesizebytes','10485760','Integer','Document','Maximum attachment size in bytes.'),
 ('document.maximumattachmentsperleave','10','Integer','Document','Maximum active attachments per leave request.'),
 ('document.allowedextensions','[".pdf",".doc",".docx",".jpg",".jpeg",".png"]','StringList','Document','Allowed attachment file extensions.'),
 ('authentication.sessiontimeoutminutes','60','Integer','Authentication','JWT expiry for newly issued tokens.'),
 ('password.minimumlength','8','Integer','PasswordPolicy','Minimum password length.'),
 ('password.requireuppercase','true','Boolean','PasswordPolicy','Require an uppercase letter.'),
 ('password.requirelowercase','true','Boolean','PasswordPolicy','Require a lowercase letter.'),
 ('password.requirenumeric','true','Boolean','PasswordPolicy','Require a numeric character.'),
 ('password.requirespecialcharacter','true','Boolean','PasswordPolicy','Require a special character.'),
 ('reporting.dailyhour','1','Integer','Reporting','Daily scheduled-report hour.'),
 ('reporting.weeklyhour','2','Integer','Reporting','Weekly scheduled-report hour.'),
 ('reporting.monthlyhour','3','Integer','Reporting','Monthly scheduled-report hour.'),
 ('reporting.retentiondays','90','Integer','Reporting','Generated report retention period.')
) AS source(ConfigurationKey, ConfigurationValue, DataType, Category, Description)
ON target.ConfigurationKey = source.ConfigurationKey
WHEN NOT MATCHED THEN
 INSERT (ConfigurationKey, ConfigurationValue, DataType, Category, Description, IsSensitive, IsActive, CreatedBy)
 VALUES (source.ConfigurationKey, source.ConfigurationValue, source.DataType, source.Category, source.Description, 0, 1, @SeedAdminId);

MERGE dbo.FeatureToggles AS target
USING (VALUES
 ('emailnotifications','Email Notifications','Controls email delivery globally.',1,0),
 ('signalrnotifications','SignalR Notifications','Controls real-time SignalR delivery globally.',1,0),
 ('documentuploads','Document Uploads','Controls attachment upload and replacement operations.',1,0),
 ('scheduledreportgeneration','Scheduled Report Generation','Controls automatic background report generation.',1,0),
 ('businessauditlogging','Business Audit Logging','Controls optional non-critical business audit events.',1,0),
 ('criticalauditlogging','Critical Audit Logging','Critical security and configuration auditing; cannot be disabled.',1,1)
) AS source(FeatureKey, DisplayName, Description, IsEnabled, IsCritical)
ON target.FeatureKey = source.FeatureKey
WHEN NOT MATCHED THEN
 INSERT (FeatureKey, DisplayName, Description, IsEnabled, IsCritical, IsActive, CreatedBy)
 VALUES (source.FeatureKey, source.DisplayName, source.Description, source.IsEnabled, source.IsCritical, 1, @SeedAdminId);

COMMIT TRANSACTION;

GO

/* ==========================================================
   TASK 13 - EMPLOYEE SELF-SERVICE PORTAL & PROFILE MANAGEMENT
   Source: EF Core migration 20260727072318
   ========================================================== */

SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'[dbo].[EmployeeProfiles]', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[EmployeeProfiles]
        (
            [EmployeeProfileId] INT IDENTITY(1,1) NOT NULL,
            [UserId] INT NOT NULL,
            [PhoneNumber] NVARCHAR(30) NULL,
            [Address] NVARCHAR(500) NULL,
            [DateOfBirth] DATE NULL,
            [EmergencyContactName] NVARCHAR(100) NULL,
            [EmergencyContactPhone] NVARCHAR(30) NULL,
            [EmployeeCode] NVARCHAR(50) NULL,
            [Designation] NVARCHAR(100) NULL,
            [DateOfJoining] DATE NULL,
            [EmploymentType] NVARCHAR(50) NULL,
            [WorkLocation] NVARCHAR(150) NULL,
            [ProfilePicturePath] NVARCHAR(1000) NULL,
            [ProfilePictureContentType] NVARCHAR(150) NULL,
            [ProfilePictureFileName] NVARCHAR(260) NULL,
            [CreatedDate] DATETIME2 NOT NULL
                CONSTRAINT [DF_EmployeeProfiles_CreatedDate]
                DEFAULT SYSUTCDATETIME(),
            [UpdatedDate] DATETIME2 NULL,

            CONSTRAINT [PK_EmployeeProfiles]
                PRIMARY KEY ([EmployeeProfileId]),

            CONSTRAINT [FK_EmployeeProfiles_Users_UserId]
                FOREIGN KEY ([UserId])
                REFERENCES [dbo].[Users] ([UserId])
        );

        CREATE UNIQUE INDEX [IX_EmployeeProfiles_UserId]
            ON [dbo].[EmployeeProfiles] ([UserId]);

        CREATE UNIQUE INDEX [UX_EmployeeProfiles_EmployeeCode]
            ON [dbo].[EmployeeProfiles] ([EmployeeCode])
            WHERE [EmployeeCode] IS NOT NULL;
    END;

    IF OBJECT_ID(N'[dbo].[EmployeeProfileSettings]', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[EmployeeProfileSettings]
        (
            [EmployeeProfileSettingId] INT IDENTITY(1,1) NOT NULL,
            [UserId] INT NOT NULL,
            [Language] NVARCHAR(20) NOT NULL
                CONSTRAINT [DF_EmployeeProfileSettings_Language]
                DEFAULT N'en',
            [TimeZone] NVARCHAR(100) NOT NULL
                CONSTRAINT [DF_EmployeeProfileSettings_TimeZone]
                DEFAULT N'UTC',
            [DateFormat] NVARCHAR(30) NOT NULL
                CONSTRAINT [DF_EmployeeProfileSettings_DateFormat]
                DEFAULT N'dd-MM-yyyy',
            [Theme] NVARCHAR(10) NOT NULL
                CONSTRAINT [DF_EmployeeProfileSettings_Theme]
                DEFAULT N'System',
            [CreatedDate] DATETIME2 NOT NULL
                CONSTRAINT [DF_EmployeeProfileSettings_CreatedDate]
                DEFAULT SYSUTCDATETIME(),
            [UpdatedDate] DATETIME2 NULL,

            CONSTRAINT [PK_EmployeeProfileSettings]
                PRIMARY KEY ([EmployeeProfileSettingId]),

            CONSTRAINT [FK_EmployeeProfileSettings_Users_UserId]
                FOREIGN KEY ([UserId])
                REFERENCES [dbo].[Users] ([UserId])
        );

        CREATE UNIQUE INDEX [IX_EmployeeProfileSettings_UserId]
            ON [dbo].[EmployeeProfileSettings] ([UserId]);
    END;

    IF OBJECT_ID(N'[dbo].[LoginHistories]', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[LoginHistories]
        (
            [LoginHistoryId] BIGINT IDENTITY(1,1) NOT NULL,
            [UserId] INT NULL,
            [AttemptedEmail] NVARCHAR(150) NOT NULL,
            [IsSuccessful] BIT NOT NULL,
            [LoginDate] DATETIME2 NOT NULL
                CONSTRAINT [DF_LoginHistories_LoginDate]
                DEFAULT SYSUTCDATETIME(),
            [IpAddress] NVARCHAR(64) NULL,
            [UserAgent] NVARCHAR(500) NULL,
            [FailureReason] NVARCHAR(250) NULL,

            CONSTRAINT [PK_LoginHistories]
                PRIMARY KEY ([LoginHistoryId]),

            CONSTRAINT [FK_LoginHistories_Users_UserId]
                FOREIGN KEY ([UserId])
                REFERENCES [dbo].[Users] ([UserId])
        );

        CREATE INDEX [IX_LoginHistories_UserId_LoginDate]
            ON [dbo].[LoginHistories] ([UserId], [LoginDate] DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* ==========================================================
   FINAL DATABASE VERIFICATION - THROUGH TASK 13
   ========================================================== */

SELECT RequiredObject.ObjectName,
       CASE WHEN OBJECT_ID(RequiredObject.ObjectName, 'U') IS NOT NULL
            THEN 'Available' ELSE 'Missing' END AS ObjectStatus
FROM (VALUES
    (N'dbo.EmployeeProfiles'),
    (N'dbo.EmployeeProfileSettings'),
    (N'dbo.LoginHistories')
) AS RequiredObject(ObjectName)
ORDER BY RequiredObject.ObjectName;
GO
