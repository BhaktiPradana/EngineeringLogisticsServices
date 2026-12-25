# Engineering Logistics Services (ELS)

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC%20%26%20Identity-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core%209-CC2927?style=flat-square&logo=microsoftsqlserver)

A comprehensive **Engineering Spare Parts & Logistics Inventory Management System** built with ASP.NET Core 9 MVC and ASP.NET Core Identity. Manages spare part cataloging, barcode/QR generation, stock-in/out transactions, manager approval workflows, and automated low-stock email alerts.

## Key Features

- **Spare Parts Catalog & Lifecycle:** Full CRUD management of engineering parts with department assignment, minimum stock thresholds, and FTP-backed part photography.
- **Barcode & QR Code Generation:** Built-in label generation using `ZXing.Net` for rapid warehouse scanning.
- **Governance & Approval Workflows:** Structured manager approval queues (`ManagerController`) for part edits (`PartEditRequest`), deletions (`PartDeleteRequest`), and revisions (`RevisionRequest`).
- **Automated Low-Stock Alerts:** Sends rich HTML email notifications with embedded part images when stock drops to or below minimum thresholds.
- **Role-Based Security:** Powered by ASP.NET Core Identity (`Manager` and `Staff` roles initialized via `RoleInitializer`).

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core 9.0 MVC (C#) |
| **Authentication** | ASP.NET Core Identity |
| **Database & ORM** | Microsoft SQL Server, Entity Framework Core 9 |
| **Barcode / Media** | ZXing.Net, FTP Service, SMTP Email Service |
| **Logging** | Serilog |

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server instance

### Configuration
Configure database, SMTP, and FTP settings via `dotnet user-secrets` or `appsettings.json`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=ELS_DB;User ID=YOUR_USER;Password=YOUR_PASS;Encrypt=True;TrustServerCertificate=True;"
```

### Run Locally

```bash
dotnet restore
dotnet ef database update
dotnet run
```

## Author

**Bhakti Pradana** — Full-Stack Software Engineer
