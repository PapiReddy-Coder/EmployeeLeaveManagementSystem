# Employee Leave Management System

## Overview

The Employee Leave Management System is a production-ready ASP.NET Core Web API that automates the complete employee leave lifecycle, including secure authentication, configurable leave policies, holiday-aware leave calculation, approval workflows, delegation, audit logging, notifications, role-based dashboards, advanced reporting, scheduled report generation, and administrative management.

The solution follows a layered architecture and is designed to be scalable, secure, configurable, maintainable, and deployment-ready.

---

# Technology Stack

- ASP.NET Core Web API (.NET 8)
- Entity Framework Core
- SQL Server
- JWT Authentication
- Swagger / OpenAPI
- Postman
- SignalR
- MailKit (SMTP)
- Serilog
- xUnit + Moq
- Docker
- GitHub Actions
- API Versioning (V1 & V2)
- Response Caching
- IMemoryCache
- ASP.NET Core Rate Limiting
- Health Checks

---

# Architecture

```text
Client (Swagger / Postman / Web)
            |
        REST APIs
            |
      Controllers
            |
     Business Services
            |
 Entity Framework Core
            |
      SQL Server
```

---

# Functional Modules

- Authentication & Authorization
- User Management
- Department Management
- Leave Management
- Leave Balance Management
- Leave Approval Workflow Engine
- Approval Delegation
- Workflow Progress Tracking
- Leave Policy Management
- Holiday Calendar Management
- Carry Forward Processing
- Notification Management
- Real-Time Notifications
- Email Notifications
- Role-Based Dashboard
- Advanced Reporting
- Scheduled Report Generation
- Report Management
- Audit Trail
- Health Monitoring
- Security Middleware
- Employee Self-Service Portal & Profile Management

---

# Approval Workflow Engine

The application provides a configurable approval workflow engine without requiring source code modifications.

## Features

- Single-Level Approval Workflow
- Multi-Level Approval Workflow
- Sequential Approval Flow
- Department-Specific Approval Hierarchy
- Leave-Type-Based Approval Rules
- Configurable workflow definitions stored in the database

---

# Approval Delegation

Managers can temporarily delegate leave approval responsibilities to another authorized manager.

Supported features include:

- Delegate Assignment
- Delegation Start & End Dates
- Automatic Activation
- Automatic Expiration
- Circular Delegation Prevention
- Delegation History Tracking

---

# Workflow Progress

Workflow progress APIs provide:

- Current Approval Stage
- Completed Approvers
- Pending Approvers
- Final Approval Status

---

# Leave Policy Management

The leave policy engine supports configurable leave rules.

Features include:

- Organization-Level Policies
- Department-Level Policies
- Leave-Type Rules
- Carry Forward Rules
- Encashment Configuration
- Maximum Consecutive Leave Validation
- Working Day Calculations
- Holiday Awareness

---

# Holiday Calendar

Holiday management supports:

- Organization Holidays
- Department-Specific Holidays
- Optional Holidays
- Holiday Search
- Holiday Validation during Leave Application

---

# Carry Forward Processing

Supports:

- Manual Processing
- Scheduled Processing
- Maximum Carry Forward Limits
- Carry Forward History
- Duplicate Processing Prevention

---

# Role-Based Dashboard

The system provides personalized dashboards based on user roles.

## Administrator Dashboard

- Organization Leave Summary
- Department-wise Leave Statistics
- Pending Approval Overview
- Monthly Leave Trends

## Manager Dashboard

- Team Leave Status
- Upcoming Employee Leaves
- Pending Approvals
- Team Leave Balance Summary

## Employee Dashboard

- Leave Balance
- Leave History
- Upcoming Approved Leaves
- Recent Notifications

## Employee Self-Service Portal

Employees can securely manage their own information using JWT-authenticated APIs without exposing user identifiers in requests.

### Features

- Personal Profile Management
- Contact Information Management
- Profile Picture Upload
- Employment Details View
- Change Password
- Notification Preferences
- Profile Settings
- Login History
- Leave History
- CSV/Excel Export


---

# Advanced Reporting

The reporting module provides analytical reports with flexible filtering.

Supported Reports

- Leave Utilization Report
- Employee Leave Balance Report
- Department Performance Report
- Monthly Attendance Summary (Leave Perspective)
- Leave Approval Performance Report

Supported Filters

- Date Range
- Department
- Employee
- Leave Type

Supported Formats

- Excel (.xlsx)
- CSV (.csv)

---

# Scheduled Report Generation

Reports can be generated automatically or manually.

Features

