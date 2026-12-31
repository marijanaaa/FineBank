# FineBank

FineBank is a learning project: a web app that shows a user's bank accounts, transactions, bills, expenses and savings goals in one place. It uses US dollars and test data from the Plaid Sandbox only. It only reads bank data and never moves money.

This repository currently contains the **backend API**. The web app is in the [FineBank-Client](https://github.com/marijanaaa/FineBank-Client) repository.

## What works now

- Signup, login with "Keep me signed in", logout and password reset by email
- Sessions that end after 15 minutes without activity, or after 7 days with "Keep me signed in"
- Login blocked for 15 minutes after 5 failed attempts
- Connecting, reconnecting and removing banks through the Plaid Sandbox
- Accounts with the total balance, and transactions with filters
- Spending by week, month and category, compared with the previous period
- Bank data updates at login (if older than 6 hours) and in the background

Next: goals and bills.

## Technology

| Part | Technology |
| --- | --- |
| API | .NET 10, ASP.NET Core |
| Commands and queries (CQRS) | Wolverine, FluentValidation |
| Login | ASP.NET Core Identity with a secure cookie |
| Bank data | Plaid Sandbox |
| Database | PostgreSQL, Entity Framework Core |
| Tests | NUnit, NSubstitute, Testcontainers |
| Local environment | Docker Compose |

## Settings file

The API and its tests need `appsettings.json`, which git ignores. Create it once from the example:

```bash
cp src/FineBank.Presentation.WebApi/appsettings.example.json src/FineBank.Presentation.WebApi/appsettings.json
```

Put your own keys only in `appsettings.json`, never in the example. If you add a setting, add it to the example too, without secret values.

Docker does not use your `appsettings.json`. The image is built with the example file, and the keys come from `.env`.

## Plaid keys

The API does not start without them. Create a free account at [dashboard.plaid.com](https://dashboard.plaid.com) and copy the `client_id` and the **Sandbox** secret. Put them in:

- `appsettings.json`, section `Plaid`, to run the API without Docker and from an IDE
- `.env`, to run it with Docker

## Run it with Docker

You need Docker and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). For this option, the SDK is used only to create the HTTPS certificate.

1. Copy `example.env` to `.env` and set both passwords and both Plaid keys. Use only letters and numbers in the passwords.
2. Create a trusted local certificate. Use the same password as `CERTIFICATE_PASSWORD` in `.env`:

   ```bash
   dotnet dev-certs https --trust -ep certs/finebank.pfx -p <CERTIFICATE_PASSWORD>
   ```

3. Clone [FineBank-Client](https://github.com/marijanaaa/FineBank-Client) into the folder next to this one, and create its certificate files there:

   ```bash
   dotnet dev-certs https -ep certs/localhost.pem --format Pem --no-password
   ```

4. In this folder, start everything:

   ```bash
   docker compose up --build
   ```

To start only the API, its database and the mailbox, use `docker compose up --build api`.

| Address | What it is |
| --- | --- |
| https://localhost:5173 | Web app |
| https://localhost:7443/swagger | API documentation, where you can try the endpoints |
| http://localhost:8025 | Test mailbox with all emails that FineBank sends |
| localhost:5434 | PostgreSQL (database and user: `finebank`) |

At the very first start, the log shows one failed query for `__EFMigrationsHistory`. This is normal: the database is still empty.

`docker compose down` stops everything. Adding `-v` also **deletes the database**.

## Run the API without Docker

PostgreSQL and the mailbox still run in Docker.

```bash
docker compose up -d postgres mailbox
cd src/FineBank.Presentation.WebApi
dotnet user-secrets set "ConnectionStrings:FineBank" "Host=localhost;Port=5434;Database=finebank;Username=finebank;Password=<POSTGRES_PASSWORD>"
dotnet run
```

The API updates the database structure when it starts.

## Log in with Swagger

1. Create a user with `POST /api/auth/register`.
2. Click **Authorize**, enter the email address as `username` and the password, and click **Authorize** again.
3. Swagger now sends the token with every call, so all endpoints work.

The token follows the same rules as a login in the app: it stops working after 15 minutes without activity or after `POST /api/auth/logout`. It works only where Swagger is turned on (`Swagger:Enabled` in `appsettings.json`, off by default). The web app uses a secure cookie instead.

Swagger is off by default so it never ships on by accident. `docker compose up` turns it on through `Swagger__Enabled` in `docker-compose.yml`; running without Docker needs `"Swagger": { "Enabled": true }` in `appsettings.json`.

## Connect a test bank

Swagger has two extra endpoints that replace the Plaid Link window, so a test bank can be connected without the web app. They exist only where Swagger is turned on.

1. Log in with Swagger.
2. Call `POST /api/dev/bank-connections`. The username chooses the test data: `user_transactions_dynamic` has 6 months of realistic transactions, `user_good` has 2 years and also investment accounts.
3. Call `GET /api/bank-connections` until the status is `Ready`, then `GET /api/accounts` and `GET /api/transactions`.

`POST /api/dev/bank-connections/{id}/expire` followed by `POST /api/bank-connections/{id}/sync` shows what happens when bank access expires. Finishing a reconnect needs Plaid Link, so it can be tried only in the web app.

## Connect a frontend

The API does not allow calls from other addresses (no CORS). The frontend sends its calls to its own address, and its development server passes `/api` on to the API. With Vite:

```ts
server: {
  port: 5173,
  proxy: {
    "/api": { target: "https://localhost:7443", secure: false },
  },
}
```

The development server must use HTTPS, because the login cookie is secure and the API accepts changes only from `Frontend:BaseUrl` (`https://localhost:5173`).

The status in `GET /api/bank-connections` tells the frontend what to show:

| Status | Meaning |
| --- | --- |
| `Loading` | The first data is being loaded. Ask again after a few seconds. |
| `Ready` | The data can be shown. |
| `ReconnectRequired` | Open Plaid Link with `POST /api/bank-connections/{id}/link-token`, then call `/sync`. |
| `ConnectAgainRequired` | The access is lost. The user removes the accounts and connects the bank again. |

Bank logos are only in `GET /api/bank-connections`. Match them to accounts by `bankConnectionId`.

## Run the tests

Docker must be running, because some tests start a temporary PostgreSQL and mailbox.

```bash
dotnet test
```

Test names follow Given/When/Then, for example `Given_WrongPassword_When_LoginIsCalled_Then_...`.

## Project structure

```text
src/
  FineBank.Domain                              Business rules. Depends on nothing else.
  FineBank.Application                         Commands, queries and their handlers (CQRS folder)
  FineBank.Infrastructure.DAL.PostgreSql       Database, users and passwords
  FineBank.Infrastructure.Notifications.Email  Sending emails
  FineBank.Infrastructure.OpenBanking.Plaid    Bank data from Plaid
  FineBank.Presentation.WebApi                 Controllers, login cookie, error handling
tests/                                         Unit, integration and architecture tests
docs/                                          Requirements and user stories
```

A request goes from a **controller** to a **command** (changes data) or a **query** (only reads data). Wolverine checks it with its **validator** and passes it to its **handler**. Each command or query has its own folder, for example `CQRS/Users/Commands/LogIn`.

## Change the database

After changing an entity, create a migration. The API applies it at the next start.

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project src/FineBank.Infrastructure.DAL.PostgreSql --startup-project src/FineBank.Presentation.WebApi
```

## Deploy

The API and the database run on [MonsterASP.NET](https://www.monsterasp.net), and the web app on Netlify. Docker Compose is only for local use. The web app forwards `/api` to the API, so the browser sees one address and the login cookie works.

1. In the MonsterASP.NET control panel, create a website (.NET 10) and a **PostgreSQL** database.
2. Under **Scripting > Environment variables**, add:

   | Name | Value |
   | --- | --- |
   | `ConnectionStrings__FineBank` | `Host=...;Port=...;Database=...;Username=...;Password=...` from the database page |
   | `DataProtection__KeysPath` | `../private/keys` (deployments do not touch this folder) |
   | `Frontend__BaseUrl` | Address of the web app, for example `https://<name>.netlify.app` |
   | `Plaid__ClientId`, `Plaid__Secret` | Plaid **Sandbox** keys |
   | `Smtp__Host`, `Smtp__Port` | For example `smtp.gmail.com` and `587` |
   | `Smtp__Username`, `Smtp__Password` | Mail login. Gmail needs an app password |
   | `Smtp__FromAddress` | The sender. For Gmail, the same address as the username |

   Do not set `ASPNETCORE_ENVIRONMENT` or `Swagger__Enabled`.
3. Turn on **WebDeploy** on the website's **Deploy** page. In GitHub, under **Settings > Secrets and variables > Actions**, add the secrets `WEBSITE_NAME`, `SERVER_COMPUTER_NAME` (`https://siteXXXX.siteasp.net:8172`), `SERVER_USERNAME` and `SERVER_PASSWORD`, and the variable `API_URL` (`https://<name>.runasp.net`, without a slash at the end).
4. Run **Actions > Deploy API**. It runs the tests, uploads the API and checks that it answers. The API creates the database tables when it starts.
5. On the free plan, HTTPS is turned on by MonsterASP.NET support after the first upload. Until then, the last check fails. Do not use the app over HTTP.
6. Deploy the web app as described in [FineBank-Client](https://github.com/marijanaaa/FineBank-Client).

Outside Development, Wolverine needs handler code that is generated before the build (`dotnet run -- codegen write`). The workflow does this. If you publish by hand, do it first, or the API does not start. Delete `Internal/Generated` afterwards, so old code does not break later builds.

On the free plan the API stops after 30 minutes without visitors. The next request is slow, and bank data is not updated in the background while it is stopped.

## Security

- Never commit `.env`, `appsettings.json`, certificates or keys. Git ignores them.
- Use only Plaid Sandbox test data, never a real bank account.
- Plaid access tokens are stored encrypted. If the API keys folder (`DataProtection:KeysPath`) is lost, banks must be connected again. Docker and an IDE use different keys, so do not switch between them with the same connected banks.

## Documents

- [Software requirements](docs/FineBank-SRS.docx)
- [User stories](docs/FineBank-User-Stories.xlsx)
