## SMT Calendar Widget 1.10.0

- Windows 11 weather card with native typography, vector day/night weather icons, real hourly forecasts and a seven-day view.
- Forecast times follow the selected city's offset; unavailable hourly precipitation remains distinct from zero.
- Shows the widget without activation for ten seconds at Windows login and unlock. Manual interaction, open settings and an already visible window preserve user intent. Configurable and enabled by default.
- Startup extension explicitly passes --startup; stable package and startup identities are preserved. Owned legacy unpackaged startup shortcuts migrate with backup to the public product name.
- Includes the OAuth focus restoration and truthful calendar sync/retry feedback from the previous candidate.
- Calendar selection remains immediately reflected in events, with a distinct no-calendars-selected state and direct access from the dashboard.

Offline and rendering tests do not certify real account consent, physical unlock, or Microsoft Store availability.

## SMT Calendar Widget 1.9.2

- Restores the connected-accounts list and keyboard focus automatically after every Google OAuth attempt (success, cancellation, timeout or error), removing the extra "Ver contas conectadas" recovery step.
- Separates Google account authorization from actual calendar synchronization: if OAuth succeeds while Calendar API refresh fails, the authorization is preserved, a clear error is displayed with a "Tentar atualizar" action, and real calendar/event counts and timestamp are reported only when synchronization succeeds.
- Adds live-region automation peer updates for dynamic account connection status text and regression tests covering cancellation, failure recovery, focus restoration and persisted authorization across failed syncs.

## SMT Calendar Widget 1.9.1

- Automatically refreshes the icon of an existing, verified Store desktop shortcut after updates, using a stable profile path matching the tray asset. Legacy shortcut names are migrated with a local backup; absent or unrelated shortcuts are preserved.
- The existing opt-in --inspect mode keeps its window available for native inspection without participating in shared widget dismissal; normal activation behavior is unchanged.
- Corrects the installed-app diagnostic to validate the selected surface opacity, including the opaque default, instead of requiring translucency.
- Adds regression coverage for shortcut ownership, preserved backups, idempotence, stale icons and opacity mismatches.

The 1.9.0 Store release remains available while this maintenance update is prepared. Google branding is verified; data-access scope review remains separate and pending.

## SMT Calendar Widget 1.9.0

- Three primary settings sections: Widget, Weather and Calendar, with native keyboard navigation and focused secondary flows.
- Fluent 2 typography, opaque surfaces, accessible accent contrast, themed switches and visible focus/hover states.
- Explicit current location, separate city search/confirmation, clear empty and failure states, and refresh progress feedback.
- Calendar labels and readable event titles. Account/calendar pagination keeps settings compact.
- Optional reduced motion, respecting Windows animation preferences. Adaptive settings placement stays within the work area on smaller screens.
- Regression coverage for light/dark themes, 320/360/540 DIP widths, 420/460 DIP heights, 19 calendars, 4,096 accent colors and mixed-DPI placement calculations.

Each user must authorize their own Google account. Offline tests and layout captures do not prove live authorization, installation, next-logon startup or Microsoft Store certification.

## SMT Calendar Widget 1.8.1

- Redesigned account settings with a named Google connection button, cancellation, retry messages and a separate flow for calendar subscriptions and iCalendar files.
- Google connection uses the product's dedicated Desktop client, PKCE and a local browser return. Normal sign-in no longer asks users to locate a developer JSON file.
- Compact settings tabs with Fluent icons, complete error messages and a height limit on large displays; location, refresh intervals and calendar selection remain within the tested panel.
- Fixed callback response closure, repeated connection attempts, refresh races after location/account changes, empty Google calendar lists and reopening settings during closing animations.
- Consistent SMT Calendar Widget public naming while preserving package, startup and tray identities and existing preferences.
- Self-contained Windows 11 x64 and ARM64 packages; isolated regression tests run on x64 and native ARM64 CI.

Each user authorizes their own Google account. Account tokens and calendar caches are not distributed. Google consent-screen verification, Microsoft Store certification and availability on individual computers are separate processes; this release does not certify them as completed.