- Daily Scheduled Reports
- Weekly Scheduled Reports
- Monthly Scheduled Reports
- Manual Report Generation
- Report Regeneration
- Report Generation History
- Automatic Cleanup of Old Reports
- Configurable Background Scheduling using IHostedService

---

# Report Management

Generated reports are stored on the server while metadata is maintained in the database.

Supported Features

- View Generated Reports
- Download Reports
- Delete Reports
- Report Metadata
- Report Generation History
- File Storage Management

---

# Audit Trail

The system records major application events including:

- Leave Submitted
- Leave Updated
- Leave Cancelled
- Leave Approved / Rejected
- Workflow Configuration Changes
- Delegation Activities
- Leave Policy Changes
- Holiday Calendar Updates
- User Management Activities
- Report Generation Activities

Each audit record stores:

- User Information
- Action Performed
- Timestamp
- Previous Values
- Updated Values
- Request Identifier
- IP Address (Optional)

---

# API Modules

## Authentication

- Login
- Change Password
- Refresh Token

## Users

- Register User
- Assign Manager
- Assign Role

## Leave

- Apply Leave
- Approve Leave
- Reject Leave
- Cancel Leave
- Leave History
- Leave Balance

## Workflow

- Workflow Configuration APIs
- Workflow Progress APIs

## Delegation

- Create Delegation
- Revoke Delegation
- Delegation History

## Audit

- Retrieve Audit Logs
- Filter by User
- Filter by Module
- Filter by Date Range
- Export Audit Logs

## Leave Policies

- Create
- Update
- Delete
- Validate
- Active Policy Lookup

## Holiday Calendar

- Create
- Update
- Delete
- Search Holidays

## Carry Forward

- Manual Processing
- Background Processing

## Dashboard

- Administrator Dashboard
- Manager Dashboard
- Employee Dashboard

## Reports

- Generate Report
- Manual Report Generation
- Regenerate Report
- Report History
- Download Report
- Delete Report

## System Configuration

- Get Configurations
- Get Configuration
- Create Configuration
- Update Configuration
- Delete Configuration
- Configuration History

## Feature Toggles

- Get Feature Toggles
- Get Toggle Status
- Create Toggle
- Update Toggle
- Enable / Disable Toggle

## Employee Self-Service

- GET /api/v2/employee-self-service/profile
- PUT /api/v2/employee-self-service/profile/personal
- PUT /api/v2/employee-self-service/profile/contact
- POST/GET /api/v2/employee-self-service/profile-picture
- GET /api/v2/employee-self-service/employment-details
- GET /api/v2/employee-self-service/dashboard
- PUT /api/v2/employee-self-service/change-password
- GET/PUT /api/v2/employee-self-service/notification-preferences
- GET/PUT /api/v2/employee-self-service/profile-settings
- GET /api/v2/employee-self-service/login-history
- GET /api/v2/employee-self-service/leave-history
- GET /api/v2/employee-self-service/leave-history/export/csv
- GET /api/v2/employee-self-service/leave-history/export/excel


---

# Security

- JWT Authentication
- Role-Based Authorization
- HTTPS
- Security Headers
- Global Exception Handling
- Input Validation
- Rate Limiting
- Claims-based self-service authorization
- Employee profile ownership validation
- Read-only employment fields
- Profile picture validation (JPG/JPEG/PNG, 2 MB)
- Passwords and JWTs excluded from audit logs

---

# Background Services

- Notification Queue Processing
- Carry Forward Processing
- Delegation Status Processing
- Scheduled Report Generation
- Report Cleanup Processing

---

# Database

Key entities include:

- Users
- Departments
- Leave Requests
- Leave Balances
- Leave Policies
- Leave Policy Configurations
- Leave Policy Rules
- Workflow Configurations
- Workflow Steps
- Leave Approval Steps
- Approval Delegations
- Delegation Histories
- Holiday Calendars
- Carry Forward Histories
- Audit Logs
- Notifications
- Generated Reports
- LeaveAttachments
- SystemConfigurations
- FeatureToggles
- ConfigurationHistories
- EmployeeProfiles
- EmployeeProfileSettings
- LoginHistories

---

# Testing

Unit Tests cover:

- Authentication
- Leave Services
- Leave Policy Engine
- Holiday Calendar
- Carry Forward
- Workflow Engine
- Delegation
- Audit Logging
- Dashboard Services
- Reporting Services
- Scheduled Report Services
- System Configuration Services
- Feature Toggle Services
- Password Policy Services

Integration Tests cover:

