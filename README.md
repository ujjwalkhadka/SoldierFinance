# Soldier Financial Management System

A .NET 10 starter solution for maintaining one current monthly financial record per soldier. Each record stores a unique nine-digit service number, full name, rank, monthly pay, and deductions. Net monthly pay is calculated as pay minus deductions. Use a single currency for all records.

| Project | Role |
| --- | --- |
| SoldierFinance.Desktop | WPF window with a record grid, editor, validation, and delete confirmation |
| SoldierFinance.Api | ASP.NET Core REST API and EF Core SQL Server persistence |
| SoldierFinance.Shared | Shared request and response models with financial validation |

## Run in Visual Studio

1. Extract the ZIP to a writable folder. Install Visual Studio 2026 with the **.NET desktop development** and **ASP.NET and web development** workloads and the .NET 10 SDK. Have a SQL Server instance available. This copy is configured for the named instance `UJJWAL\MSSQLSERVER01`.
2. Open `SoldierFinance.sln` and build the solution. NuGet restores EF Core SQL Server and Open XML SDK.
3. Right-click `SoldierFinance.Api` and choose **Debug > Start New Instance**. Wait for `Now listening on: http://localhost:5186`. The first startup creates a new database or adds the nullable payroll profile column to the original schema. The Windows account needs permission to create or alter the table for the first upgrade.
4. Right-click `SoldierFinance.Desktop` and choose **Debug > Start New Instance**. Sign in with the local demo account **Soldier** / **Password**. Use **New** and **Save** to create a record, or select an existing record for editing.

You can also use two terminals opened in the solution folder. Run the API command first and wait for its listening message.

```powershell
dotnet run --project SoldierFinance.Api
```

```powershell
dotnet run --project SoldierFinance.Desktop
```

## Configure SQL Server

Edit `ConnectionStrings:SoldierFinance` in `SoldierFinance.Api/appsettings.json`. The default uses Windows authentication and the SQL Server instance `UJJWAL\MSSQLSERVER01`. This is an example for a local SQL Server Express service. The double backslash is required in JSON.

```json
"ConnectionStrings": {
  "SoldierFinance": "Server=.\\SQLEXPRESS;Database=SoldierFinanceDemo;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Restart the API after editing. When running from PowerShell, you can supply a connection string through the `ConnectionStrings__SoldierFinance` environment variable before starting the API. Use this override for connection strings containing credentials and keep them out of the project files. `TrustServerCertificate=True` is intended for local development.

The default database name is `SoldierFinanceDemo`. Use a fresh, dedicated database name and an account with permission to create the database and tables, or have an administrator provision a dedicated empty database and grant table creation and CRUD permissions. The API uses EF Core `EnsureCreatedAsync` for first-time schema creation. A targeted startup upgrade adds the payroll profile column to an existing original Soldiers table. It preserves existing rows, IDs, and amounts.

## Reuse the original database

This version expects the original `dbo.Soldiers` schema with `Id int IDENTITY` as its primary key and a unique `ServiceNumber nvarchar(30)` column. It can read existing rows in that schema. A legacy value such as `SAMPLE-001` can be changed to a nine-digit value the next time the row is edited. Only fictitious service numbers should be used in this local demo.

If you previously ran a reset that made `ServiceNumber` the primary key and removed `Id`, use a new database name in the connection string to start fresh, or migrate that schema before pointing this version at those records.

## Configure the API URL

Set `Urls` in `SoldierFinance.Api/appsettings.json` and `ApiBaseUrl` in `SoldierFinance.Desktop/appsettings.json` to the same loopback address and port. Rebuild the desktop project after changing its source settings file so Visual Studio copies it to the output. Restart both projects. For a port conflict, choose another port in both files.

## Try the CRUD workflow

1. Create a fictitious record with service number `123456789`, name `Alex Sample`, rank `Sergeant`, monthly pay `2500.00`, and deductions `300.00`. The grid should show net pay of `2200.00`.
2. Select the row, change deductions to `325.00`, and click **Save**. Refresh or restart to confirm the change persists.
3. Select the row and click **Delete**. Confirm the deletion, then refresh to confirm the row is gone.

| Method | Endpoint | Result |
| --- | --- | --- |
| GET | /api/soldiers | List records |
| GET | /api/soldiers/{id} | Fetch a record |
| POST | /api/soldiers | Create a record |
| PUT | /api/soldiers/{id} | Replace editable fields |
| DELETE | /api/soldiers/{id} | Delete a record |

The route uses the generated integer ID. The web and WPF tables show the generated ID and the service number. POST and PUT accept the JSON fields `serviceNumber`, `fullName`, `rank`, `monthlyPay`, and `monthlyDeductions`. Send `serviceNumber` as a JSON string containing exactly nine digits so leading zeros are preserved. Invalid data returns HTTP 400, a missing record returns HTTP 404, and a duplicate service number returns HTTP 409.

Use fictitious records in local development. The API runs on loopback by default and has no application-level sign-in. Real personnel or payroll data requires an authenticated, authorized deployment.

## View records in a browser

With the API running, open http://localhost:5186/ to view the searchable, sortable table.
Filter by rank, click column headers to sort, and use Refresh to pick up changes made in WPF.
The JSON response remains available at http://localhost:5186/api/soldiers.

## Pay grade

The API calculates `payGrade` from the saved rank using the [U.S. Army rank table](https://www.army.mil/ranks/).
Both record grids display it automatically. Edit the rank to update the grade. No SQL schema update is required.
Plain `Private` displays both possible grades. Use `PV1` or `PV2` for a specific grade.
An unrecognized rank displays a dash. For a saved payroll profile, pay grade selects the basic pay and BAH rates.

## Payroll and sample data

- Select a soldier and open **Payroll details**. Personal details include unit, duty station, years of service, dependents and government quarters. Open the other tabs for entitlements, deductions and the pay summary.
- For a record that has no profile, enter the inputs and choose **Calculate**. **Use these details** stages the inputs and totals in WPF. **Save** stores them through the API. **Cancel edits** restores the selected saved record. Existing records can continue using manually entered monthly pay and deductions until a profile is saved.
- The shared calculator uses the exact 2026 BAH and basic pay tables from the uploaded project, including all eight stations and the previous enlisted BAS value. An unlisted station requires manual BAH unless government quarters or OHA suppress BAH. The basic pay table covers E-2 through E-8 and 0–18 years, with E-8 requiring more than eight years. Unsupported grades can still use manually entered totals.
- **Load 50 samples** imports the previous project's fictitious records using nine-digit service numbers and skips existing numbers. Use **Save Excel** to export the full list and its payroll breakdown to a 26-column workbook. **Sign out** returns to the desktop demo login.
- Click a soldier's name in the browser to read the saved breakdown. The API includes optional `payrollProfile` inputs and a calculated `payroll` object. For profile-based records, the API sets the stored pay and deductions from the calculation.

The copied rates and deduction rules are for a 2026 classroom estimate. The desktop sign-in is the previous project's demo gate. Use fictitious data with this local API and browser page.
