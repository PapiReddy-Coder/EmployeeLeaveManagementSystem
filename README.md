# Employee Leave Management System

The Employee Leave Management System is a .NET 8 ASP.NET Core Web API solution that integrates User Management, Notifications, Leave Request and Approval Workflow, Testing, Performance, Deployment, Admin Dashboard APIs, and Security Hardening into a single final submission.

## Core Features

- JWT Authentication and Role-Based Authorization
- User Management for Admin, Manager, and Employee roles
- Leave Request and Approval Workflow
- Leave Balance Management and Monthly Leave Accrual
- Database-based Notifications
- Admin/Manager Dashboard Summary APIs
- API Versioning using `/api/v1`
- Rate Limiting
- Health Checks
- Serilog Structured Logging
- IMemoryCache for low-volatility data
- Secure Response Headers
- Input Sanitization Middleware
- Dockerfile
- GitHub Actions CI/CD
- xUnit, Moq, and WebApplicationFactory Tests

## Technology Stack

- .NET 8
- ASP.NET Core Web API
- Entity Framework Core 8
- SQL Server
- JWT Bearer Authentication
- Swagger / OpenAPI
- xUnit, Moq, WebApplicationFactory
- IMemoryCache
- Serilog
- Docker
- GitHub Actions
- Git / GitHub

## API Version

Current API version:

```text
v1
```

Example endpoints:

```http
POST /api/v1/Auth/login
POST /api/v1/Leave/apply
GET  /api/v1/Leave/history
GET  /api/v1/Leave/balance
GET  /api/v1/Leave/pending-team
PUT  /api/v1/Leave/approve/{leaveId}
PUT  /api/v1/Leave/reject/{leaveId}
GET  /api/v1/Dashboard/summary
GET  /health
```

## Dashboard API

Dashboard endpoint:

```http
GET /api/v1/Dashboard/summary
```

Access rules:

- Admin receives organization-wide dashboard metrics.
- Manager receives metrics scoped only to assigned team members.

Dashboard metrics:

- Total Active Employees
- Pending Leave Requests Count
- Approved Requests in Current Month
- Rejected Requests in Current Month
- Total Notifications Count
- Unread Notifications Count

## Security Hardening

Implemented security improvements:

- HTTPS redirection
- HSTS outside Development environment
- JWT secret removed from `appsettings.json`
- JWT secret expected from User Secrets or environment variables
- Secure response headers middleware
- Input sanitization middleware
- Centralized exception handling
- Consistent API response format

### Local User Secrets Setup

Run from the API project folder:

```powershell
dotnet user-secrets init
dotnet user-secrets set "JwtSettings:Key" "your-strong-secret-key-minimum-32-characters"
```

For deployment, configure the secret as an environment variable:

```text
JwtSettings__Key=your-strong-secret-key-minimum-32-characters
```

## Rate Limiting

Rate limiting uses a fixed-window policy:

```text
100 requests per minute
```

## Health Check

```http
GET /health
```

Expected response:

```text
Healthy
```

## Testing

Test project:

```text
EmployeeLeaveManagementSystem.Tests
```

Test coverage includes:

- Authentication service
- Leave service
- Notification service
- User management service
- Integration tests for login and leave approval workflow

Run tests:

```powershell
dotnet test
```

Generate coverage:

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

## Docker

Build image from the API project folder:

```powershell
docker build -t employee-leave-management-api .
```

Run container:

```powershell
docker run -p 8080:8080 employee-leave-management-api
```

## CI/CD

GitHub Actions workflow:

```text
.github/workflows/dotnet.yml
```

Pipeline steps:

- Checkout code
- Setup .NET 8
- Restore NuGet packages
- Build solution
- Run tests

## Documentation

Final documentation is available in the `Docs` folder:

- Final Technical Documentation
- Security Hardening Summary
- Test Coverage Report

## Final Deliverables

- Final consolidated source code
- Admin Dashboard API endpoints
- Updated Swagger documentation
- Consolidated Postman collection
- Security hardening summary
- Final technical documentation
- GitHub repository link

---

# Real-Time Notifications & Email Integration

The notification module has been extended with multi-channel delivery.

## SignalR Hub

```text
/hubs/notifications
```

- Uses existing JWT authentication.
- Connected users are assigned to user-specific SignalR groups.
- Clients receive messages through the `ReceiveNotification` event.
- Designed for future Angular/React integration, while backend testing can be demonstrated using a simple SignalR client.

## Email Integration

Email dispatch is implemented using MailKit SMTP.

Sensitive SMTP credentials must be configured using User Secrets or environment variables, not source code.

Example environment variables:

```text
SmtpSettings__Host=smtp.example.com
SmtpSettings__Port=587
SmtpSettings__Username=your-user
SmtpSettings__Password=your-password
SmtpSettings__FromEmail=no-reply@example.com
SmtpSettings__FromName=Employee Leave Management System
```

## Notification Preferences API

```http
GET /api/v1/notification-preferences/my
PUT /api/v1/notification-preferences/my
```

Request body:

```json
{
  "emailNotificationsEnabled": true,
  "realTimeNotificationsEnabled": true
}
```

## Background Queue

