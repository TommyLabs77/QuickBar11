# QuickBar 11 – Få tilbake den klassiske oppgavelinjen fra Windows 10

Savner du oppgavelinjen fra Windows 10? QuickBar 11 er et gratis alternativ med åpen kildekode til den nye oppgavelinjen i Windows 11. Det er laget for deg som savner fleksibiliteten og funksjonene i den klassiske oppgavelinjen.

Du får flere rader med åpne vinduer og en egen hurtigstartlinje med kompakte snarveisikoner. Du kan tilpasse oppsettet og styre lyd, nettverk og varsler direkte fra systemstatusfeltet.

[Siste utgave](https://github.com/TommyLabs77/QuickBar11/releases/latest) · [English](README.md) · [Endringslogg](CHANGELOG.md) · [MIT-lisens](LICENSE)

![QuickBar 11 med tre vindusrader over én snarveirad](docs/images/taskbar.png)

QuickBar 11 gir åpne vinduer **én til seks rader**. Snarveiene har én egen rad nederst som standard. Programmet skjuler Windows-oppgavelinjen midlertidig og viser den igjen når du avslutter.

## Kom i gang

Du trenger **Windows 11 x64** (bygg 22000 eller nyere), Windows Utforsker og .NET Framework som følger med Windows 11. Kjør én utgave om gangen med vanlige brukerrettigheter.

| Nedlasting | Bruk |
| --- | --- |
| [QuickBar11-Setup.exe](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/QuickBar11-Setup.exe) | Installer for din Windows-konto. Velg norsk eller engelsk i installasjonsprogrammet. |
| [QuickBar11-Portable.exe](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/QuickBar11-Portable.exe) | Lagre den portable filen på et fast sted og start den direkte. |
| [SHA256SUMS.txt](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/SHA256SUMS.txt) | Sammenlign kontrollsummen med oppføringen for samme filnavn og versjon. |

**Verken installasjonsprogrammet eller den portable filen er digitalt signert.** Windows SmartScreen kan vise en advarsel. Last ned fra prosjektets utgivelsesside. Du kan beregne kontrollsummen ved å kjøre `Get-FileHash .\QuickBar11-Setup.exe -Algorithm SHA256` i PowerShell i nedlastingsmappen.

Høyreklikk på Start eller en tom del av linjen for å åpne **QuickBar 11-innstillinger** eller avslutte. **Automatisk** gir bokmål på norsk Windows, også når Windows bruker nynorsk. Andre visningsspråk gir engelsk. Velg **Norsk** eller **English** og trykk **Lagre** for å overstyre dette. Språkvalget i installasjonsprogrammet gjelder bare installasjonen.

## Vinduer og snarveier

- Klikk på knappen til det aktive vinduet for å minimere det. Klikk igjen for å hente det tilbake. Dette fungerer også når PowerShell kjører som administrator og QuickBar har vanlige brukerrettigheter. Høyreklikk for flere valg.
- Dra en vindusknapp over en annen for å endre rekkefølgen. Hvis Brave står først og Paint står etterpå, kan du dra Paint til venstre over Brave. Du kan også dra knappen ned på en tom rad. Rekkefølgen beholdes når du bytter vindu, minimerer eller endrer innstillingene, så lenge vinduene og QuickBar er åpne.
- Hvert vindu har sin egen knapp, også når flere vinduer har samme tittel. Radene fylles normalt fra venstre mot høyre. Knappene blir smalere når alle radene er fulle.
- Høyreklikk på en vindusknapp for å se menyen. **Åpne filplassering** markerer programfilen i Utforsker. **Lukk vindu** lukker bare dette vinduet. Klikk på programnavnet for å vise vinduet. **Skift + høyreklikk** gir også tilgang til Aktiver, Minimer, Maksimer og Gjenopprett.
- **Tema for vindusmenyen** følger systemtemaet i Windows som standard. Du kan også velge **Lyst** eller **Mørkt**. Noen beskyttede apper begrenser tilgang til programfilen. Da kan **Åpne filplassering** være utilgjengelig.
- Dra programmer, filer, mapper eller snarveier fra Utforsker til snarveiraden. Dra ikoner for å endre rekkefølgen. Bruk musehjulet ved plassmangel.
- Høyreklikk på et ikon for å åpne filplasseringen eller velg **Fjern snarvei**. Snarveien sendes til papirkurven. Originalen beholdes.
- Velg **Åpne snarveimappe** for å håndtere `.lnk`, `.url` og `.appref-ms` i Utforsker. Endringer vises automatisk.
- QuickBar viser aktive systemstatusikoner direkte, også dem Windows vanligvis legger bak overløpspilen. De små ikonene fordeler seg på kompakte rader etter antall ikoner og høyden på linjen. Du trenger ikke slå på noe i innstillingene.
- Dra et ikon i systemstatusfeltet over et annet for å bytte plass, eller slipp det i en ledig rute. QuickBar husker rekkefølgen etter omstart.
- Klikk, dobbeltklikk eller høyreklikk på et programikon for å bruke programmets egne funksjoner. Lyd og nettverk åpner hurtiginnstillingene i Windows. Høyreklikk for å åpne de enkelte menyene. Du finner også Bluetooth og QuickBar-innstillinger ved ikonene.
- Klokken viser klokkeslett, ukedag og dato. Bjellen ytterst til høyre åpner varsler. Høyreklikk på bjellen for å åpne varslingsinnstillingene.
- Tilpass ikonstørrelse, høyde, bakgrunnsfarge og dekkevne. Du kan også slå på fremdriftsvisning og oppstart ved pålogging.

![Mørk vindusmeny](docs/images/window-menu-nb.png) ![Høyreklikkmenyen på engelsk med valg for snarveier og oppgavelinje](docs/images/shortcuts.png)

QuickBar har én knapp per åpent vindu, uansett om Windows kombinerer knapper for samme program. Tre separate nettleservinduer gir tre knapper. Faner inne i ett nettleservindu deler én knapp.

## Flere skjermer

QuickBar følger automatisk Windows-innstillingene for oppgavelinjen. Endringer i Windows trer i kraft mens QuickBar kjører. Tidligere skjermvalg i QuickBar overstyrer ikke lenger Windows.

- Når Windows bare viser oppgavelinjen på hovedskjermen, viser QuickBar alle vinduer der, også minimerte vinduer fra andre skjermer.
- Når Windows viser oppgavelinjen på alle skjermer, følger QuickBar også valget for hvor knappene skal vises. Det kan være på alle skjermer, på hovedskjermen og skjermen med vinduet, eller bare på skjermen med vinduet.

[Se teststatus for flere skjermer](docs/testing-1.7.1.md).

## Tilpass og lås oppsettet

Velg **Lås opp**. Dra overkanten opp for å legge til vindusrader eller ned for å fjerne dem. Du kan også velge **Antall vindusrader** i innstillingene. Standardvalget er to. QuickBar husker antallet og tilpasser tidligere lagrede høyder til nærmeste hele rad.

Når du drar, beholder knappene, teksten og ikonene samme høyde. Snarveiraden blir liggende på samme sted, og Start holder seg midt på linjen i høyden. Hvis du velger større ikoner i innstillingene, kan radhøyden øke for å gi dem plass.

Dra et loddrett håndtak for å justere kanten på området. Hold **Skift** inne og dra for å flytte et innsnevret område sidelengs. Dra håndtaket til det andre området for å bytte plass på vindusområdet og snarveiene. Dobbeltklikk for full bredde.

**Lås oppgavelinjen** skjuler håndtakene og streken ved Start. Størrelse og plassering låses. Du kan fortsatt flytte vindusknapper og redigere snarveier. Oppsett og låsestatus lagres automatisk.

![Innstillinger på engelsk med språkvalg og tilpasning av utseende](docs/images/settings.png)

## Oppdatering, avinstallasjon og gjenoppretting

Avslutt QuickBar før oppdatering. Kjør det nye installasjonsprogrammet eller erstatt den portable EXE-filen. Begge utgaver bruker de samme filene uansett språkvalg.

| Plassering | Innhold |
| --- | --- |
| `C:\QuickBar11-Snarveier` | Snarveier. Mappen beholder det opprinnelige navnet på begge språk. |
| `%LOCALAPPDATA%\QuickBar11\settings.xml` | Språk, oppsett, ikonrekkefølge og brukerinnstillinger. |
| `%LOCALAPPDATA%\QuickBar11\QuickBarRestore.exe` | Hjelpeprogram for gjenoppretting som pakkes ut ved start. |

Ta sikkerhetskopi av snarveimappen og innstillingsfilen sammen. Snarveienes mål må fortsatt være tilgjengelige. Den portable utgaven skriver også disse filene. **Start ved pålogging** bruker Run-nøkkelen for gjeldende Windows-bruker.

Avslutt QuickBar og avinstaller via **Innstillinger → Apper → Installerte apper**. Ved portabel bruk slår du av **Start ved pålogging**, avslutter og sletter EXE-filen. Snarveier og innstillinger beholdes.

QuickBar ber Windows om venstrejustering mens programmet kjører. Hjelpeprogrammet gjenoppretter tidligere justering og viser Windows-linjen hvis QuickBar stopper uventet. Unngå å avslutte begge prosessene samtidig. Hvis linjen forblir skjult, start QuickBar på nytt og velg **Avslutt QuickBar 11**.

## Kjente begrensninger

- Linjen ligger nederst på skjermen. Flere skjermer deler oppsett, med avstander tilpasset tilgjengelig bredde. Flere skjermer, ulik skalering og spill i eksklusiv fullskjerm er i begrenset grad testet.
- Systemstatusfeltet avhenger av Utforsker og Windows-versjonen. Programmer som ikke registrerer ikonet på nytt når QuickBar starter, kan trenge en omstart. Beskyttede programmer og programmer som kjører som administrator, kan blokkere klikk. Kjør QuickBar som vanlig bruker. Automatisk skjuling i Windows kan påvirke plasseringen.
- Fremdrift krever et synlig felt som støtter Windows UI Automation. QuickBar undersøker ett vindu hvert tredje sekund. Funksjonen kan slås av.
- Utforsker kan ikke slippe filer på QuickBar når programmet kjører som administrator. Brukerkontoen må ha skrivetilgang til snarveimappen. Legg bare til snarveier du stoler på.
- Windows-dialoger, vindustitler og filnavn følger sine egne språkinnstillinger.

## Bygg og test

Bruk 64-biters Windows PowerShell på Windows 11 med .NET Framework-kompilatoren og [Inno Setup 6](https://jrsoftware.org/isinfo.php) med norsk oversettelse. Denne utgaven ble bygd med 6.7.3. Kjør følgende i prosjektmappen.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Verify.ps1
powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Windows.ps1
```

Bygget skriver begge EXE-filene og kontrollsummene til `dist`. Bruk `-PortableOnly` for bare den portable filen eller `-InnoCompiler` med stien til `ISCC.exe`. Testene kontrollerer språk, innstillinger, skjermfordeling, knapperekkefølge og kontrollsummer. Den siste kommandoen oppretter kortvarige testvinduer og tester menyvalg med en midlertidig snarveimappe.

Test systemstatusfeltet med `powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Tray.ps1` mens QuickBar kjører med samme konto og rettigheter. La musen stå i ro. Testen oppretter midlertidige ikoner, klikker på dem og flytter musepekeren tilbake. [Se testresultater for v1.8.0](docs/testing-1.8.0.md).

Du kan legge til et språk ved å kopiere [Languages/en.txt](Languages/en.txt) og registrere språket i [Localization.cs](Localization.cs), språkvelgeren i [QuickBar.cs](QuickBar.cs) og [setup.iss](setup.iss). Behold nøklene og linjeskiftene. Språkfilene bygges inn i EXE-filen.

## Lisens

QuickBar 11 er utviklet av **TommyLabs77** og utgitt under [MIT-lisensen](LICENSE). Installasjonsprogrammet er laget med [Inno Setup](https://jrsoftware.org/isinfo.php) av Jordan Russell og Martijn Laan. Inno Setup og Windows-komponenter beholder sine egne lisenser.
