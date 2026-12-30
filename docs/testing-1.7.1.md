# QuickBar 11 v1.7.1 · Teststatus / Test results

## Norsk

Testet på Windows 11 24H2 x64 i en VM med én skjerm på 1920 × 1080.

- Oppdaterte fra 1.7.0 og kontrollerte at QuickBar kjørte, at skjermvalgene var fjernet fra innstillingene og at oppstart, øvrige innstillinger og snarveier var bevart.
- Tre vinduer fra samme prosess med identisk tittel fikk tre separate knapper på den installerte linjen. Det tredje vinduet hadde et annet synlig vindu som eier. Alle tre knappene var synlige også under minimering og etter gjenoppretting.
- Kontrollerte høyreklikkmenyen på norsk og engelsk i begge temaer. Testene dekket også rekkefølge, radbytte, filplassering for eldre snarveier og lukking av riktig vindu.
- Simulerte endringer av Windows-innstillingene med tre skjermnavn og hovedskjermen som nummer to. Én linje samlet alle vinduer. Med flere linjer ble alle tre valgene for plassering av knapper testet.

### Gjenstår på en PC med flere skjermer

1. Slå visning av oppgavelinjen på alle skjermer av og på i Windows mens QuickBar kjører. Kontroller at hovedskjermen viser alle vinduer i enkeltskjermmodus, også minimerte vinduer fra skjerm 2.
2. Prøv de tre plasseringene for vindusknapper og endre kombineringsvalget i Windows. Flytt tre vinduer fra samme program mellom skjermene. Hvert vindu skal fortsatt ha egen knapp på de aktuelle linjene.
3. Kontroller bytte av hovedskjerm, frakobling, tilkobling, hvilemodus, ulik skalering, fullskjerm, tilgjengelig arbeidsområde og gjenoppretting av Windows-oppgavelinjene ved avslutning.

## English

Tested in a Windows 11 24H2 x64 VM with one 1920 × 1080 display.

- Upgraded from 1.7.0, verified the running process and confirmed that display overrides were removed while startup, unrelated preferences and shortcuts remained intact.
- Three identically titled windows in one process produced three separate buttons on the installed bar. One window had a visible owner. All three buttons remained visible through minimize and restore.
- Checked both menu languages and themes, button ordering, row moves, legacy shortcut locations and closing the intended window.
- Simulated changes to Windows settings with three display names and the primary listed second. A single bar showed every window. Multiple bars followed each of the three button placement modes.

### Outstanding physical display checks

1. Toggle taskbars on all displays in Windows with QuickBar running. With a main bar only, verify that all windows appear there, including those minimized on another display.
2. Change Windows button placement and combining settings. Move three windows of the same app between displays. Check for separate buttons on each applicable bar.
3. Check primary display changes, disconnect and reconnect, sleep and resume, mixed DPI, full screen, work areas and native taskbar restoration on exit.
