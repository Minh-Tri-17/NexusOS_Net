# 🚀 NexusOS_Net Setup Guide

This guide will help you set up and run the NexusOS_Net project on your local machine.

---

## 📦 Requirements

Before starting, make sure you have installed:

- 🟪 .NET 10 SDK

- 💻 Visual Studio 2026 (ensure it supports .NET 10)

- 🗄️ Microsoft SQL Server 2022

- ⚡ Redis (for caching & OTP)

---

## 🛢️ Database Scripts

This folder contains SQL scripts used for creating and initializing the NexusOS database (schema + seed data).

### 📂 Files

- 📜 **NexusOS.DAL → Scripts → InitialSchema.SqlServer.sql** → Combined script for Microsoft SQL Server.
- 🐘 **NexusOS.DAL → Scripts → InitialSchema.Postgres.sql** → Combined script for PostgreSQL.

### ⚡ How to Use

#### Option 1: Microsoft SQL Server

1. 🖥️ Open **SQL Server Management Studio (SSMS)** or **Azure Data Studio**.
2. ▶️ Run `InitialSchema.SqlServer.sql` to create and initialize the `NexusOS` database.

#### Option 2: PostgreSQL

1. 🐘 Open **pgAdmin 4** and create a new empty database (e.g., `NexusOS`).
2. 🛠️ Right-click the database → **Query Tool** → open `InitialSchema.Postgres.sql` → click **Execute** (`F5`) to create the tables, constraints, and seed data in the `public` schema.

#### 🔧 Connection Strings

Update the connection strings in `NexusOS.API/appsettings.json` (or `appsettings.Development.json`):

```json
"ConnectionStrings": {
  "Context": "Server=YOUR_SERVER;Database=NexusOS;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;",
  "Redis": "localhost:6379"
}
```

_(For PostgreSQL, use a PostgreSQL connection string such as `Host=localhost;Port=5432;Database=NexusOS;Username=postgres;Password=YOUR_PASSWORD;` and ensure the Npgsql EF Core provider is configured.)_

Replace:

- `YOUR_SERVER` → Your database server instance
- `YOUR_USER` → Database username
- `YOUR_PASSWORD` → Database password
- `Redis` → Your Redis server address (default: `localhost:6379`)

---

## 🔑 API Settings

In your **NexusOS.API project** `appsettings.json` (or `appsettings.Development.json`), configure authentication and mail settings:

```json
"Tokens": {
  "Key": "your-secret-key",
  "Issuer": "NexusOS"
},
"ConfigMail": {
  "SMTPHost": "smtp.gmail.com",
  "SMTPPort": 587,
  "FromEmail": "youremail@gmail.com",
  "EmailPassword": "your-app-password",
  "FromName": "NexusOS System"
}
```

- **Key** → Secret key for JWT authentication (keep it secure).

- **Issuer** → Can be your name, company, or system name.

- **SMTP settings** → Required if you want the system to send emails (e.g., OTP, password reset, notifications). Use an app-specific password for Gmail.

---

## 🌐 API Configuration

Ensure your API runs correctly by checking: `NexusOS.API/Properties/launchSettings.json`

Example:
http://localhost:2026

Adjust the port if necessary.

---

## ▶️ Running the Project

Open `NexusOS_Net.slnx` in Visual Studio 2026.

Set `NexusOS.API` as the Startup Project.

Ensure SQL Server and Redis are running.

Press F5 or click Run.

Open Swagger UI at `http://localhost:2026/swagger` (enabled in Development mode).

---

✅ After completing these steps, your NexusOS_Net project should be ready to run locally! 🚀
