# Backlog

Known gaps and deferred work, tracked here rather than only in chat history.
Add a date when an item is picked up or resolved.

## Reseller lifecycle

- **No Suspended → Active path.** `ResellersController` has `Suspend` but no
  `Reactivate`. Once suspended, a reseller has no way back to Active through
  the UI.
- **No way to correct an already-approved reseller's NAV binding.** If the
  wrong NAV customer was picked on the Approve screen (or the NavCustomers
  reference row was wrong at the time), there's no Edit action on
  `ResellersController` to re-bind `NavCustomerCode`/`CompanyName`
  afterward. Fixing the NavCustomers reference table itself does NOT fix an
  already-approved reseller - that binding is a one-time snapshot, by design.
- **No reseller self-registration/OTP UI yet.** `OtpService` and
  `TwilioSmsProvider` exist, but there's no registration page wired to them.
  Resellers currently only get created via SSMS for testing.
- **No reseller-facing dashboard.** Points balance/history view for
  resellers themselves - not built (Phase 2 scope).
- **No Notifications UI.** `Notification` entity exists, nothing generates
  or displays notifications yet.

## Admin / security

- **No change-password UI.** The only way to reset an admin password right
  now is the `ResetPassword` action in `AccountController`, gated by
  `Admin:SetupKey`. It's more dangerous than the one-time `Setup` endpoint
  since it works indefinitely against any admin email - rotate the setup
  key after every use, and build a real change-password flow eventually.
- **`Setup` and `ResetPassword` bootstrap endpoints** should be hardened or
  removed once proper admin account management exists.

## SOA import / points

- **Real SOA Excel column layout not confirmed with finance.** Current
  layout (NavCustomerCode / InvoiceNo / InvoiceDate / BrandCode / GPAmount,
  fixed column positions, one header row) is still a placeholder assumption
  in `SoaImportService.cs`. Must be verified against finance's actual NAV
  export before go-live.
- **Campaign bonus logic not built at all.** `Campaign` entity and
  `CampaignBonus` source type exist as placeholders only. Decided workaround
  for now: campaign-eligible items get issued on separate invoices from
  non-campaign items, so GP data stays unambiguous at invoice level without
  needing line-item/part-number granularity.
- **Brands table has no real seeding process.** Currently empty (test
  `EPSON` row was deleted). Needs either a short manual add-page (same
  pattern as NavCustomers) or a one-time list of the actual brands carried
  (Xerox, Epson, Dell, Lenovo, etc.).
- **Confirm the real GPConversionRule rate before go-live.** Test rate used
  during development was 2.0 points/BHD - confirm this is the intended
  production value, not leftover test data.

## Infrastructure

- **IIS deployment not yet done.** App is currently only run via
  `dotnet run` for dev/testing. Publish + IIS site binding still pending.
- **On-premise hosting hardening** - patch cadence, app/DB privilege
  separation, WAF/rate-limiting, backup/DR (3-2-1 rule), Bahrain PDPL
  compliance - discussed but not yet implemented.
