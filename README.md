Video Demo: https://drive.google.com/file/d/1ezNf9_bJpoEp1idsQ2nhd9440c_I_Fxm/view?usp=sharing




# BankPortal: Digital Savings and Fixed Deposit Portal

ASP.NET Core 9 Web API, EF Core, SQL Server and a React + TypeScript UI. Customers manage a savings account and open fixed deposits;
admins see customers, deposits, run the interest job and can export the deposits report to Amazon S3.

Design, rules and known gaps: [docs/architecture.md](docs/architecture.md). Walkthrough: [docs/demo-script.md](docs/demo-script.md).

## Run everything with Docker

```powershell
# one time: create .env from the template and fill in the values (or let the setup script generate it)
copy .env.example .env
docker compose up -d --build
```

Open http://localhost:8080 and sign in as `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env`. Customers register through the UI.
`docker compose down` keeps the data; `docker compose down -v` wipes it.
The `AWS_*` values in `.env` are optional: without them everything works except the S3 export described below.

## AWS S3 report export

Admins can save the deposits report as a CSV in a private S3 bucket and get a download link that expires after 10 minutes
(`POST /api/admin/reports/deposits/export`, admin only). Files go under `reports/`. Nothing else in the app uses AWS.

One-time AWS setup:

1. Create a general purpose S3 bucket with **Block all public access** on, ACLs disabled and default encryption (SSE-S3).
2. Create an IAM user with no console access and one inline policy that allows only `s3:PutObject` and `s3:GetObject`
   on `arn:aws:s3:::<your-bucket>/*`. Create an access key for it.
3. Optional: add a lifecycle rule that expires objects under the `reports/` prefix after 30 days.
4. Put the values in `.env` (gitignored, never commit it):

| Variable | Meaning |
|---|---|
| `AWS_ACCESS_KEY_ID` | Access key ID of the IAM user |
| `AWS_SECRET_ACCESS_KEY` | Its secret key |
| `AWS_REGION` | Region of the bucket (default `ap-southeast-2`) |
| `AWS_BUCKET` | Full bucket name exactly as S3 lists it |

Then run `docker compose up -d` (add `--build` after code changes). Running without Docker: set `Aws:Bucket` as a user secret
and the three `AWS_*` variables in your shell.

Try it (PowerShell):

```powershell
$body = @{ email = 'ADMIN_EMAIL'; password = 'ADMIN_PASSWORD' } | ConvertTo-Json
$token = (Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/auth/login -ContentType 'application/json' -Body $body).accessToken
$r = Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/admin/reports/deposits/export -Headers @{ Authorization = "Bearer $token" }
Invoke-WebRequest -Uri $r.url -OutFile report.csv
```

Without a token the endpoint returns 401, and a customer token returns 403. If S3 is not configured or the IAM policy is wrong, it returns 500
and `docker compose logs api` shows the AWS error (for example `AccessDenied`).

## Develop locally

1. Start SQL Server (Docker) and set the connection string and JWT key as user secrets on `src/BankPortal.Api`
   (`ConnectionStrings:Default`, `Jwt:Key`, `Seed:AdminEmail`, `Seed:AdminPassword`).
2. `dotnet ef database update --project src/BankPortal.Infrastructure --startup-project src/BankPortal.Api`
3. `dotnet run --project src/BankPortal.Api` (http://localhost:5180)
4. `cd web; npm install; npm run dev` (http://localhost:5173, proxies /api to the API)

## Tests

```powershell
dotnet test    # 60 unit tests + 53 integration tests (needs the SQL Server container)
```

Integration tests create and drop `BankPortal_IntegrationTests` on the same server and never touch the development database.
In CI they use `BANKPORTAL_IT_CONNECTION`. The S3 export has no automated test because it needs a real bucket; check it with the steps above.

## SQL deliverables

`sql/` holds the FD maturity value, interest accrual and customer-wise deposit summary queries. See `sql/README.md`.
