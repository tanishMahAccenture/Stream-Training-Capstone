# IT Service Desk frontend

React + Vite frontend for the capstone, using Axios, React Router, and Bootstrap. It connects to the existing .NET API and includes employee/admin screens and light/dark themes with purple accents.

## Run on a new machine

1. Install Node.js 24 (the version used for verification) and the .NET prerequisites listed in the root README.
2. Set up the database and start the backend using [the root README](../README.md). Keep that terminal or Visual Studio session running.
3. Open `https://localhost:7224/swagger` once to check that the API is available. If needed, trust the local certificate with `dotnet dev-certs https --trust`.
4. In a second terminal, run from the repository root:

   ```powershell
   cd frontend
   npm.cmd ci
   npm.cmd run dev
   ```

5. Open **http://localhost:5173** and log in:

   | Username | Password | Role |
   | --- | --- | --- |
   | `admin` | `AdminPass123!` | Admin |
   | `employee1` | `EmployeePass123!` | User |
   | `employee2` | `EmployeePass123!` | User |

On macOS/Linux, use `npm` in place of `npm.cmd`. On Windows, `npm.cmd` avoids PowerShell script-execution policy errors.

Both the frontend and API must be running. Use `localhost`, rather than `127.0.0.1`, for the frontend address so it matches the API's configured CORS origin. Port 5173 is fixed; stop any other application using that port before starting this one.

No additional account configuration, frontend secrets, or environment files are required for the local demo.

## How the code works

| Folder/file | Responsibility |
| --- | --- |
| `src/App.jsx` | Declares the pages and employee/admin route guards |
| `src/pages` | Login, dashboard, creation, details, deletion, reopening, and admin search |
| `src/components` | Shared layout, request table, forms, feedback, and summary display |
| `src/api/client.js` | API address, bearer-token attachment, and error messages |
| `src/api/serviceDeskApi.js` | A named function for each backend operation |
| `src/context` | Authentication and light/dark theme state |
| `src/hooks/useRequest.js` | Loads one request for the detail and action screens |
| `src/index.css` | Theme colors, purple styling, and responsive layouts |

For example, follow `NewRequestPage.handleSave`, `createRequest` in `serviceDeskApi.js`, and the backend's `CreateNewSerRequest` endpoint to understand how saving works.

The API address is a normal constant in `src/api/client.js`:

```js
export const apiBaseUrl = 'https://localhost:7224/api/ITSRPAPI'
```

Edit it if your API address changes. If the frontend origin changes, update `Cors:AllowedOrigins` in the backend JSON too.

## Login and themes

- The login response provides the token, user role, and expiration time. The frontend keeps them in `sessionStorage` for the current tab. Passwords are not saved.
- Refreshing the page keeps a valid session. Logout, token expiry, or a protected API response of `401` returns the user to login.
- Frontend route guards help navigation; the backend still enforces actual permissions and request ownership.
- The Light/Dark toggle is on login and the workspace header. The first visit follows the device preference; choosing a theme saves it in `localStorage`.
- Theme preference survives refresh, logout, and browser restart. Switching themes preserves form input and loaded data.
- Bootstrap handles its built-in color modes through `data-bs-theme`; custom CSS variables apply the same theme to application panels and navigation.

## Workflows

Employees see only their requests, can filter by status, raise a new request, view its details, delete it after confirmation, and re-open a closed request with a required justification.

Assessment captions are preserved, including `EmailId` on login; enter an existing username such as `employee1` in that field. Request screens display `New` for status `1` and `Closed` for status `2`. The API continues to call status `1` `Open`, and counts and AI summaries retain `Open Requests`.

Administrators see all requests, can filter by status, search by exact case-sensitive username, close open requests, and generate summaries on the home screen. Counts always come from loaded request data.

AI summaries are optional until Foundry is configured. The UI displays a friendly unavailable message without blocking the other workflows. Live Azure configuration is described in the root README. The application does not include fake production summaries.

## Build and preview

```powershell
npm.cmd run build
npm.cmd run preview
```

Stop the development server before previewing because both use port 5173. Preview needs the backend running too. The build output is `dist`; it is ignored by Git.

For a future static deployment, the host must serve `index.html` for client-side routes such as `/requests/new`. Hosting and Azure DevOps deployment remain later phases.

## Verification

The production build passes. Browser checks used the installed Chrome browser and an isolated copy of the local database, with no new testing libraries.

Verified: employee/admin login, required-field validation, real create/close/reopen/delete workflows, exact username search, no-match results, role/ownership restrictions, missing records, connection-error retry, session restoration/expiry, mobile navigation, and light/dark themes. Theme switching preserves unsaved input.

The real API's unconfigured-Azure response was checked. Successful narrative rendering and `502`/`504` summary errors were exercised with browser-only test responses; live Azure verification is still pending. These test responses are not part of the frontend application.

Manual checks on another machine:

1. Log in as an employee, create a request, and check its generated ID.
2. Try the other theme while filling in a form; confirm your input stays present.
3. Log in as Admin, search for that employee, and close the request.
4. Log back in as its owner, re-open it with justification, then delete it.
5. Verify employee2 cannot view employee1's request and employees cannot open admin routes.
6. Check narrow/mobile layouts, keyboard focus, theme persistence, and logout.

## Troubleshooting

| Problem | What to check |
| --- | --- |
| Cannot connect | Start the API and open its HTTPS Swagger URL to resolve any certificate prompt |
| Port 5173 is busy | Stop the other server using that port |
| CORS error | Use `http://localhost:5173` and check the backend's allowed origins |
| Login fails | Check the account/password and that the backend is running in Development |
| Session expired | Log in again; access tokens last 60 minutes by default |
| AI summary unavailable | Configure the Foundry project/Agent in backend JSON when ready |
