# IT Service Desk Management

A beginner-friendly capstone project with a React frontend, .NET 8 Web API, EF Core 9.0.9, SQLite, and JWT authentication.

Employees can raise, view, reopen, and delete their own requests. Administrators can view all requests, search by employee, close requests, and generate Azure AI summaries. The React frontend includes employee/admin screens and a purple design with light and dark themes.

## Run on a new machine

Install the **.NET 8 SDK**. Open the project in VS Code, or open `ServiceHelpDesk.sln` in Visual Studio. Run these commands in a terminal from the repository root:

```powershell
dotnet restore ServiceHelpDesk.sln
dotnet tool restore
dotnet ef database update --project backend/DataAccess --startup-project backend --context HelpDeskDbContext
dotnet run --project backend --launch-profile https
```

The migration command is the one-time database setup. It creates `backend/Database/helpdesk.db` and the required tables. Apply the included migrations on each new machine; do not create another `InitialCreate` migration. You can safely repeat the update command after pulling changes.

The JWT settings are already provided in `backend/appsettings.json` and `backend/appsettings.Development.json`. No separate secrets file, key generation, or manual account configuration is needed for the local demo. The first Development startup automatically creates the demo accounts below. SQLite is supplied by NuGet, so you do not need to install a database server.

Open **https://localhost:7224/swagger**. If the browser reports a certificate problem, run this once and try again:

```powershell
dotnet dev-certs https --trust
```

For the Visual Studio menus and migration command, see [the Visual Studio handoff](docs/VISUAL_STUDIO_HANDOFF.md).

### Start the frontend

Keep the API running. Install Node.js 24, then open a second terminal from the repository root:

```powershell
cd frontend
npm.cmd ci
npm.cmd run dev
```

Open **http://localhost:5173** and use a demo account below. Both applications must stay running. The frontend uses Axios, React Router, and Bootstrap. No additional account setup or environment files are required.

The Light/Dark toggle appears on login and in the workspace. Theme preference is saved between visits; login stays in the current tab. See [the frontend README](frontend/README.md) for its code structure, build commands, and troubleshooting.

### Demo accounts

| Username | Password | Role |
| --- | --- | --- |
| `admin` | `AdminPass123!` | Admin |
| `employee1` | `EmployeePass123!` | User |
| `employee2` | `EmployeePass123!` | User |

These are local Development accounts, created by `DatabaseInitializer.cs`. Passwords are hashed before being stored. Restarting the API keeps existing accounts, passwords, roles, and requests.

The included signing key and accounts are for the local capstone demo. A deployment needs its own signing key and accounts; non-Development startup does not create demo users.

### Log in with Swagger

1. Open `POST /api/ITSRPAPI/Authenticate`, select **Try it out**, and send:

   ```json
   {
     "userName": "employee1",
     "password": "EmployeePass123!"
   }
   ```

2. Copy `accessToken` from the response.
3. Select **Authorize** and paste only the token. Swagger adds `Bearer` automatically.
4. Try the employee operations. To use administrator operations, log in as `admin` and replace the token in **Authorize**.

The token expires after 60 minutes; log in again when needed. Outside Swagger, send `Authorization: Bearer <accessToken>`. [backend/backend.http](backend/backend.http) contains example requests.

## Understand the code

The project follows the layers required by the assessment. Both class library projects are inside `backend`:

| Project | What it does |
| --- | --- |
| `backend` | Controllers receive HTTP requests and return responses |
| `backend/Services` | Checks login credentials and applies request rules |
| `backend/DataAccess` | Reads and writes SQLite data using EF Core |
| `backend/tests/HelpDesk.Api.Tests` | Checks that the API works correctly |

Follow a new request through these three methods:

1. `ITSRPAPIController.Post` receives the description, details, and justification.
2. `RequestService.CreateAsync` assigns the logged-in employee, current UTC time, and Open status.
3. `Repository.RaiseRequestAsync` saves the request using `HelpDeskDbContext`.

Entities describe the database tables. DTOs describe the input and output of an endpoint. Data Annotations such as `[Required]` and `[StringLength]` validate input. `async` and `await` let database and Azure operations finish without blocking the request thread.

`Program.cs` connects the classes and sets up JWT, CORS, and Swagger. `ExceptionHandlingMiddleware` uses `try/catch` to turn errors into consistent HTTP responses. Azure-specific code is kept in the `Summaries` folder.

### Configuration

Edit JSON files directly, then restart the API:

| File | Settings |
| --- | --- |
| `backend/appsettings.json` | Database path, JWT issuer/audience/lifetime, frontend origin, and Azure settings |
| `backend/appsettings.Development.json` | Included local-demo JWT signing key |

