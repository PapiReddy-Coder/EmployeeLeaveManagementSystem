using EmployeeLeaveManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeavePolicy> LeavePolicies => Set<LeavePolicy>();
    public DbSet<LeaveBalanceTransaction> LeaveBalanceTransactions => Set<LeaveBalanceTransaction>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<LeavePolicyConfiguration> LeavePolicyConfigurations => Set<LeavePolicyConfiguration>();
    public DbSet<LeavePolicyRule> LeavePolicyRules => Set<LeavePolicyRule>();
    public DbSet<HolidayCalendar> HolidayCalendars => Set<HolidayCalendar>();
    public DbSet<CarryForwardHistory> CarryForwardHistories => Set<CarryForwardHistory>();
    public DbSet<WorkflowConfiguration> WorkflowConfigurations => Set<WorkflowConfiguration>();
    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();
    public DbSet<LeaveApprovalStep> LeaveApprovalSteps => Set<LeaveApprovalStep>();
    public DbSet<ApprovalDelegation> ApprovalDelegations => Set<ApprovalDelegation>();
    public DbSet<DelegationHistory> DelegationHistories => Set<DelegationHistory>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<GeneratedReport> GeneratedReports => Set<GeneratedReport>();
    public DbSet<LeaveAttachment> LeaveAttachments => Set<LeaveAttachment>();
    public DbSet<SystemConfiguration> SystemConfigurations => Set<SystemConfiguration>();
    public DbSet<FeatureToggle> FeatureToggles => Set<FeatureToggle>();
    public DbSet<ConfigurationHistory> ConfigurationHistories => Set<ConfigurationHistory>();
    public DbSet<EmployeeProfile> EmployeeProfiles => Set<EmployeeProfile>();
    public DbSet<EmployeeProfileSetting> EmployeeProfileSettings => Set<EmployeeProfileSetting>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.UserId);
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.FullName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Email).IsRequired().HasMaxLength(150);
            entity.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(x => x.Role).IsRequired().HasMaxLength(50);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.Department)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Manager)
                .WithMany(x => x.TeamMembers)
                .HasForeignKey(x => x.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("Departments");
            entity.HasKey(x => x.DepartmentId);
            entity.HasIndex(x => x.DepartmentName).IsUnique();
            entity.Property(x => x.DepartmentName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<LeavePolicyConfiguration>(entity =>
        {
            entity.ToTable("LeavePolicyConfigurations");
            entity.HasKey(x => x.LeavePolicyConfigurationId);
            entity.Property(x => x.PolicyName).IsRequired().HasMaxLength(150);
            entity.Property(x => x.ScopeType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.Department)
                .WithMany()
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeavePolicyRule>(entity =>
        {
            entity.ToTable("LeavePolicyRules");
            entity.HasKey(x => x.LeavePolicyRuleId);
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.LeaveTypeName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.MaxLeaveDaysPerYear).HasColumnType("decimal(6,2)");
            entity.Property(x => x.MaxConsecutiveDaysPerRequest).HasColumnType("decimal(6,2)");
            entity.Property(x => x.CarryForwardCapDays).HasColumnType("decimal(6,2)");
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasOne(x => x.PolicyConfiguration)
                .WithMany(x => x.Rules)
                .HasForeignKey(x => x.LeavePolicyConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.LeavePolicyConfigurationId, x.LeaveType });
        });

        modelBuilder.Entity<HolidayCalendar>(entity =>
        {
            entity.ToTable("HolidayCalendars");
            entity.HasKey(x => x.HolidayCalendarId);
            entity.Property(x => x.HolidayName).IsRequired().HasMaxLength(150);
            entity.Property(x => x.ScopeType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.Region).HasMaxLength(100);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.Department)
                .WithMany()
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.HolidayDate, x.ScopeType, x.DepartmentId, x.Region });
        });

        modelBuilder.Entity<CarryForwardHistory>(entity =>
        {
            entity.ToTable("CarryForwardHistories");
            entity.HasKey(x => x.CarryForwardHistoryId);
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.UnusedDays).HasColumnType("decimal(6,2)");
            entity.Property(x => x.CarriedForwardDays).HasColumnType("decimal(6,2)");
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.Property(x => x.ProcessedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.UserId, x.LeaveType, x.FromYear, x.ToYear }).IsUnique();
            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });



        modelBuilder.Entity<WorkflowConfiguration>(entity =>
        {
            entity.ToTable("WorkflowConfigurations");
            entity.HasKey(x => x.WorkflowConfigurationId);
            entity.Property(x => x.WorkflowName).IsRequired().HasMaxLength(150);
            entity.Property(x => x.ScopeType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.LeaveType).HasMaxLength(20);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.Department)
                .WithMany()
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.ScopeType, x.DepartmentId, x.LeaveType, x.IsActive });
        });

        modelBuilder.Entity<WorkflowStep>(entity =>
        {
            entity.ToTable("WorkflowSteps");
            entity.HasKey(x => x.WorkflowStepId);
            entity.Property(x => x.ApproverType).IsRequired().HasMaxLength(50);
            entity.Property(x => x.ApproverRole).HasMaxLength(50);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasOne(x => x.WorkflowConfiguration)
                .WithMany(x => x.Steps)
                .HasForeignKey(x => x.WorkflowConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.ApproverUser)
                .WithMany()
                .HasForeignKey(x => x.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WorkflowConfigurationId, x.LevelNumber }).IsUnique();
        });

        modelBuilder.Entity<LeaveApprovalStep>(entity =>
        {
            entity.ToTable("LeaveApprovalSteps");
            entity.HasKey(x => x.LeaveApprovalStepId);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(30);
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.LeaveRequest)
                .WithMany()
                .HasForeignKey(x => x.LeaveId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.ApproverUser)
                .WithMany()
                .HasForeignKey(x => x.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.OriginalApproverUser)
                .WithMany()
                .HasForeignKey(x => x.OriginalApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.LeaveId, x.LevelNumber }).IsUnique();
        });

        modelBuilder.Entity<ApprovalDelegation>(entity =>
        {
            entity.ToTable("ApprovalDelegations");
            entity.HasKey(x => x.ApprovalDelegationId);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(30);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.FromManager)
                .WithMany()
                .HasForeignKey(x => x.FromManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ToManager)
                .WithMany()
                .HasForeignKey(x => x.ToManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.FromManagerId, x.ToManagerId, x.StartDate, x.EndDate });
        });

        modelBuilder.Entity<DelegationHistory>(entity =>
        {
            entity.ToTable("DelegationHistories");
            entity.HasKey(x => x.DelegationHistoryId);
            entity.Property(x => x.Action).IsRequired().HasMaxLength(50);
            entity.Property(x => x.Remarks).HasMaxLength(1000);
            entity.Property(x => x.PerformedDate).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(x => x.AuditLogId);
            entity.Property(x => x.UserName).HasMaxLength(150);
            entity.Property(x => x.ModuleName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.ActionName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.EntityName).HasMaxLength(100);
            entity.Property(x => x.EntityId).HasMaxLength(100);
            entity.Property(x => x.RequestIdentifier).HasMaxLength(100);
            entity.Property(x => x.IpAddress).HasMaxLength(60);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.UserId, x.ModuleName, x.CreatedDate });
        });

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequests");
            entity.HasKey(x => x.LeaveId);
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.Reason).IsRequired().HasMaxLength(500);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(x => x.ManagerRemarks).HasMaxLength(500);
            entity.Property(x => x.CancelRemarks).HasMaxLength(500);
            entity.Property(x => x.TotalDays).HasColumnType("decimal(5,2)");
            entity.HasOne(x => x.User)
                .WithMany(x => x.LeaveRequests)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Manager)
                .WithMany()
                .HasForeignKey(x => x.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(x => x.NotificationId);
            entity.Property(x => x.Title).IsRequired().HasMaxLength(150);
            entity.Property(x => x.Message).IsRequired().HasMaxLength(1000);
            entity.Property(x => x.IsRead).HasDefaultValue(false);
            entity.HasOne(x => x.User)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.ToTable("LeaveBalances");
            entity.HasKey(x => x.LeaveBalanceId);
            entity.HasIndex(x => new { x.UserId, x.LeaveType }).IsUnique();
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.TotalCredited).HasColumnType("decimal(6,2)");
            entity.Property(x => x.Used).HasColumnType("decimal(6,2)");
            entity.Property(x => x.AvailableBalance).HasColumnType("decimal(6,2)");
            entity.HasOne(x => x.User)
                .WithMany(x => x.LeaveBalances)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeavePolicy>(entity =>
        {
            entity.ToTable("LeavePolicies");
            entity.HasKey(x => x.LeavePolicyId);
            entity.HasIndex(x => x.LeaveType).IsUnique();
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.LeaveTypeName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.InitialBalance).HasColumnType("decimal(6,2)");
            entity.Property(x => x.MonthlyAccrual).HasColumnType("decimal(6,2)");
        });



        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("NotificationPreferences");
            entity.HasKey(x => x.NotificationPreferenceId);
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.EmailNotificationsEnabled).HasDefaultValue(true);
            entity.Property(x => x.RealTimeNotificationsEnabled).HasDefaultValue(true);
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne(x => x.User)
                .WithOne(x => x.NotificationPreference)
                .HasForeignKey<NotificationPreference>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveBalanceTransaction>(entity =>
        {
            entity.ToTable("LeaveBalanceTransactions");
            entity.HasKey(x => x.TransactionId);
            entity.Property(x => x.LeaveType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.TransactionType).IsRequired().HasMaxLength(20);
            entity.Property(x => x.Days).HasColumnType("decimal(6,2)");
            entity.Property(x => x.Remarks).HasMaxLength(500);
            entity.HasIndex(x => new { x.UserId, x.LeaveType, x.TransactionType, x.AccrualYear, x.AccrualMonth })
                .HasDatabaseName("IX_LeaveBalanceTransactions_Accrual_DuplicateCheck");
        });

        modelBuilder.Entity<GeneratedReport>(entity =>
        {
            entity.ToTable("GeneratedReports");
            entity.HasKey(x => x.GeneratedReportId);
            entity.Property(x => x.ReportName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.ReportType).IsRequired().HasMaxLength(80);
            entity.Property(x => x.GeneratedByName).HasMaxLength(150);
            entity.Property(x => x.FileFormat).IsRequired().HasMaxLength(20);
            entity.Property(x => x.FilePath).HasMaxLength(1000);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(30);
            entity.Property(x => x.GenerationMode).HasMaxLength(30);
            entity.Property(x => x.FilterJson).HasMaxLength(2000);
            entity.Property(x => x.FailureReason).HasMaxLength(2000);
            entity.Property(x => x.GeneratedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.ReportType, x.GeneratedAt });
            entity.HasIndex(x => new { x.Status, x.IsDeleted });
        });

        modelBuilder.Entity<LeaveAttachment>(entity =>
        {
            entity.ToTable("LeaveAttachments");
            entity.HasKey(x => x.LeaveAttachmentId);
            entity.Property(x => x.DocumentGroupId).IsRequired();
            entity.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(260);
            entity.Property(x => x.StoredFileName).IsRequired().HasMaxLength(260);
            entity.Property(x => x.RelativePath).IsRequired().HasMaxLength(1000);
            entity.Property(x => x.FileExtension).IsRequired().HasMaxLength(20);
            entity.Property(x => x.ContentType).IsRequired().HasMaxLength(150);
            entity.Property(x => x.UploadedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.LeaveId, x.IsCurrentVersion, x.IsDeleted });
            entity.HasIndex(x => new { x.DocumentGroupId, x.VersionNumber }).IsUnique();
            entity.HasOne(x => x.LeaveRequest).WithMany().HasForeignKey(x => x.LeaveId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.UploadedByUser).WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<SystemConfiguration>(entity =>
        {
            entity.ToTable("SystemConfigurations");
            entity.HasKey(x => x.SystemConfigurationId);
            entity.HasIndex(x => x.ConfigurationKey).IsUnique();
            entity.Property(x => x.ConfigurationKey).IsRequired().HasMaxLength(150);
            entity.Property(x => x.ConfigurationValue).IsRequired().HasMaxLength(4000);
            entity.Property(x => x.DataType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.Category).IsRequired().HasMaxLength(100);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<FeatureToggle>(entity =>
        {
            entity.ToTable("FeatureToggles");
            entity.HasKey(x => x.FeatureToggleId);
            entity.HasIndex(x => x.FeatureKey).IsUnique();
            entity.Property(x => x.FeatureKey).IsRequired().HasMaxLength(150);
            entity.Property(x => x.DisplayName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.Property(x => x.CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()");
        });


        modelBuilder.Entity<EmployeeProfile>(entity =>
        {
            entity.ToTable("EmployeeProfiles"); entity.HasKey(x => x.EmployeeProfileId); entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30); entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.EmployeeCode).HasMaxLength(50); entity.HasIndex(x => x.EmployeeCode).IsUnique().HasFilter("[EmployeeCode] IS NOT NULL");
            entity.HasOne(x => x.User).WithOne(x => x.EmployeeProfile).HasForeignKey<EmployeeProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmployeeProfileSetting>(entity =>
        {
            entity.ToTable("EmployeeProfileSettings"); entity.HasKey(x => x.EmployeeProfileSettingId); entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.Language).HasDefaultValue("en"); entity.Property(x => x.TimeZone).HasDefaultValue("UTC"); entity.Property(x => x.DateFormat).HasDefaultValue("dd-MM-yyyy"); entity.Property(x => x.Theme).HasDefaultValue("System");
            entity.HasOne(x => x.User).WithOne(x => x.EmployeeProfileSetting).HasForeignKey<EmployeeProfileSetting>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LoginHistory>(entity =>
        {
            entity.ToTable("LoginHistories"); entity.HasKey(x => x.LoginHistoryId); entity.Property(x => x.LoginDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.UserId, x.LoginDate }); entity.HasOne(x => x.User).WithMany(x => x.LoginHistories).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConfigurationHistory>(entity =>
        {
            entity.ToTable("ConfigurationHistories");
            entity.HasKey(x => x.ConfigurationHistoryId);
            entity.Property(x => x.EntityType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.ConfigurationKey).IsRequired().HasMaxLength(150);
            entity.Property(x => x.ChangeType).IsRequired().HasMaxLength(30);
            entity.Property(x => x.ChangedDate).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.ConfigurationKey, x.ChangedDate });
        });
    }
}
