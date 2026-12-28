# Hospital Management System — Team tasks

Each developer owns the Blazor pages, business services, EF Core configuration, demo data and tests for their module. Check off each task when it works in the shared application.

| Owner | Module | Suggested branch | Planned unit tests |
|---|---|---|---:|
| Developer 1 | Accounts, administration and shared infrastructure | `feature/auth-admin` | 3 |
| Developer 2 | Patients, appointments and notifications | `feature/patients-appointments` | 5 |
| Developer 3 | Consultations, prescriptions and laboratory | `feature/medical-records` | 4 |
| Developer 4 | Billing, reports and dashboards | `feature/billing-reports` | 5 |
| **Team** | | | **17** |

## Before coding in parallel

- [ ] Agree on entity names, keys, relationships, status values and service interfaces.
- [ ] Use the existing Identity roles `Admin`, `Receptionist`, `Doctor` and `Patient`. Doctors will record lab results unless the team adopts the optional lab role.
- [ ] Agree on the hospital time zone, appointment duration rules, currency and pricing.
- [ ] Define shared layouts, navigation, form styles and list controls.
- [ ] Agree on sample patients, doctors, appointments and consultations for the end-to-end demo.

## Developer 1 — Accounts and administration

**Entities** — ApplicationUser, Doctor, Department, Specialty, DoctorSpecialty, Availability, DoctorLeave.

- [x] Organize the presentation, service and data layers. Configure dependency injection, shared navigation and the test project.
- [x] Consolidate Identity seeders and configure initial administrator credentials through User Secrets.
- [x] Complete login, logout, patient registration, profile editing and password changes. Assign new public accounts the Patient role and link them to a patient file with Developer 2.
- [x] Protect staff account creation and role assignment with administrator authorization.
- [x] Build management pages for departments, specialties and doctors.
- [x] Implement weekly availability, slot duration and leave management. Expose schedule data to Developer 2.
- [ ] Coordinate EF Core migrations and verify that a fresh LocalDB database can be created and seeded.

**Three unit tests** — Reject reversed working hours, overlapping availability periods and invalid leave dates.

## Developer 2 — Patients and appointments

**Entities** — Patient, Appointment, Notification.

- [ ] Create and update patient files with identity, birth date, contact details, blood group, allergies, emergency contact and insurance.
- [ ] Search patients by name, ID or phone. Support receptionist-created files and account linking.
- [ ] Let patients search doctors by department or specialty and view available slots.
- [ ] Implement booking, rescheduling and cancellation. Let receptionists book on behalf of patients and confirm or cancel requests.
- [ ] Enforce availability, leave and conflict rules during booking and rescheduling, including concurrent requests.
- [ ] Support Pending, Confirmed, Completed, Cancelled and No-show statuses. Coordinate completion with Developer 3.
- [ ] Send in-app notifications for confirmations, rescheduling and cancellations.

**Five unit tests** — Reject past bookings, doctor overlaps, patient overlaps and bookings during leave. Accept a valid free slot.

## Developer 3 — Medical records and laboratory

**Entities** — Consultation, Prescription, PrescriptionItem, Medicine, LabTest.

- [x] Show authorized clinical staff a patient's consultation history, diagnoses, prescriptions and lab results.
- [x] Record symptoms, diagnoses and notes against an appointment. Restrict edits to the treating doctor.
- [x] Manage medicines and issue prescriptions with dosage, frequency, duration and quantity.
- [x] Let patients view and print their own prescriptions.
- [x] Request laboratory tests, track their status and record results.
- [x] Complete consultations, update the appointment and trigger invoicing through temporary adapters. Connect the final services when Developers 2 and 4 merge their modules.

**Four unit tests** — Allow the treating doctor to edit, reject another doctor's edits, reject invalid medicine quantities and reject invalid prescription durations.

## Developer 4 — Billing, reports and dashboards

**Entities** — Invoice, InvoiceItem, Payment.

- [ ] Generate one itemized invoice per completed consultation. Preserve consultation, test and medicine prices at billing time.
- [ ] Let receptionists record payments and review payment history. Calculate balances and show Unpaid, Partially paid or Paid status.
- [ ] Prevent overpayment and deletion of paid invoices.
- [ ] Let patients view and print their own invoices. Provide printable invoices for receptionists.
- [ ] Report appointments by day and department, patient count, revenue by period and busiest doctors.
- [ ] Build an administrator dashboard with statistics and a receptionist dashboard with booking requests and outstanding balances.
- [ ] Build a doctor dashboard with today's schedule and a patient dashboard with appointments, notifications, prescriptions and invoices.

**Five unit tests** — Verify itemized totals, partial payments, full payments, overpayment rejection and protection against deleting paid invoices.

## Integration checks

| Owners | Check together |
|---|---|
| 1 + 2 | Registration links the correct patient file. A doctor on leave has no bookable slots. |
| 2 + 3 | A confirmed appointment opens for the assigned doctor. Completing the consultation updates its status. |
| 3 + 4 | Completing a consultation generates the correct invoice. Retrying completion creates no duplicate charges. |
| All | Each dashboard shows only authorized data. Direct page access and service actions enforce the same restrictions. |

## Proposed four-week schedule

| Week | Developer 1 | Developer 2 | Developer 3 | Developer 4 |
|---|---|---|---|---|
| 1 | Identity, roles and shared setup | Patient files | Clinical entities and medicines | Billing entities and dashboard layouts |
| 2 | Doctors, departments and schedules | Booking and free slots | Consultations and prescriptions | Invoices and payments |
| 3 | Staff accounts and permissions | Conflict handling and notifications | History and lab results | Reports and dashboards |
| 4 | Fresh database and access checks | Booking integration tests | Clinical workflow checks | Billing and dashboard checks |

## Checklist for every pull request

- [ ] Keep business rules in services. Use dependency injection, asynchronous EF Core queries and LINQ.
- [ ] Validate forms, show useful errors and log exceptions without exposing patient details.
- [ ] Apply role and record ownership checks to pages and actions.
- [ ] Include search, filtering, sorting and pagination on main lists where applicable.
- [ ] Check mobile and desktop layouts and run the relevant tests.
- [ ] Commit regularly under your own GitHub account. Review feature branches before merging into `main` and coordinate migrations with Developer 1.

## Final team review

- [ ] Run the full test suite and confirm at least 10 business logic unit tests pass. The team plan targets 17.
- [ ] Demonstrate registration, booking, confirmation, consultation, prescription printing, invoicing and payment using seeded data.
- [ ] Update the class and use case diagrams, setup instructions and demo guide. Merge the reviewed release into `main`.
