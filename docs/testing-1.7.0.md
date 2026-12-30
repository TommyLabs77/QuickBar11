# QuickBar 11 v1.7.0 · Teststatus / Test results

## Norsk

Testet i en VM med Windows 11 24H2 x64, bygg 26100.3775, og én skjerm på 1920 × 1080. Flerskjermfordelingen er testet med simulerte skjermnavn. VM-en kunne ikke vise flere fysiske oppgavelinjer samtidig.

- `tests/Verify.ps1` kontrollerte de tre Windows-modusene for vindusknapper, hovedskjerm som ikke står først i listen, overstyringer, frakoblede skjermer, rekkefølge, radbytte, språk, lagrede innstillinger og kontrollsummer.
- `tests/Windows.ps1` brukte lokale Windows-vinduer med lik tittel, tom tittel, skjult eier, eksplisitt oppgavelinjeknapp og minimert tilstand. Testen kontrollerte begge språk og temaer, festing uten duplikater, mål for snarveier og lukking av riktig vindu.
- En separat test med museinndata på en låst testlinje flyttet knappen merket Paint til venstre for Brave og deretter til en tom rad. Ingen av dragene utløste klikk. Begge menytemaene ble kontrollert visuelt. Utforsker markerte riktig programfil i en testmappe.
- Installasjonsprogrammet og den portable EXE-filen ble bygd og versjonskontrollert. Den installerte utgaven i VM-en ble ikke erstattet.

### Gjenstår på en PC med flere skjermer

1. Slå av visning på alle skjermer i Windows. Kontroller at **Følg Windows-innstillingene for oppgavelinjen** gir én linje. Slå visning på alle skjermer på igjen og velg **Kun hovedskjermen** i QuickBar. I begge tilfeller skal alle vinduer vises på hovedskjermen, også etter minimering på skjerm 2.
2. Prøv alle tre Windows-valgene for vindusknapper mens QuickBar kjører. Flytt vinduer over skjermkanten. Kontroller knapper, aktivering og gjenoppretting.
3. Velg to av tre skjermer, med og uten hovedskjermen. Koble fra valgte skjermer, koble dem til igjen, bytt hovedskjerm og vekk maskinen fra hvilemodus. Kontroller at ingen vinduer blir utilgjengelige.
4. Prøv ulik skalering, en skjerm til venstre for hovedskjermen, fullskjerm, systemstatusfelt og låst radbytte. Kontroller arbeidsområdet på hver skjerm og at Windows-linjene kommer tilbake når QuickBar avsluttes.

## English

The Windows 11 24H2 x64 VM ran build 26100.3775 with one 1920 × 1080 display. Automated routing checks used simulated display names. The VM could not exercise simultaneous physical taskbars.

- `tests/Verify.ps1` covered all three Windows button modes, a main display listed second, overrides, disconnected displays, button order, row moves, languages, settings and hashes.
- `tests/Windows.ps1` used local native windows with duplicate titles, no title, a hidden owner, an explicit taskbar button and minimized state. It checked both languages and themes, duplicate pinning, shortcut targets and closing the intended window.
- A separate mouse test on a locked sample bar moved the button labeled Paint left of Brave and then into an empty row. Neither drag triggered a click. Both menu themes were inspected visually. Explorer selected the correct executable in a test folder.
- Both executables were built and version-checked. The installed copy in the VM was left in place.

### Outstanding checks on a multi-display PC

1. Disable taskbars on all displays in Windows and use **Follow Windows taskbar settings**. Then enable all Windows taskbars and choose **Main display only** in QuickBar. Both cases should show every window on one main bar, including windows minimized on the second display.
2. Cycle through all three Windows button modes while QuickBar runs. Move windows across displays and verify button placement, activation and restore.
3. Select two of three displays with and without the primary. Disconnect the chosen displays, reconnect them, change the primary and resume from sleep. Verify all windows stay reachable.
4. Check mixed scaling, negative monitor coordinates, full screen, notification area and locked row moves. Verify work areas and native taskbar restoration on exit.
