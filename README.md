# Loan Management System

Native Windows desktop Loan Management System built with **WPF**, **C#**, **.NET 10**, **CommunityToolkit.Mvvm**, **Microsoft.Extensions.DependencyInjection**, **Dapper**, **Npgsql**, and **PostgreSQL 16**.

The application strictly implements the six modules defined in `Data Sheet.xlsx` and the `ledger_group` master specification:

1. **Customer** (`Master --> Customer`)
2. **Nominee** (`Master --> Nominee`)
3. **Plans** (`Master --> Plans`)
4. **Ledger** (`Master --> Ledger`)
5. **Loans** (`Entry --> Loans`)
6. **Receipts** (`Entry --> Receipts`)

## Documentation

- [Modules & Business Rules](docs/MODULES_AND_RULES.md) — field-by-field specification, validation rules, search behavior, loan formulas, due-date schedules, and receipt printing
- [Database Schema & Setup](docs/DATABASE_SCHEMA.md) — PostgreSQL 16 tables, constraints, indexes, `ledger_group` structure, seed data, and transaction guarantees

## Technology Stack

| Layer | Technology |
|---|---|
| Desktop UI | WPF (`net10.0-windows`) |
| MVVM | `CommunityToolkit.Mvvm` (`8.4.2`) |
| Dependency Injection | `Microsoft.Extensions.DependencyInjection` (`10.0.4`) |
| Camera Capture | `AForge.Video` & `AForge.Video.DirectShow` (`2.2.5`) + `System.Drawing.Common` (`9.0.1`) |
| Data Access | `Dapper` (`2.1.66`) + `Npgsql` (`10.0.3`) |
| Database | PostgreSQL 16 |
| Testing | `xUnit` (`2.9.3`) |

## Solution Structure

- `database/`
  - `01_create_database.sql` — creates `loan_management_db`
  - `02_schema.sql` — creates all 9 tables, indexes, constraints, and `updated_at` trigger function
  - `03_seed.sql` — seeds `ledger_group` (`Cash in Hand A/c`) and `plans` (`Daily`, `Weekly`)
- `src/LoanManagement.Domain/` — Domain entities and calculators (`LoanDomainCalculator`, `CustomerIdFormatter`)
- `src/LoanManagement.Application/` — Repository interfaces (`IRepositories.cs`) and application validation services
- `src/LoanManagement.Infrastructure/` — `NpgsqlConnectionFactory` (including `DateOnly` and `DateTimeOffset` Dapper handlers), `AttachmentStorageService`, and parameterized Dapper repositories
- `src/LoanManagement.Wpf/` — Left-navigation WPF shell, views, ViewModels, value converters, and dialogs (`CameraCaptureWindow`, `DocumentPreviewWindow`, `NomineePickerWindow`, `ReceiptPrintPreviewWindow`)
- `tests/LoanManagement.Tests/` — Unit tests (`DomainCalculatorTests`) and live PostgreSQL 16 integration tests (`PostgresIntegrationTests`)

## Installation & Setup

### Prerequisites

- Windows 10 or Windows 11
- .NET 10 SDK (`10.0.401` or newer)
- PostgreSQL 16 running on `localhost:5432`

### 1. Create and Seed the PostgreSQL Database

Run the SQL scripts in `database/` in order using `psql`:

```powershell
psql -h localhost -p 5432 -U postgres -d postgres -v ON_ERROR_STOP=1 -f database/01_create_database.sql
psql -h localhost -p 5432 -U postgres -d loan_management_db -v ON_ERROR_STOP=1 -f database/02_schema.sql
psql -h localhost -p 5432 -U postgres -d loan_management_db -v ON_ERROR_STOP=1 -f database/03_seed.sql
```

### 2. Configure Database Connection

Update `src/LoanManagement.Wpf/appsettings.json` if your PostgreSQL host, port, database, or credentials differ:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=loan_management_db;Username=postgres;Password=postgres"
  }
}
```

### 3. Build, Test, and Run

```powershell
dotnet restore LoanManagementSystem.sln
dotnet build LoanManagementSystem.sln --no-restore
dotnet test tests/LoanManagement.Tests/LoanManagement.Tests.csproj --no-build
dotnet run --project src/LoanManagement.Wpf/LoanManagement.Wpf.csproj
```

## Attachments Storage

Photos captured via webcam (`CameraCaptureWindow`) or selected via file browse, along with customer/nominee proof documents, are copied into `<AppBaseDirectory>\Attachments\Customers` and `<AppBaseDirectory>\Attachments\Nominees` by `AttachmentStorageService`. Image attachments open in `DocumentPreviewWindow`, and other document types open via the OS default viewer.
