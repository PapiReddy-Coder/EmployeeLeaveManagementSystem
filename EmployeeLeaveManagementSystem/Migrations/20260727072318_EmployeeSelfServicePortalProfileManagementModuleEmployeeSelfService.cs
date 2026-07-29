using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeLeaveManagementSystem.Migrations;

public partial class EmployeeSelfServicePortalProfileManagementModuleEmployeeSelfService
    : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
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
");

        migrationBuilder.Sql(@"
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
");

        migrationBuilder.Sql(@"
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
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF OBJECT_ID(N'[dbo].[LoginHistories]', N'U') IS NOT NULL
    DROP TABLE [dbo].[LoginHistories];

IF OBJECT_ID(N'[dbo].[EmployeeProfileSettings]', N'U') IS NOT NULL
    DROP TABLE [dbo].[EmployeeProfileSettings];

IF OBJECT_ID(N'[dbo].[EmployeeProfiles]', N'U') IS NOT NULL
    DROP TABLE [dbo].[EmployeeProfiles];
");
    }
}