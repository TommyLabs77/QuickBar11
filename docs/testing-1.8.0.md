# QuickBar 11 v1.8.0

## Norsk

Testet på Windows 11 24H2 x64, bygg 26100.3775, med én skjerm på 1920 × 1080. Den portable utgaven kjørte som vanlig bruker.

- Kontrollerte at OneDrive, Windows Sikkerhet, Windows Update, Copilot, VNC og trygg fjerning av maskinvare var synlige sammen med lyd og nettverk. Kontrollerte hurtiginnstillinger og høyreklikkmenyer for lyd, nettverk og Windows Sikkerhet.
- Kjørte den interaktive testen med 32, 2 og 15 ekstra ikoner. Kontrollerte tildelte ikonposisjoner, klikk, dobbeltklikk og høyreklikk for både eldre ikoner og versjon 4 med GUID. Ikonene ble endret og fjernet mens QuickBar kjørte.
- Testet oppsettet i WPF med 1, 6, 11, 64 og 150 ikoner ved én til seks vindusrader og to ikonstørrelser. Kontrollerte plasseringen av klokke, ukedag, dato og varslingsknapp.
- Windows-oppgavelinjen var skjult under testen og kom tilbake ved avslutning. Ved 90 pikslers høyde sluttet arbeidsområdet på pikselgrensen 990. Kontrollerte også språk, innstillinger, vinduer, snarveier og SHA-256 for begge nedlastingene.

Installasjonsprogrammet ble bygd og kontrollsummen verifisert. Det ble ikke kjørt en oppgraderingsinstallasjon. Flere fysiske skjermer, ulik skalering, andre Windows-bygg og alle tredjepartsprogrammer er ikke testet.

## English

Tested on Windows 11 24H2 x64 build 26100.3775 with one 1920 × 1080 display. The portable build ran as a standard user.

- Verified that OneDrive, Windows Security, Windows Update, Copilot, VNC and safe hardware removal appeared alongside volume and network. Checked quick settings and the native volume, network and Windows Security menus.
- Added, updated and removed groups of 32, 2 and 15 extra icons on the running bar. Checked icon rectangles and left, double and right clicks for legacy callbacks and version 4 callbacks with a GUID.
- Tested the WPF layout with 1, 6, 11, 64 and 150 icons, one through six window rows and two icon sizes. Checked the clock, weekday, date and notification button placement.
- The Windows taskbar remained hidden during the test and returned on exit. A 90-pixel bar left a 990-pixel work area. Also checked languages, preferences, windows, shortcuts and both SHA-256 checksums.

The installer was built and its hash verified. An upgrade installation, multiple physical displays, mixed DPI, other Windows builds and exhaustive third-party app coverage were outside this test.
