# vibeRacingHub: notities voor Claude

Centraal Windows-programma voor racetools: leest iRacing één keer uit en draait overlays en dashboards als tabblad. De gebruiker (c4seum) spreekt **Nederlands**: antwoord in het Nederlands.

**Status: Hub met tabbladen, overlays en dashboards** (gekozen op 23-12-2026). Begin pas aan een ander onderdeel als de gebruiker dat kiest uit `docs/plan.md`, hoofdstuk 9. Leg gemaakte keuzes daar vast, met datum.

## Opbouw
- `src/vibeRacingHub`: de Hub. `Modules.cs` = één gedeelde lezer (`SharedData`) en per onderdeel een klasse; dat is de enige plek die onderdelen kent. `Hub.cs` = welke aan staan. `HubWindow.cs` = tabbladen en de startpagina, met kleuren en stijlen van de editor van de overlay (`Bg`, `Card`, `PrimaryButton`, ...). `Pictures.cs` = maakt de plaatjes en iconen in `Pictures` (`--pictures MAP`).
- `external/vibeRacingOverlays` en `external/vibeRacingDashboards`: submodules, altijd op een releasetag: die komen in de release van de Hub. Een DEV-build gebruikt in plaats daarvan de werkmappen `../vibeRacingOverlays/app` en `../vibeRacingDashboards`. Werk aan een onderdeel gebeurt in de eigen repository.
- `Directory.Build.props`: kiest tussen werkmappen (DEV) en submodules (release), en geeft iedereen dezelfde kopie van de overlay. Nooit twee kopieën van `Data` in één programma.
- `tests/vibeRacingHub.Tests`: gewoon programma zonder pakketten. Draai na elke wijziging `dotnet run -c Release --project tests/vibeRacingHub.Tests`.
- `tools/vibeRacingHub.FpsTest`: FPS-meting met iRacing (uitleg in `README.md`). Sluit en start de overlay van de gebruiker, dus draai hem niet zelf terwijl iRacing open is. Test met `--overlay EXE` achter het testprogramma: die start een kopie met een eigen instellingenmap.
- `tools/vibeRacingHub.WidgetTest` (`Widgettest.cmd`): FPS per widget tijdens het rijden. Opent zelf widgets op de linkermonitor en raakt de overlay van de gebruiker niet aan. Bouw of test niets zwaars terwijl hij meet.
- Code en commentaar in het Engels. **Teksten op het scherm in het Engels: kort en gewoon, geen reclametaal en niet als een AI** (gebruiker, 23-12-2026). Uitvoer van tests en meetprogramma's is Nederlands.
- Test een echt venster met `--data MAP`, dan blijven de instellingen van de gebruiker onaangeraakt.

## Release en DEV (gebruiker, 23-12-2026)
- Anderen installeren de **release**; de gebruiker rijdt met **DEV** (`publish-dev.ps1`). In de DEV-Hub draaien altijd DEV-onderdelen, in een release alleen releases. Dat geldt voor elk onderdeel. Uitleg en stappen: `docs/ontwikkelen.md`.
- Versies zijn `vJAAR.WEEK.VERSIE` met de ISO-week, bijvoorbeeld v2026.52.1. Het volgende nummer: `..\vibeRacingOverlays\app\tools\next-version.ps1 -Root .`
- **Team en Liveries staan alleen in DEV.** Overlays en Dashboards hebben de tag Beta tot de gebruiker anders kiest.
- Zet elke zichtbare wijziging in `CHANGELOG.md` onder Unreleased (Engels): dat worden de releasenotities.
- Start de DEV-Hub via het Terminal-paneel: programma's die Claude zelf start, zien een kopie van `%APPDATA%`.

## Vaste grenzen
- **Onderdelen werken altijd zonder Hub** en kennen de Hub niet. Hun instellingen leest en schrijft alleen hun eigen code, ook als ze in de Hub draaien. Nooit twee programma's tegelijk op dezelfde instellingen.
- **Geen kopie van `vibeRacingOverlays.Data`.** Verbeteringen aan telemetrie of rekenwerk gaan in de repository van de overlay. Bewerk nooit bestanden in een submodule vanuit dit project.
- **Zo min mogelijk FPS-verlies is de belangrijkste eis** (gebruiker, 23-12-2026) en gaat boven uiterlijk en gemak. Zie `docs/plan.md`, "FPS en programmeertaal". Geen webtechniek voor iets dat tijdens het rijden draait. Lees alleen telemetrie als een onderdeel die nodig heeft. Gebruik `SourceMode.IRacing` buiten demo's: `Auto` levert zonder iRacing een nagemaakte race.
- **iRacing:** vraag nooit om een iRacing-wachtwoord. Toon, bewaar en verstuur geen namen of customer-ID's van anderen zonder hun toestemming. Geen scraping. Zie `docs/plan.md`, hoofdstuk 7, en controleer de bronnen opnieuw voordat je iets met de data-API bouwt.
- **Vormgeving:** de Hub volgt de editor van vibeRacingOverlays, de dashboards volgen de widgetstijlen Klasse en Focus (gebruiker, 23-12-2026). Gebruik hun kleuren en stijlen, verzin geen eigen.
- Neem ideeën over van andere apps, geen code, logo's, afbeeldingen of teksten.

## Repository
- Openbaar sinds 23-12-2026 (gebruiker). Alles wat je commit is voor iedereen te lezen, ook dit bestand en het plan.
- Commits als `c4seum <c4seum@users.noreply.github.com>`, nooit met een persoonlijk e-mailadres.
- Geen persoonsgegevens, geheimen, teambestanden of beelden van andere apps committen. Gebruik verzonnen namen in voorbeelden ("Rijder A").
- Eén commit per afgeronde wijziging. Push of tag alleen als de gebruiker daarom vraagt.
