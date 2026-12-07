# ExpenseTracker

A full-stack expense tracker built with **ASP.NET Core Web API**, **ASP.NET Core Identity** (cookie authentication) and **EF Core with SQLite**, plus a small vanilla JavaScript front end, Swagger documentation and an xUnit test suite.

Users register, sign in and manage their own expenses. Users in the `Admin` role also see every expense in the system and a page listing all accounts.

**Live demo:** https://atef-expensetracker.runasp.net
**Swagger:** https://atef-expensetracker.runasp.net/swagger

The demo runs on a free hosting tier: shared servers, 256 MB RAM, a free `*.runasp.net` subdomain and no uptime guarantee. In a check after about 26 minutes with no traffic the first request still answered in roughly 0.6 s.

---

## Screenshots

| Sign in | My expenses (admin view) |
| --- | --- |
| ![Sign in](docs/01-login.png) | ![Expenses](docs/02-expenses.png) |

| Admin: all users | Swagger UI |
| --- | --- |
| ![Users](docs/03-admin-users.png) | ![Swagger](docs/04-swagger.png) |

The deployed application:

![Live demo](docs/05-live-demo.png)

---

## Features

- **Cookie authentication** with ASP.NET Core Identity: register, sign in, sign out, and an `Admin` role. No JWT.
- **Per-user data.** An expense belongs to the user who created it. A normal user can only read, update and delete their own rows; an admin can reach every row.
- **EF Core with SQLite** and a real migration in `Data/Migrations`. The database is created or updated at startup.
- **Vanilla front end** in `wwwroot`: plain HTML, CSS and `fetch` calls. No framework, no npm, no build step. Pages for sign in, registration, my expenses (list, add, edit, delete) and an admin page with all users.
- **Swagger UI** at `/swagger`, generated from the controllers and DTOs.
- **Seed data** on first run: an admin account, a demo account, four categories and six sample expenses.
- **xUnit tests** that boot the real application with `WebApplicationFactory` and drive it over HTTP.

## Tech stack

| Piece | Choice |
| --- | --- |
| Framework | ASP.NET Core Web API with controllers, .NET 10 (LTS) |
| Authentication | ASP.NET Core Identity, application cookie |
| Data access | EF Core 10, SQLite provider, migrations |
| API documentation | Swashbuckle (Swagger UI) |
| Tests | xUnit + `Microsoft.AspNetCore.Mvc.Testing` |
| Front end | HTML, CSS, JavaScript (`fetch`), no dependencies |

No paid services, no Docker, and no extra architectural layers. The request flow is deliberately short: `Controller` → `Service` → `DbContext`.

## Getting started

