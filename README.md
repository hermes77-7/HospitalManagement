# Hospital Management System

## Run locally

Install the .NET 10 SDK and SQL Server LocalDB. From the repository root, configure a development administrator and start the app.

```powershell
dotnet user-secrets --project "Hospital Management System" set "SeedAdmin:Email" "admin@example.test"
dotnet user-secrets --project "Hospital Management System" set "SeedAdmin:Password" "<choose a password with 10 or more characters>"
dotnet run --project "Hospital Management System"
dotnet test
```

Use the Development launch profile. Startup applies EF Core migrations and seeds the demo directory and clinical data. Sign in with your administrator account to create staff accounts, manage the directory and set working hours and leave.

Public registration creates a linked patient record and assigns the Patient role. Development shows the confirmation link in the app. Deployments that require patient self-registration need an email sender for confirmation and password recovery. Apply migrations before starting the app outside Development.

## Appointment and billing integration

- Use `Doctor.Id` for directory records and `Doctor.UserId` to match the doctor's Identity account. Use `Patient.Id` for patient records and `Patient.UserId` for portal ownership. A receptionist-created file can have an empty account link.
- Availability stores a weekday, local working hours and slot length. Leave begins on `StartDate` and ends before `EndDate`, the return date. Developer 2 should use the same hospital time zone when converting appointment timestamps to local dates and times.
- The clinical module uses temporary appointment and invoice tables through `IAppointmentGateway` and `IBillingGateway`. Developer 2 and Developer 4 will connect those interfaces to their modules.
