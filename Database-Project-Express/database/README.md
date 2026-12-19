# Database (SQL Server)

| File | What it does |
|---|---|
| `T18.sql` | **The final script.** Drops and recreates `WasaeqExpress`: 19 tables, sample data, data fixes and extra constraints. Run this one file. |
| `T18_Checks.sql` | Read-only validation: checks the data against 36 business rules and shows how many rows break each one. |
| `T18_Queries.sql` | The project's example queries. |

## How to run (SSMS)
1. Connect to your server (e.g. `localhost\SQLEXPRESS`), open `T18.sql` and press **Execute**.
   It resets the database, so any test data you created in the app is removed.
2. Open `T18_Checks.sql` and press **Execute**. In the first result every **RULE** must show `0 / OK`.
   The two **WARNING** rows are information only (see notes below).

## Demo accounts
Every sample account uses the password **`Test@1234`** (PBKDF2 hash from the login's `PasswordHasher`).
Log in with the username or the email, for example:

| Role | Usernames |
|---|---|
| Client | `client12` … `client31`, `sara.hassan` |
| Courier | `courier04` … `courier09`, `courier61` … `courier74` |
| Admin | `admin41` … `admin60` |

## Allowed values (enforced by CHECK constraints)
| Column | Values |
|---|---|
| `SERVICE_REQUEST.current_status`, `STATUS_LOG.status_value` | Submitted, Courier Assigned, Attachments Verified, At Registry Office, Document Issued, Out for Delivery, Delivered, Cancelled |
| `USER.account_status` | Pending, Active, Suspended, Rejected |
| `ATTACHMENT.verification_status` / `file_type` | Pending, Verified, Rejected / PDF, JPG, JPEG, PNG |
| `COURIER.duty_status` | Online, Offline |
| `PAYMENT_TRANSACTION.payment_status` | Success, Failed, Pending, Refunded |
| `SUPPORT_TICKET.status` / `ticket_type` | Open, In Progress, Resolved, Closed / Complaint, Refund Request, Dispute, Inquiry, Feedback |

## What validation found and fixed (PART 3 of T18.sql)
1. 8 delivered requests (`request_no` 10 of clients 12-19) had **no status history** → added their 7 log entries.
2. 18 requests had **no payment** → added one simulated payment each (Refunded for cancelled requests).
3. 6 **courier ratings** did not match their reviews → recalculated as the average of the reviews.
4. 20 **national IDs** were placeholders (`TESTCLIENT12`) → replaced by fake 14-digit IDs starting with zeros.
5. 41 **Active accounts had no approving admin** → approved by admin 41.
6. 61 **passwords were placeholders** → set to the demo password above.

## Notes for the team
- **Payment methods:** the sample data uses Credit Card, Fawry, InstaPay and Vodafone Cash, but the payment page offers Credit / Debit Card, Local Debit Card and Digital Wallet. Agree on one list (then a CHECK constraint can be added).
- **Request numbers:** the 8 "request 10" rows are dated 1 Dec, before those clients' requests 1-3. Allowed by the schema, just looks odd in lists.
- **ON DELETE:** the report mentions CASCADE / SET NULL, but the foreign keys have no ON DELETE rule (deleting a parent row is refused). Either update the report or the script.
- Never commit real personal data or real passwords: the repository is public.
