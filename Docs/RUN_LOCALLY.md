# Run CoffeeXP MIS Locally (Step by Step)

## 1. Prerequisites

- **.NET 8 SDK**  
  - Check: `dotnet --version` (should be 8.x).  
  - Install: https://dotnet.microsoft.com/download/dotnet/8.0

- **SQL Server** (local or accessible)  
  - Local: SQL Server Express or Developer (e.g. `.\SQLEXPRESS` or `localhost`).  
  - The app uses a database named `CoffeeXP`.

---

## 2. Set the database connection

Open `appsettings.json` and set `ConnectionStrings:DefaultConnection` to your SQL Server:

- **Local SQL Server Express (Windows):**
  ```json
  "DefaultConnection": "Data Source=YOUR_PC_NAME\\SQLEXPRESS;Initial Catalog=CoffeeXP;Integrated Security=True;Trust Server Certificate=True"
  ```
  Replace `YOUR_PC_NAME` with your machine name (e.g. `RAMSLP`), or use `localhost` / `(localdb)\\MSSQLLocalDB` if you use LocalDB.

- **SQL Server with username/password:**
  ```json
  "DefaultConnection": "Server=localhost;Database=CoffeeXP;User Id=sa;Password=YourPassword;Trust Server Certificate=True"
  ```

Save the file.

---

## 3. Restore and build

In a terminal, from the solution/project folder (e.g. `CoffeeXP_MIS`):

```bash
cd c:\Users\USER\source\repos\CoffeeXP_MIS
dotnet restore
dotnet build
```

Fix any build errors before continuing.

---

## 4. Apply database migrations

Create/update the database schema:

```bash
dotnet ef database update
```

This creates the `CoffeeXP` database (if it doesn’t exist) and applies all migrations (tables, indexes). On first run, the app also seeds default businesses, plans, and a Super Admin user (in Development).

---

## 5. (Optional) PayMongo for billing

To test subscription payments locally:

- In `appsettings.Development.json`, set:
  - `PayMongo:SecretKey` = your **test** secret key (`sk_test_...`).
  - `PayMongo:WebhookSecret` = your webhook signing secret (after you create a webhook in PayMongo).

You can run the app without these; the rest of the app works, but checkout will show a “PayMongo not configured” message.

---

## 6. Run the app

```bash
dotnet run
```

You should see something like:

- `Now listening on: http://localhost:5000` (or https port)

Open a browser and go to:

- **HTTP:** http://localhost:5000  
- **HTTPS:** https://localhost:5001 (if the template uses HTTPS)

---

## 7. Log in (first time)

- The app seeds a **Super Admin** user only in **Development**.
- Check `Program.cs` for the seeded email/password (e.g. search for `SeedIdentityDataAsync` or “SuperAdmin” / “admin@gmail.com”).
- Log in with that account, then:
  - Create businesses and assign Company Admins (Super Admin).
  - Or log in as a Company Admin and use Billing/Dashboard.

---

## 8. (Optional) Test PayMongo webhooks locally

PayMongo cannot call `http://localhost`. To test webhooks:

1. Install **ngrok**: https://ngrok.com/download  
2. In a second terminal: `ngrok http 5000` (or the port your app uses).  
3. Copy the **https** URL (e.g. `https://abc123.ngrok.io`).  
4. In PayMongo → Webhooks, add endpoint: `https://abc123.ngrok.io/api/paymongo/webhook`.  
5. Copy the webhook signing secret into `PayMongo:WebhookSecret` in `appsettings.Development.json` (or User Secrets).

---

## Quick checklist

| Step | Command / action |
|------|-------------------|
| 1 | Install .NET 8 SDK and SQL Server |
| 2 | Set `DefaultConnection` in `appsettings.json` |
| 3 | `dotnet restore` then `dotnet build` |
| 4 | `dotnet ef database update` |
| 5 | (Optional) Set PayMongo keys in `appsettings.Development.json` |
| 6 | `dotnet run` → open http://localhost:5000 (or shown URL) |
| 7 | Log in with seeded Super Admin account |
| 8 | (Optional) Use ngrok + webhook URL for PayMongo |

If something fails, check: (1) SQL Server is running, (2) connection string matches your server/instance, (3) port 5000/5001 is not in use by another app.
