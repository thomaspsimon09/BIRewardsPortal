# Backlog

Known gaps and deferred work, tracked here rather than only in chat history.
Add a date when an item is picked up or resolved.

## Reseller lifecycle

- **No way to correct an already-approved reseller's NAV binding.** If the
  wrong NAV customer was picked on the Approve screen (or the NavCustomers
  reference row was wrong at the time), there's no Edit action on
  `ResellersController` to re-bind `NavCustomerCode`/`CompanyName`
  afterward. Fixing the NavCustomers reference table itself does NOT fix an
  already-approved reseller - that binding is a one-time snapshot, by design.
  (Picked up 2026-11-29.)
- **No reseller self-registration/OTP UI yet - DONE, with a caveat.**
  Registration, phone OTP (Twilio), status-based login messaging, and
  logout are all built and working end-to-end. The caveat: Twilio is still
  on the trial tier, so real OTP SMS cannot go out to arbitrary numbers yet
  (see "Twilio trial tier" below). `Otp:SkipForTesting` bypasses the SMS
  step for dev/testing only - must be set back to `false` before any real
  reseller registers.
- **Twilio account still on trial tier.** Trial restrictions block real
  OTP sending: custom message bodies aren't allowed, and destination
  numbers must be pre-verified. Needs an account upgrade (billing/review
  on Twilio's side) before registration can go live for real resellers.
  Explicitly put on hold by Thomas on 2026-11-29 - not being worked on for
  now; `Otp:SkipForTesting` remains the workaround until this is picked
  back up.
- **No email verification during registration.** Phone OTP alone doesn't
  catch a mistyped email address - a reseller with a wrong email on file
  would fail to log in or recover their password later with no way to
  reach them. Being built now (2026-11-29) via BI's internal SMTP relay
  (10.4.0.200, from it@bionline.biz) - same mechanism forgot-password will
  use.
- **No forgot-password / self-service reset flow for resellers.** Surfaced
  2026-11-29 when Thomas lost track of test account passwords and had to
  register new test resellers instead of recovering the old ones. Being
  built now, using the same email-sending mechanism as email OTP above.
- **No email-sending mechanism anywhere in the project.** Needed for both
  items above (email OTP, password reset) and eventually for "approval
  notification" below. Being built now as a shared service so all three
  consumers reuse it.
- **No email notification on reseller approval.** "Upon approval you'll
  receive an email" is implied by the UI copy but nothing sends it. Once
  the shared email-sending mechanism above exists, this becomes a small
  follow-up - not yet scheduled.
- **No reseller-facing dashboard - DONE (basic version).** Points balance
  and recent activity are shown on login. Open sub-issue: the balance
  calculation sums ALL `PointsLedger` rows with no `Status` filter - this
  was an unconfirmed assumption made because the table was empty at the
  time; needs revisiting once real SOA-approved data exists, since
  pending/rejected entries probably shouldn't count toward the balance.
- **No Notifications UI.** `Notification` entity exists, nothing generates
  or displays notifications yet.
- **Reseller-facing visual styling pass not started.** Scope discussed
  2026-11-29 against reference consumer loyalty apps (Ansar Smile, Nesto/
  Inaam): reuse the big bold points-balance number, card-based layout,
  simple nav bar, and iPoint red branding; explicitly NOT copying
  barcode/scan-to-earn or membership-card/wallet features from those apps,
  since this is a B2B reseller portal with no consumer scan-to-earn model.
  Deferred until forgot-password, email OTP, and NAV re-bind land first.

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
