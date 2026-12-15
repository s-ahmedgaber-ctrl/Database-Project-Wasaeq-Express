# Wasaeq Express

**A database-driven system for ordering official government documents online.**

Obtaining official government documents (computerized birth certificates, family records, legal attestations) is slow and error-prone for citizens: long queues, bureaucratic procedures, and requests cancelled because of paperwork mistakes.

Wasaeq Express lets clients order a document online, upload the required attachments, choose a delivery speed, pay, and follow the request until a courier delivers it to their door. Couriers and legal representatives execute the extraction at government agencies, admins coordinate and supervise operations, and every status change is stored so the whole process stays traceable.

> Course project for **CIE 206: Database Management Systems** (Fall 2026), Zewail City of Science, Technology and Innovation. Team #18.

## User roles

| Role | What they can do |
|------|------------------|
| **Guest** | Browse the document catalog, requirements and prices; check coverage by city/district; register or log in |
| **Client** | Submit and track requests, upload attachments, choose Standard/Express delivery, pay, grant a legal delegation, rate the service, raise support tickets |
| **Courier / Legal Representative** | Accept tasks in covered zones, verify attachments, update request status, upload proof of completion, track routes and earnings |
| **Admin** | Approve and manage accounts, dispatch requests, manage document types, agencies and zones, resolve tickets, view reports |

## Project status

**Phase 1 (current):** conceptual design (ER model), relational schema (19 tables), SQL Server database script, and the full GUI (37 screens). The GUI is **not yet connected to the database**, so pages show empty states by design.

## Tech stack

- ASP.NET Core Razor Pages (.NET 10)
- Microsoft SQL Server (T-SQL)
- Bootstrap

## Repository structure

```
.
├── Wasaeq Express GUI.slnx        # Visual Studio solution
├── Wasaeq Express GUI/            # Razor Pages web application
│   └── Pages/                     # Guest, Client, Courier and Admin screens
├── database/                      # SQL Server scripts
└── docs/                          # Final report (ER diagram, schema, GUI screens)
```

## Running the GUI locally

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Clone the repository and open `Wasaeq Express GUI.slnx` in Visual Studio, or from the terminal:

```bash
cd "Wasaeq Express GUI"
dotnet run
```

3. Open `https://localhost:7031` (or `http://localhost:5128`).

## Database

The scripts in [`database`](database) create the `WasaeqExpress` database with 19 tables: `USER`, `CLIENT`, `COURIER`, `ADMIN`, `SERVICE_ZONE`, `SERVICE_ZONE_DISTRICT`, `COURIER_ZONE`, `GOV_AGENCY`, `DOCUMENT_TYPE`, `AGENCY_DOCUMENT_TYPE`, `DOCUMENT_REQUIREMENT`, `DELIVERY_SPEED_TIER`, `SERVICE_REQUEST`, `ATTACHMENT`, `STATUS_LOG`, `LEGAL_DELEGATION`, `PAYMENT_TRANSACTION`, `FEEDBACK_REVIEW`, `SUPPORT_TICKET`.

Run the creation script first, then the sample-data script, in SQL Server Management Studio.

## Documentation

The full report is in [`docs`](docs): problem definition, ER design, ER-to-relational mapping, schema diagrams and screenshots of every GUI screen.

## Team

- Ahmed Mohab Ahmed
- Hassan Ahmed Elsayed
- Mariam Shaban Faik
- Yassin Ahmed Mohamed Shehata
- Nada El-Sayed Abd El-Mohsen El-Sayed
