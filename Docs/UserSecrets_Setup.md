
# User Secrets Configuration Guide

## Purpose

This project uses **ASP.NET Core User Secrets** to securely store sensitive configuration values (such as the JWT Secret Key) during local development.

This prevents sensitive information from being committed to GitHub.

---

## Step 1 - Initialize User Secrets

Run this command from the folder containing the project (.csproj):

```powershell
dotnet user-secrets init
```

> Note:
> This only needs to be executed once for the project.

---

## Step 2 - Configure JWT Settings

### JWT Secret Key

```powershell
dotnet user-secrets set "JwtSettings:Key" "ThisIsMyVeryStrongJwtSecretKey123456789"
```

### JWT Issuer

```powershell
dotnet user-secrets set "JwtSettings:Issuer" "EmployeeLeaveManagementSystem"
```

### JWT Audience

```powershell
dotnet user-secrets set "JwtSettings:Audience" "EmployeeLeaveManagementUsers"
```

---

## Step 3 - Verify User Secrets

Run:

```powershell
dotnet user-secrets list
```

Expected Output:

```text
JwtSettings:Key = ThisIsMyVeryStrongJwtSecretKey123456789
JwtSettings:Issuer = EmployeeLeaveManagementSystem
JwtSettings:Audience = EmployeeLeaveManagementUsers
```

---

## Program.cs Configuration

The application reads these values using:

```csharp
var jwtKey = builder.Configuration["JwtSettings:Key"];
```

The Issuer and Audience are also loaded from the same configuration source:

```csharp
builder.Configuration["JwtSettings:Issuer"];
builder.Configuration["JwtSettings:Audience"];
```

---

## Why User Secrets?

- Keeps sensitive information out of source control.
- Prevents JWT keys from being exposed in GitHub.
- Recommended by Microsoft for local development.
- Production environments should use Environment Variables or Azure Key Vault.

---

## Production Recommendation

For production deployment, configure:

- Environment Variables
- Azure Key Vault (optional)
- Other secure secret management solutions

Do **not** commit JWT secrets into:

- appsettings.json
- appsettings.Development.json
- GitHub Repository

---

## JWT Configuration Values

| Key | Value |
|------|-------|
| JwtSettings:Key | ThisIsMyVeryStrongJwtSecretKey123456789 |
| JwtSettings:Issuer | EmployeeLeaveManagementSystem |
| JwtSettings:Audience | EmployeeLeaveManagementUsers |

---

### SMTP Password (Gmail App Password)

The SMTP password is required by MailKit to authenticate with the Gmail SMTP server.

For security reasons, the actual Gmail account password should not be used directly in the application.

Instead, Gmail App Password should be generated and stored securely using ASP.NET Core User Secrets.

### Generate Gmail App Password

Steps:

1. Login to Gmail Account

2. Open:

Google Account  
        ↓  
Security  
        ↓  
Enable 2-Step Verification  
        ↓  
App Passwords  
        ↓  
Select App Name  
        ↓  
Generate Password

Google will generate a 16-character password.

Example:

```text
abcd efgh ijkl mnop
```

---

### Store SMTP Password in User Secrets

Run:

```powershell
dotnet user-secrets set "SmtpSettings:Password" "your-generated-gmail-app-password"
```

Example:

```powershell
dotnet user-secrets set "SmtpSettings:Password" "abcd efgh ijkl mnop"
```

---

### Important Notes

- Do not use your normal Gmail login password.
- Do not store SMTP password in appsettings.json.
- Do not commit SMTP credentials to GitHub.
- Each developer should configure their own SMTP credentials locally.

---

### Verify SMTP Configuration

Run:

```powershell
dotnet user-secrets list
```

Expected Output:

```text
SmtpSettings:Username = yourgmail@gmail.com
SmtpSettings:Password = abcd efgh ijkl mnop
```

---

### Runtime Flow

```text
Leave Request Submitted / Approved / Rejected

              ↓

Notification Queue (Channel<T>)

              ↓

Background Service (IHostedService)

              ↓

MailKit Email Service

              ↓

Reads SMTP Username + Password from User Secrets

              ↓

Gmail SMTP Server

              ↓

Employee / Manager receives Email Notification
```

Note: Refer ReadMe.md for better Understanding.

### Security Benefit

Using User Secrets ensures:

✔ SMTP password is not exposed in source code

✔ GitHub repository remains secure

✔ Different environments can use different SMTP accounts

✔ Production can replace User Secrets with Environment Variables or Azure Key Vault