Notifications are dispatched through a `Channel<T>` background queue so email and SignalR dispatch do not block the main API request pipeline.

## Retry & Failure Handling

Failed dispatch attempts are retried up to three times. Failures are logged with context for debugging.

---

# Task 7 - Leave Policy Engine & Holiday Calendar Integration

This version includes the Leave Policy Engine and Holiday Calendar Integration module.

## New Capabilities

- Organization-level leave policy configuration
- Department-level policy overrides with organization fallback
- Department master table
- Holiday calendar with global, department-specific, and regional holiday support
- Holiday-aware leave day calculation
- Policy enforcement during leave application
- Annual quota validation
- Maximum consecutive day validation
- Minimum notice period validation
- Carry-forward rules per leave type
- Scheduled carry-forward background service
- Admin-only manual carry-forward trigger API

## New API Areas

- `/api/v1/departments`
- `/api/v1/leave-policies`
- `/api/v1/holidays`
- `/api/v1/carry-forward/process`

Run database migration before testing:

```powershell
Update-Database
```

Then verify the new tables:

```sql
SELECT * FROM Departments;
SELECT * FROM LeavePolicyConfigurations;
SELECT * FROM LeavePolicyRules;
SELECT * FROM HolidayCalendars;
SELECT * FROM CarryForwardHistories;
```

---

# Audit Trail, Approval Workflow Engine & Delegation

The system now includes configurable approval workflow, approval delegation, audit logging, and approval progress tracking.

## Approval Workflow Engine

The workflow engine supports:

- Single-level approval
- Multi-level sequential approval
- Department-specific approval hierarchy
- Leave-type-based workflow rules
- Organization-level fallback workflow
- Configurable approval levels without code changes

Department workflow takes priority over organization workflow. If no workflow configuration exists, the system falls back to the existing manager approval flow.

## Delegation

Managers can delegate approval responsibilities during planned absences. Admin users can create or revoke delegation for any manager.

Delegation supports:

- Start and end dates
- Automatic activation and expiry
- Reassignment of pending approvals during active delegation
- Circular delegation prevention
- Delegation history tracking

## Audit Trail

The audit trail records business and security-related events, including leave actions, workflow changes, delegation changes, policy updates, holiday updates, and user management changes.

Audit logs capture:

- User information
- Module and action
- Entity details
- Previous values
- Updated values
- Request identifier
- IP address when available
- Timestamp

## New APIs

```http
POST   /api/v1/workflow-configurations
PUT    /api/v1/workflow-configurations/{id}
DELETE /api/v1/workflow-configurations/{id}
GET    /api/v1/workflow-configurations/active?leaveType=CL&departmentId=1

POST   /api/v1/delegations
GET    /api/v1/delegations
PUT    /api/v1/delegations/{id}/revoke

GET    /api/v1/audit-logs
GET    /api/v1/audit-logs/export/csv
GET    /api/v1/audit-logs/export/excel

GET    /api/v1/workflow-progress/leave/{leaveId}
```

## Database Tables

The latest workflow and audit implementation adds:

- WorkflowConfigurations
- WorkflowSteps
- LeaveApprovalSteps
- ApprovalDelegations
- DelegationHistories
- AuditLogs

Apply the latest migration using:

```powershell
Update-Database
```

## Reporting Dashboard and Scheduled Reports

The latest implementation adds role-based reporting dashboards, advanced filtered reports, CSV/XLSX file generation, generated-report history, downloads, regeneration, deletion, scheduled daily/weekly/monthly generation, Admin notifications and audit logging.

### Dashboard APIs

- `GET /api/v1/reporting-dashboard/admin`
- `GET /api/v1/reporting-dashboard/manager`
- `GET /api/v1/reporting-dashboard/employee`

### Report APIs

- `POST /api/v1/reports/generate`
- `POST /api/v1/reports/{reportId}/regenerate`
- `GET /api/v1/reports`
- `GET /api/v1/reports/{reportId}`
- `GET /api/v1/reports/{reportId}/download`
- `DELETE /api/v1/reports/{reportId}`

Supported report types: Leave Utilization, Employee Leave Balance, Department Performance, Monthly Attendance Summary (leave perspective), and Leave Approval Performance.

## System Configuration and Feature Toggles
Task 12 adds database-driven global settings, Admin-only V1/V2 management APIs, feature toggles, `IMemoryCache` invalidation, dedicated change history, application audit logging, soft delete, typed validation, seeded defaults and SQL Server `rowversion` concurrency. See `Docs/Task12_SystemConfiguration_Technical_Documentation.md` and `EmployeeLeaveManagementSystem/Database/Task12_SystemConfiguration_FeatureToggles.sql`.

## Task 13 – Employee Self-Service Portal
Implemented employee profile/contact management, read-only employment details, profile picture storage abstraction, self-service dashboard, password changes, notification preferences, profile settings, login history, filtered leave history, CSV/XLSX exports, JWT own-data authorization, validation, audit logging, EF migration, SQL script, tests, Swagger comments and Postman collection.

See `Docs/Task13_EmployeeSelfService_Technical_Documentation.md` and `Postman/Task13_Employee_Self_Service.postman_collection.json`.