Requirements: the [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` should print `10.x`).

```bash
# 1. Restore packages
dotnet restore

# 2. Create the SQLite database from the included migration
#    (optional, the application also applies migrations at startup)
cd ExpenseTracker.Api
dotnet ef database update
cd ..

# 3. Build and run
dotnet build
dotnet run --project ExpenseTracker.Api
```

The application listens on **http://localhost:5080** (see `ExpenseTracker.Api/Properties/launchSettings.json`).

| URL | Page |
| --- | --- |
| http://localhost:5080/ | Redirects to sign in or to your expenses |
| http://localhost:5080/login.html | Sign in |
| http://localhost:5080/register.html | Create an account |
| http://localhost:5080/expenses.html | My expenses (list, add, edit, delete) |
| http://localhost:5080/admin.html | All users (admin only) |
| http://localhost:5080/swagger | Swagger UI |

The database file `ExpenseTracker.Api/expensetracker.db` is created on first run and is ignored by git. Delete it to start again with fresh seed data.

To create or change migrations you also need the EF Core CLI:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

## Demo accounts

Created automatically the first time the application starts against an empty database.

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@expensetracker.local` | `Admin#12345` |
| User | `demo@expensetracker.local` | `Demo#12345` |

Seed data also includes four categories (`Bills`, `Entertainment`, `Food`, `Transport`) and six sample expenses, four owned by the demo user and two owned by the admin.

## API endpoints

All routes are under `/api`. Authentication uses the `ExpenseTracker.Auth` cookie set by `POST /api/auth/login`.

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | anonymous | Creates a normal user account and signs it in. Body: `{ email, password, displayName }`. |
| `POST` | `/api/auth/login` | anonymous | Signs in and sets the auth cookie. Body: `{ email, password }`. |
| `POST` | `/api/auth/logout` | signed in | Clears the auth cookie. |
| `GET` | `/api/auth/me` | signed in | Returns `{ id, email, displayName, isAdmin }`. |
| `GET` | `/api/categories` | signed in | Lists the shared categories. |
| `GET` | `/api/expenses` | signed in | Lists expenses. A normal user gets their own; an admin gets every expense. |
| `GET` | `/api/expenses/{id}` | signed in | Returns one expense the caller may see, otherwise `404`. |
| `POST` | `/api/expenses` | signed in | Creates an expense owned by the caller. Body: `{ amount, description, date, categoryId }`. Returns `201`. |
| `PUT` | `/api/expenses/{id}` | signed in | Updates an expense the caller owns (an admin may update any). |
| `DELETE` | `/api/expenses/{id}` | signed in | Deletes an expense the caller owns (an admin may delete any). Returns `204`. |
| `GET` | `/api/admin/users` | `Admin` | Every account with roles, expense count and total amount. |
| `GET` | `/api/admin/expenses` | `Admin` | Every expense from every user. |

Example with `curl`:

```bash
# Sign in and keep the cookie
curl -c cookies.txt -H "Content-Type: application/json" \
     -d '{"email":"admin@expensetracker.local","password":"Admin#12345"}' \
     http://localhost:5080/api/auth/login

# Create an expense
curl -b cookies.txt -H "Content-Type: application/json" \
     -d '{"amount":27.30,"description":"Lunch","date":"2026-12-07","categoryId":1}' \
     http://localhost:5080/api/expenses

# List what the signed-in user can see
curl -b cookies.txt http://localhost:5080/api/expenses
```

Unauthenticated API calls return `401`. Calls to admin routes without the role return `403`: the cookie handler is configured to answer API requests with status codes instead of redirecting to the login page.

## Tests

```bash
dotnet test
```

The test project boots the real application against a temporary SQLite database per test, so migrations, seeding, Identity and the cookie handler all run exactly as they do in production. Six tests cover:

1. Registration creates an account and signs the user in.
2. Signing in with the seeded admin returns an admin session.
3. A wrong password is rejected with `401`.
4. `/api/expenses` without a session returns `401`.
5. A normal user only sees their own expenses, while the admin sees everything.
6. Create, update and delete for the owner, plus a second user being blocked from another user's expense.

Expected output:

```
Passed!  - Failed: 0, Passed: 6, Skipped: 0, Total: 6
```

## Project structure

```
ExpenseTracker/
├── ExpenseTracker.slnx
├── README.md
├── .gitignore
├── docs/                              # screenshots used in this README
├── ExpenseTracker.Api/
│   ├── ExpenseTracker.Api.csproj
│   ├── Program.cs                     # DI, Identity + cookie setup, middleware, startup migration and seed
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── Properties/launchSettings.json
│   ├── Controllers/
│   │   ├── AuthController.cs          # register, login, logout, me
│   │   ├── CategoriesController.cs    # list categories
│   │   ├── ExpensesController.cs      # expense CRUD, scoped to the caller
│   │   └── AdminController.cs         # admin-only user and expense reporting
│   ├── Models/
│   │   ├── ApplicationUser.cs         # IdentityUser + DisplayName
│   │   ├── Category.cs
│   │   └── Expense.cs
│   ├── DTOs/
│   │   ├── AuthDtos.cs
│   │   └── ExpenseDtos.cs
│   ├── Data/
│   │   ├── AppDbContext.cs            # IdentityDbContext<ApplicationUser> + Expenses/Categories
│   │   ├── DbSeeder.cs                # roles, admin, demo user, categories, sample expenses
│   │   └── Migrations/                # InitialCreate migration and model snapshot
│   ├── Services/
│   │   ├── IExpenseService.cs / ExpenseService.cs
│   │   ├── ICategoryService.cs / CategoryService.cs
│   │   └── IUserService.cs / UserService.cs
│   └── wwwroot/
│       ├── index.html, login.html, register.html, expenses.html, admin.html
│       ├── favicon.svg
│       ├── css/styles.css
│       └── js/app.js, js/expenses.js, js/admin.js
└── ExpenseTracker.Tests/
    ├── ExpenseTracker.Tests.csproj
    ├── ExpenseTrackerFactory.cs       # WebApplicationFactory with a temporary SQLite database
    └── ExpenseApiTests.cs             # six end-to-end tests
```

## Design notes

- **Authorization lives in one place.** Every expense query is filtered by the caller's user id unless the caller is in the `Admin` role, so the ownership rule cannot be forgotten in a single endpoint.
- **Thin controllers, small services.** Controllers only translate HTTP to service calls; the business rules (ownership, category validation, defaults) sit in `Services`.
- **DTOs at the boundary.** Entities never leave the API, which keeps the Identity user fields out of responses and makes the JSON contract explicit.
- **Tests use the real pipeline.** `WebApplicationFactory` runs the actual `Program.cs`, so a change that breaks startup, migrations or authentication fails the tests too.

## Limitations

This is a learning project, so some things are deliberately left out:

- No anti-forgery token on the API, no refresh tokens, no email confirmation and no rate limiting.
- The auth cookie is `HttpOnly` and `SameSite=Lax`. `Secure` is off so the app also works over plain HTTP locally; turn it on behind HTTPS.
- Money is stored as `decimal(18,2)`. SQLite has no native decimal type, so totals in the admin report are summed in memory instead of in SQL.
- Categories are shared and read-only in the UI; there is no endpoint to create them.
- Swagger lists every endpoint, but the UI does not send the auth cookie automatically. Sign in through the web pages first, or use `curl`.

## Deployment

The demo is published to a free ASP.NET Core host (IIS with the ASP.NET Core Module). Publishing is a standard framework-dependent build:

```bash
dotnet publish ExpenseTracker.Api/ExpenseTracker.Api.csproj -c Release -o publish
```

The published folder includes a `web.config` with the `AspNetCoreModuleV2` handler. The SQLite file is created next to the application on first start, so no external database is required.