- Authentication APIs
- Leave APIs
- Workflow APIs
- Delegation APIs
- Audit APIs
- Dashboard APIs
- Reporting APIs
- Employee Self-Service APIs
- Profile Management APIs
- Dashboard APIs
- Login History APIs
- Profile Picture Upload APIs

Run tests:

```bash
dotnet test
```

---

# Documentation

Project documentation includes:

- Technical Documentation
- Swagger Documentation
- Postman Collection
- Test Coverage Report
- Security Hardening Guide
- Deployment Guide
- Database Setup Script
- System Configuration Technical Documentation

---

# System Configuration & Feature Toggle Management

The application supports centralized runtime configuration management and feature toggling without requiring application redeployment.

## Features

- Runtime configuration updates
- Dynamic feature toggles
- Password policy management
- Configuration history
- Automatic cache refresh
- Soft delete
- Optimistic concurrency (RowVersion)

Supported feature toggles:

- Email Notifications
- SignalR Notifications
- Document Uploads
- Scheduled Report Generation
- Audit Logging

---

# Deployment

Supported deployment options:

- IIS
- Docker
- Azure App Service
- Linux Hosting
- Apply Task13EmployeeSelfService migration
- Configure profile-pictures/{userId} storage
- Configure profile picture upload limits

---

# Deliverables

- Source Code
- REST APIs
- Dashboard APIs
- Reporting Module
- Scheduled Report Service
- Report Download APIs
- Swagger Documentation
- Postman Collection
- Technical Documentation
- Unit Tests
- Integration Tests
- Database Migration Scripts
- Dockerfile
- GitHub Actions
- API Versioning (V1 & V2)
- Response Caching
- IMemoryCache
- ASP.NET Core Rate Limiting
- Health Checks Workflow
- System Configuration Module
- Feature Toggle Module
- Configuration History

---

# Future Enhancements

- Redis Cache
- Azure Key Vault
- OpenTelemetry
- Kubernetes
- Advanced Analytics
- Leave Encashment
- Calendar UI
- Persistent Message Queue
- Mobile Employee Self-Service Portal
- Cloud Profile Picture Storage
- AI-powered Employee Dashboard

---

# REST API Versioning and Performance

The API supports URL-segment versioning:

```http
/api/v1/...
/api/v2/...
```

- **V1** preserves existing endpoints and behavior for backward compatibility.
- **V2** provides enhanced standardized responses, pagination, filtering, sorting, optimized DTO projections, validation, caching, and secure error handling.

Standard JSON responses contain:

```text
success
statusCode
message
data
errors
timestamp
correlationId
```

File downloads, SignalR, Swagger/OpenAPI, and the raw `/health` endpoint are intentionally not wrapped.

## Performance Features

- Response caching for stable GET endpoints
- In-memory cache for departments, leave policies, workflows, and holiday calendars
- Cache invalidation after related create/update/delete operations
- Pagination with a maximum page size of 100
- Allow-listed sorting and filtering
- `AsNoTracking()` and DTO projection for read-only Entity Framework queries

## Rate Limiting

- Global APIs: 100 requests per minute
- Login: 10 requests per minute
- Report generation/regeneration: 5 requests per 10 minutes

## Gateway-Ready Middleware

- `X-Correlation-ID` propagation and generation
- Request logging with execution time and user context
- Secure global exception responses
- Standard field-level validation errors
- Version reporting response headers

## Monitoring APIs

```http
GET /health
GET /api/v1/system/info
GET /api/v2/system/info
GET /api/v1/system/versions
GET /api/v2/system/versions
```

Swagger exposes separate **v1** and **v2** API documents.

# Document Management & Leave Attachments

- Multiple attachments per pending leave request
- Configurable 10 MB limit and PDF/DOC/DOCX/JPG/JPEG/PNG validation
- Unique GUID-based local storage outside `wwwroot`
- Secure metadata, download, replace, soft-delete and version-history APIs
- Employee ownership, manager workflow/delegation and administrator authorization
- Audit logging for upload, successful download, replacement and deletion
- Storage abstraction through `IFileStorageService`
- Available in API V1 and V2

## Endpoints

```http
POST   /api/v1/attachments/leave/{leaveId}
GET    /api/v1/attachments/leave/{leaveId}
GET    /api/v1/attachments/{attachmentId}
GET    /api/v1/attachments/{attachmentId}/download
GET    /api/v1/attachments/{attachmentId}/versions
PUT    /api/v1/attachments/{attachmentId}/replace
DELETE /api/v1/attachments/{attachmentId}
```

Use the same routes with `/api/v2/`. Apply the latest database script before running.
