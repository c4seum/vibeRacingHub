# vibeRacingHub: notities voor Claude

Overkoepelende Windows-app voor racetools die niet in vibeRacingOverlays horen. De gebruiker (c4seum) spreekt **Nederlands**: antwoord in het Nederlands.

**Status: planfase.** Er is nog geen applicatiecode. Begin pas met bouwen als de gebruiker een keuze heeft gemaakt uit `docs/plan.md`, hoofdstuk 9. Leg gemaakte keuzes daar vast, met datum.

## Voorstel (nog niet gekozen)
- Mengvorm: lichte planners als modules in één WPF-app; dashboard, overlay en liveries als eigen processen.
- `vibeRacingOverlays.Data` als git-submodule op een vaste releasetag.

## Vaste grenzen
- **De overlay werkt altijd zonder Hub.** De overlay kent de Hub niet. De Hub leest of schrijft nooit `settings.json` van de overlay.
- **Geen kopie van `vibeRacingOverlays.Data`.** Verbeteringen aan telemetrie of rekenwerk gaan in de repository van de overlay. Bewerk nooit bestanden in de submodule vanuit dit project.
- **Lage FPS-belasting.** Lees alleen telemetrie als een onderdeel die nodig heeft. Gebruik `SourceMode.IRacing` buiten demo's: `Auto` levert zonder iRacing een nagemaakte race.
- **iRacing:** vraag nooit om een iRacing-wachtwoord. Toon, bewaar en verstuur geen namen of customer-ID's van anderen zonder hun toestemming. Geen scraping. Zie `docs/plan.md`, hoofdstuk 7, en controleer de bronnen opnieuw voordat je iets met de data-API bouwt.
- **Geen definitieve huisstijl.** Die volgt later uit de nieuwe UI-stijl van vibeRacingOverlays. Gebruik tot die tijd neutrale kleuren op één centrale plek.
- Neem ideeën over van andere apps, geen code, logo's, afbeeldingen of teksten.

## Repository
- Privé. Publiek maken beslist alleen de gebruiker.
- Commits als `c4seum <c4seum@users.noreply.github.com>`, nooit met een persoonlijk e-mailadres.
- Geen persoonsgegevens, geheimen, teambestanden of beelden van andere apps committen. Gebruik verzonnen namen in voorbeelden ("Rijder A").
- Eén commit per afgeronde wijziging. Push of tag alleen als de gebruiker daarom vraagt.
