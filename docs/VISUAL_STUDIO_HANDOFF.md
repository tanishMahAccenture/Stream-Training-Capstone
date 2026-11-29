# Visual Studio handoff

Use the root [README](../README.md) for the complete fresh-machine setup. The local demo already includes its JWT settings and three login accounts.

## Configuration is already included

Use the project's JSON files directly:

- [appsettings.json](../backend/appsettings.json) contains the database, JWT issuer/audience, frontend origin, and Azure settings.
- [appsettings.Development.json](../backend/appsettings.Development.json) contains the local-demo JWT signing key.
- The first Development startup creates `admin`, `employee1`, and `employee2` automatically. Their passwords are listed in the README.

No separate secrets file, key-generation command, or manual account configuration is required. The complete local setup is: restore packages, apply the migration, select `https`, and run.

## Run in Visual Studio

1. Install Visual Studio with **ASP.NET and web development** and support for .NET 8.
2. Open `ServiceHelpDesk.sln`.
3. Right-click the solution and select **Restore NuGet Packages**. Package names and versions are already in the project files.
4. Right-click `backend` and select **Set as Startup Project**.
5. Open **Tools > NuGet Package Manager > Package Manager Console**. Select `DataAccess` as the Default project and run:

   ```powershell
   Update-Database -Project DataAccess -StartupProject backend -Context HelpDeskDbContext
   ```

6. Select the `https` launch profile and press `F5` or `Ctrl+F5`.
7. Open **https://localhost:7224/swagger**. Log in with a demo account from the README, copy `accessToken`, and paste it into **Authorize**.

Apply the included migration on every fresh machine. Do not run `Add-Migration InitialCreate`; that migration already exists. The SQLite engine comes through NuGet, so a SQLite extension is only needed if you want a database browser.

If HTTPS trust is missing, run `dotnet dev-certs https --trust` in a terminal and accept the prompt.

## Run the frontend alongside the API

Keep the API running in Visual Studio. Open a second terminal in the repository root, then run:

```powershell
cd frontend
npm.cmd ci
npm.cmd run dev
```

Open **http://localhost:5173** to use the application. Node.js 24 was used for verification. The frontend is a Vite project and runs separately from the Visual Studio startup project.

Use the demo accounts in the root README. The theme toggle is available before and after login. Its preference is stored separately from the current-tab login session. See [frontend setup](../frontend/README.md) for details.

## Where to make changes

- The `DataAccess` and `Services` class library projects live under `backend/DataAccess` and `backend/Services`.
- Edit `backend/appsettings.json` for normal settings and the Azure project endpoint/Agent ID.
- The local demo key is in `backend/appsettings.Development.json`.
- `DatabaseInitializer.cs` creates missing demo accounts only when Development is selected. It hashes their passwords and preserves existing accounts on restart.
- For an intentional future schema change, create a new migration with a descriptive name and commit the generated files. Routine setup only applies migrations that already exist.

The included key and accounts are intended for the local Development capstone demo.

## Verify the result

Open **Test > Test Explorer** and run all tests. Tests create their own databases and do not require the API to be running.

The test project is under `backend/tests/HelpDesk.Api.Tests`; the solution keeps it in the **tests** group. The API excludes that folder from its own build and publish output.

| Check | Status |
| --- | --- |
| Simplified backend build and integration tests | Passed: 62 tests |
| Backend Release build and publish | Passed |
| Frontend production build | Passed |
| Frontend employee/admin browser workflows and mobile layouts | Passed with an isolated database |
| Theme persistence and session behavior | Passed in browser checks |
| Summary narrative and error rendering | Passed with browser-only test responses; live Azure remains pending |
| Fresh Development startup with included JSON key and three demo accounts | Passed in tests |
| Running API with JSON-only settings, all demo logins, request lifecycle, and restart persistence | Passed against a fresh isolated database |
| Restart preserves existing passwords and roles | Passed in tests |
| Non-Development creates no demo users and requires a configured key | Passed in tests |
| Committed migrations and request/authorization behavior | Passed in tests |
| Visual Studio GUI and certificate trust on the destination machine | Perform on that machine |
| Live Azure Agent summary | Pending Foundry configuration |

## Later project phases

- **Azure AI:** Create the Foundry project and persistent Agent from the assessment guide, enter their details in JSON, sign in with a permitted Azure account, and verify a live summary. The README has the steps.
- **Azure DevOps:** Follow the supplied guide for the organization, Agile work items, service connections, agent pool, and build/test/deployment pipeline.
