# Connecting the web app to SQL Server

1. In SSMS run `T18.sql` (creates `WasaeqExpress`, schema `Wasaeq`, 19 tables + sample data),
   then `T18_DemoAccounts.sql` (sets the demo password `Test@1234`).
2. Open the connection string in
   `Wasaeq_Express_GUI_Phase_2/Wasaeq Express GUI/Wasaeq Express GUI/appsettings.json`
   (`ConnectionStrings:WasaeqExpress`) and set the server for **your** machine:

   | SQL Server | Server value |
   |---|---|
   | Default instance | `localhost` |
   | SQL Express | `.\SQLEXPRESS` |
   | LocalDB | `(localdb)\MSSQLLocalDB` |

   Windows login: `Trusted_Connection=True;`   SQL login: `User Id=...;Password=...;`
   Keep `TrustServerCertificate=True;` (the new SqlClient encrypts by default).
   To avoid committing a personal setting, put it in `appsettings.Development.json` instead.
3. `dotnet restore` (installs `Microsoft.Data.SqlClient`), then run the app.
4. Test: log in as `client12` / `Test@1234`, then `admin41`, `courier04`.
   Register a new account -> it is created `Pending` and cannot log in until
   `account_status` becomes `Active` (Admin page, or SQL `UPDATE`).

If `ConnectionStrings:WasaeqExpress` is empty, the app falls back to the in-memory demo accounts.

## Notes for the team
- `user_id` is a plain `INT` (not IDENTITY): `SqlUserStore.CreateClient` computes `MAX(user_id)+1`
  inside a serializable transaction. Other modules that INSERT users must do the same
  (or the schema can be changed to IDENTITY - needs team agreement).
- Roles come from the subtype tables: a user in `ADMIN` is Admin, in `COURIER` Courier, in `CLIENT` Client.
- `account_status` values used by login: `Pending` -> `Active` | `Rejected` | `Suspended`.
- The text columns are `VARCHAR`, so Arabic names/addresses are stored as `?`.
  If Arabic input is needed, change them to `NVARCHAR` in `T18.sql`.

## Guest catalog (Index / ServiceDetails)
- Documents, requirements, agencies, speed tiers and coverage are read from SQL Server
  (`Services/SqlCatalogStore.cs`). `T18_GuestQueries.sql` contains the same queries so you can
  run them in SSMS and compare with what the pages show.
- "Covered" means the city/district appears in a SERVICE_ZONE / SERVICE_ZONE_DISTRICT; a document
  is "available" in an area when an agency whose zone covers it issues that document (AGENCY_DOCUMENT_TYPE).
- Profile saves the client's default address into `CLIENT.default_street / default_district / default_city`.