The `https` launch profile selects Development automatically. Database paths are relative to the API project, so the repository can be moved to another machine. Generated databases are ignored by Git; use migrations to create a fresh database there.

## API reference

Every route starts with `/api/ITSRPAPI`. Login is anonymous; the other operations require a JWT.

| Verb | Action | Who can use it |
| --- | --- | --- |
| POST | `Authenticate` | Existing users |
| GET | `GetAllRequest` | Admin |
| GET | `GetRequestByuserName?userName=employee1` | Same employee or Admin |
| POST | `CreateNewSerRequest` | User |
| GET | `GetRequestById?reqId=1` | Owner or Admin |
| POST | `reopen` | Employee who owns the request |
| GET | `GetUser?userName=employee1` | Same user or Admin |
| POST | `CloseRequest?id=1` | Admin |
| DELETE | `Delete?id=1` | Employee who owns the request |
| GET | `GetSummary?userName=employee1` | Admin |

Create a request with:

```json
{
  "description": "Network access",
  "details": "Cannot connect to the office network.",
  "justification": "Need access to complete work."
}
```

All three fields are required. Description and justification allow 50 characters; details allow 100. The server assigns the ID, owner, creation time, and status.

After an administrator closes a request, its employee can reopen it with:

```json
{
  "requestId": 1,
  "justification": "Still unable to connect."
}
```

Status IDs are `1 = Open` and `2 = Closed`. Only justification and status change when reopening. An empty administrator request list returns `404`, as the assessment specifies; an empty username search returns `[]` with `200`.

Errors use Problem Details JSON: `400` for invalid input, `401` for failed login or an invalid token, `403` for forbidden access, `404` for missing records, and `409` for conflicting status changes. Password hashes are never returned.

The assessment's action names are preserved. As agreed, login and closing use POST and deletion uses DELETE. SQLite username searches use LINQ instead of stored procedures.

## Optional: Azure AI summaries

Core request workflows work without Azure. A summary for an employee with requests returns `503` until Azure is configured. An existing employee with no requests receives a zero-count summary without an Azure call.

1. Follow the assessment guide to create a Foundry project, deploy `gpt-4o`, and create a persistent Agent compatible with `Azure.AI.Agents.Persistent`.
2. Ask the Agent to summarize service requests and return JSON with `commonIssues` (string array), `overallSummary` (nonempty string), and `recommendedNextActions` (string array). It does not need tools; the API also supplies these instructions.
3. Edit the existing `AzureAi` section in `backend/appsettings.json`:

   ```json
   "AzureAi": {
     "ProjectEndpoint": "https://<resource>.services.ai.azure.com/api/projects/<project>",
     "AgentId": "<your-agent-id>"
   }
   ```

4. Sign in to Azure in Visual Studio with an account permitted to use the Foundry project. Alternatively, use Azure CLI's `az login`. The SDK's `DefaultAzureCredential` uses that sign-in.
5. Restart the API, create some employee requests, log in as Admin, and call `GetSummary` for that employee.

The response contains total, open, and closed counts, common issues, an overall summary, and recommended next actions. Counts come from the database; the Agent supplies the narrative. Timeouts return `504`; failed calls or invalid Agent output return `502`. Live Azure verification remains pending until a project and Agent are available.

## Optional: build and test

```powershell
dotnet build ServiceHelpDesk.sln --no-restore
dotnet test ServiceHelpDesk.sln --no-restore
```

The 62 tests cover login, JWT validation, demo startup, permissions, ownership, request workflows, validation, migrations, concurrent changes, CORS, and AI success/failure responses. Tests use temporary databases and a fake AI provider; no running API or Azure account is needed.

For a manual check: create a request as an employee, close it as Admin, reopen it as the employee with justification, and then delete it. Also check that an employee cannot access another employee's requests.

Python is only needed if you want to read the instruction PDFs programmatically. Recreate the optional environment on each machine:

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

## Common setup problems

| Problem | Solution |
| --- | --- |
| `dotnet-ef` is unavailable | Run `dotnet tool restore` from the repository root |
| Database setup is incomplete | Run the migration command from the first section |
| Demo settings/accounts are missing | Select the `https` launch profile, which uses Development |
| Existing demo account will not log in | Initialization preserves an existing account's original password and role |
| HTTPS certificate problem | Run `dotnet dev-certs https --trust` |
| An endpoint returns `401` | Log in again and supply the new token |
| An endpoint returns `403` | Check the account's role and the request's owner |
| AI returns `503` | Fill in the Azure settings, then restart |

The frontend production build and browser workflow checks pass. Live Azure verification and Azure DevOps deployment remain later project phases.
