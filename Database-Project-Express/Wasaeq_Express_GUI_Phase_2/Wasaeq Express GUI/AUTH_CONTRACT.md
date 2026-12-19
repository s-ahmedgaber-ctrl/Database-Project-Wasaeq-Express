# Authentication contract (Ahmed Mohab - Guest & Authentication)

## Getting the signed-in user
```csharp
using Wasaeq_Express_GUI.Services;

int userId  = User.GetUserId();   // user_id from the auth cookie
string role = User.GetRole();     // "Client" | "Courier" | "Admin"
```
Never take a user id from a form field or query string; always use `User.GetUserId()`.

## Protected pages
Configured once in `Program.cs` (no attribute needed on each page):
- `/Client/*`  -> role `Client`
- `/Courier/*` -> role `Courier`
- `/Admin/*`   -> role `Admin`
- `/Guest/*`   -> public
A signed-out or wrong-role user is redirected to `/Guest/Login`.

## Account status values (must match what the Admin page writes)
`Pending` (after registration) -> `Active` (approved) / `Rejected` / `Suspended`.
Only `Active` accounts can log in.

## Password hashing
`PasswordHasher.Hash(password)` / `PasswordHasher.Verify(password, stored)` - PBKDF2-SHA256,
format `iterations.salt.hash`. Admin account creation and the SQL demo accounts must use this
same format (generate hashes with `PasswordHasher.Hash`).

## Log out button (put in each sidebar instead of the "Exit demo / Log out" link)
```html
<form method="post" asp-page="/Guest/Login" asp-page-handler="Logout" style="margin-top:auto">
    <button type="submit" class="logout" style="background:transparent;border:0;border-top:1px solid #cbd5dc;border-radius:0;width:100%;text-align:left;color:#34444f;font:inherit;cursor:pointer">Log out</button>
</form>
```

## Demo accounts (in-memory store, password `Test@1234`)
client@test.com (Client) | courier@test.com (Courier) | admin@test.com (Admin) | pending@test.com (Pending)

## Data access
Pages talk to `IUserStore` (`Services/IUserStore.cs`). `InMemoryUserStore` is temporary;
the SQL Server implementation replaces it with one line in `Program.cs`.
