# vibeRacingHub: notities voor Claude

Overkoepelende Windows-app voor racetools die niet in vibeRacingOverlays horen. De gebruiker (c4seum) spreekt **Nederlands**: antwoord in het Nederlands.

**Status: het dashboard is in aanbouw** (gekozen op 22-12-2026). Begin pas aan een ander onderdeel als de gebruiker dat kiest uit `docs/plan.md`, hoofdstuk 9. Leg gemaakte keuzes daar vast, met datum.

## Opbouw
- `src/vibeRacingHub.Dash`: het dashboard, een eigen WPF-programma (`vibeRacingDash.exe`). `Blocks.cs` = de blokken, `Pages.cs` = welke pagina en de indeling, `Screens.cs` = schermkeuze, `Theme.cs` = alle kleuren.
- Een blok leest zijn waarden in `Read` en tekent alleen opnieuw als die veranderen. Houd dat zo: rond waarden af op wat je ziet.
- `external/vibeRacingOverlays`: submodule. Staat nu op een commit van `main`, omdat de telemetrie die het dashboard nodig heeft nog in geen release zit. Zet hem op de eerstvolgende releasetag.
- `tests/vibeRacingHub.Tests`: gewoon programma zonder pakketten. Draai na elke wijziging `dotnet run -c Release --project tests/vibeRacingHub.Tests`, en bekijk `vibeRacingDash.exe --snapshot MAP`.
- `tools/vibeRacingHub.FpsTest`: FPS-meting met iRacing (uitleg in `README.md`). Sluit en start de overlay van de gebruiker, dus draai hem niet zelf terwijl iRacing open is. Test met `--overlay EXE` achter het testprogramma: die start een kopie met een eigen instellingenmap.
- Code en commentaar in het Engels, teksten op het scherm in het Nederlands.
- Test een echt venster met `--data MAP`, dan blijven de instellingen van de gebruiker onaangeraakt.

## Vaste grenzen
- **De overlay werkt altijd zonder Hub.** De overlay kent de Hub niet. De Hub leest of schrijft nooit `settings.json` van de overlay.
- **Geen kopie van `vibeRacingOverlays.Data`.** Verbeteringen aan telemetrie of rekenwerk gaan in de repository van de overlay. Bewerk nooit bestanden in de submodule vanuit dit project.
- **Zo min mogelijk FPS-verlies is de belangrijkste eis** (gebruiker, 23-12-2026) en gaat boven uiterlijk en gemak. Zie `docs/plan.md`, "FPS en programmeertaal". Geen webtechniek voor iets dat tijdens het rijden draait. Lees alleen telemetrie als een onderdeel die nodig heeft. Gebruik `SourceMode.IRacing` buiten demo's: `Auto` levert zonder iRacing een nagemaakte race.
- **iRacing:** vraag nooit om een iRacing-wachtwoord. Toon, bewaar en verstuur geen namen of customer-ID's van anderen zonder hun toestemming. Geen scraping. Zie `docs/plan.md`, hoofdstuk 7, en controleer de bronnen opnieuw voordat je iets met de data-API bouwt.
- **Geen definitieve huisstijl.** Die volgt later uit de nieuwe UI-stijl van vibeRacingOverlays. Gebruik tot die tijd neutrale kleuren op één centrale plek.
- Neem ideeën over van andere apps, geen code, logo's, afbeeldingen of teksten.

## Repository
- Privé. Publiek maken beslist alleen de gebruiker.
- Commits als `c4seum <c4seum@users.noreply.github.com>`, nooit met een persoonlijk e-mailadres.
- Geen persoonsgegevens, geheimen, teambestanden of beelden van andere apps committen. Gebruik verzonnen namen in voorbeelden ("Rijder A").
- Eén commit per afgeronde wijziging. Push of tag alleen als de gebruiker daarom vraagt.
