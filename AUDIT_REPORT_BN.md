# Poshu Biniyog — Static Audit Report

## Reviewed source inventory

- 3 projects: API, Model, Web
- 11 Entity Framework model classes
- 13 API controllers (including the new UploadsController)
- 38 Razor page routes; duplicate route scan found none
- 47 Razor components/layouts/pages
- JSON configuration and `.csproj` XML parse checks passed
- Frontend API path references were cross-checked against controller route groups

## Corrections included in this package

1. Fixed the death-investigation UI validation: a pending report has zero outstanding balance before review, so the UI no longer incorrectly blocks the Administrator from entering a positive negligence loss amount. The API remains responsible for checking the amount against documented purchase and approved care costs.
2. Added a device image upload component for animal photos, expense receipts, health reports and death evidence.
3. Added API upload validation for 5 MB maximum size and JPG/PNG/WEBP file signatures.
4. Uploaded images are stored outside `wwwroot` in `PoshuBiniyog.Api/App_Data/uploads`, not as public static files.
5. Added an authenticated Web-to-API media proxy. The API checks whether the requested image path belongs to a record visible under the current user's EF query filter.
6. Added an Investor self-service refund request endpoint and page; Administrator approval/rejection/processing remains separate.
7. Fixed the manually completed investment lifecycle so an animal still marked `Invested` becomes `Available` for a future rearing cycle. Sold and deceased animals are not reset.
8. Moved complex expense/sales/health/death summary LINQ calculations out of Razor markup into computed properties to prevent iterator-object rendering problems.
9. Updated Health Details to render its uploaded report image through the authenticated media route.
10. Detailed Blazor circuit errors are enabled only in Development. Authentication cookies use SecurePolicy.Always outside Development.
11. Kept the specified SQL Server connection and disabled automatic migration/database initialization.

## Existing database protection

Configured target:

- SQL Server: `\\.\\SQLEXPRESS` (connection string uses `.` + `\\SQLEXPRESS`)
- Database: `PoshuBiniyogDB`
- Authentication: Windows Integrated Security
- `InitializeDatabase`: `false`
- `PromptForAdmin`: `false`

No database reset, automatic migration, table drop, or new database creation was added. No EF model property was added for image uploads; existing image-path columns are reused.

## Items that still require local verification

1. This environment does not contain the .NET SDK or the user's SQL Server instance. A real `dotnet build`, Visual Studio run, and SSMS connection test could not be performed here.
2. The existing `PoshuBiniyogDB` schema and `__EFMigrationsHistory` must be compared locally before any migration is considered. Do not run `Update-Database` or `Migrate()` blindly.
3. The initial migration/model snapshot has no unique index on `Users.Email`. Registration checks for duplicate email in application code, but concurrent registration can still race. Adding a database unique index requires checking existing duplicate rows and planning a safe schema update; it was not forced into the existing database.
4. Google OAuth is intentionally not implemented. Follow `GOOGLE_AUTH_SETUP_BN.md` after the callback routes are integrated in a later step. Do not invent redirect URIs before that integration.
5. Image files are stored on the API server's filesystem. Back up `PoshuBiniyog.Api/App_Data/uploads` together with SQL Server. On deployment, ensure the API process has write permission to `App_Data`.
6. Replacing/removing an image updates the record path but does not yet run a background orphan-file cleanup job. Old unreferenced files may remain until manually cleaned.
7. Payments are recorded as submissions and Administrator verification; no external bank/mobile-money payment gateway is integrated.

## Local validation checklist

1. Open `PoshuBiniyog.slnx` in Visual Studio.
2. Use the included `New Profile` solution launch profile to start API and Web together.
3. Confirm API health at `http://localhost:5181/ready`.
4. Confirm Web at `https://localhost:7190/` or `http://localhost:5182/`.
5. Build all three projects in Visual Studio.
6. Sign in with an existing Administrator account; verify existing accounts and data are still present.
7. Test an animal image upload, then test private receipt/health/death image viewing with the correct roles.
8. Test Investor refund request and Administrator processing.
9. Test Natural Death and Negligence review separately.
