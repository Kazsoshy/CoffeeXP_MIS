# CoffeeXP MIS — Deployment

## Production checklist

### 1. Connection string

- **Do not** commit production connection strings to source control.
- Use **User Secrets** (dev), **Environment variables**, or **Azure Key Vault** (or your host’s secret store) in production.
- Example (env var): set `ConnectionStrings__DefaultConnection` to your SQL Server connection string.

### 2. Environment

- Set `ASPNETCORE_ENVIRONMENT=Production` on the server.
- In Production:
  - **No default SuperAdmin user** is seeded.
  - Create the first SuperAdmin manually (e.g. via a one-off script or by temporarily enabling a secure “bootstrap” path), then disable it.

### 3. HTTPS

- Run the app behind HTTPS (reverse proxy or Kestrel with cert).
- The template enables `UseHttpsRedirection()` and `UseHsts()` in non-Development.

### 4. Database

- Run migrations on the production database:
  ```bash
  dotnet ef database update
  ```
- Ensure the SQL Server user has rights to create/update the schema and to read/write data.

### 5. First SuperAdmin in production

- **Option A:** Run the app once in **Development** against the production DB (e.g. from a secure machine), log in as the seeded SuperAdmin, create a real SuperAdmin user, then switch the app back to Production and remove or change the dev SuperAdmin.
- **Option B:** Add a one-time “bootstrap” API or page (e.g. only when no user has the SuperAdmin role) to create the first SuperAdmin; secure it (e.g. secret key or run from a secure context) and remove or disable it after use.
- **Option C:** Use SQL to insert the first user and assign the SuperAdmin role (Identity tables: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`). You must hash the password with the same Identity password hasher the app uses.

### 6. Publish

- Publish the app (e.g. `dotnet publish -c Release`) and deploy the output to your host (IIS, Azure App Service, Linux server, etc.).
- Ensure the process has read access to the published folder and, if used, to certificate files.

### 7. Charts and DataTables

- Chart.js and DataTables are loaded from CDN (see `_Layout.cshtml`). The app works offline only if those CDN resources are cached or you switch to local copies.

### 8. Audit and logs

- Check that **Audit_Logs** and application logs are stored in a way suitable for production (retention, access control). Configure logging (e.g. `appsettings.Production.json`, host provider) as needed.

---

**Summary:** Set production connection string and environment, run migrations, create the first SuperAdmin securely, deploy over HTTPS, and avoid committing secrets.
