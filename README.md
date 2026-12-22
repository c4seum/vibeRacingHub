# vibeRacingHub

Eén startpunt voor racetools rond iRacing die niet in een overlay horen: programma's starten, races plannen, teamindeling en een dashboard voor een extra monitor.

> **Status:** in aanbouw. Een eerste dashboard werkt met een demo; het is nog niet met iRacing zelf getest. Het plan is nu een centrale Hub met een tegel per onderdeel en meerdere dashboards. Er is nog geen installer.

- [Plan](docs/plan.md): architectuur, ideeën, regels van iRacing, fasering en open keuzes
- [Schets van het hoofdscherm](docs/schets-hoofdscherm.svg)

## Dashboard

Pagina's voor race, kwalificatie en pit, liggend en staand. De pagina wisselt vanzelf. Auto's staan er met startnummer, positie en klasse, nooit met een naam.

Bouwen en starten vraagt de .NET 8-SDK en de submodule:

```powershell
git submodule update --init
dotnet run -c Release --project src/vibeRacingHub.Dash -- --demo
```

Zonder `--demo` wacht het dashboard op iRacing. Rechtsklik kiest het scherm en de pagina. Toetsen: `F11` volledig scherm, `0` automatisch, `1` race, `2` kwalificatie, `3` pit.

Testen: `dotnet run -c Release --project tests/vibeRacingHub.Tests`. Alle pagina's als afbeelding: `--snapshot MAP`.

## FPS meten

Meet hoeveel FPS de overlay en het dashboard kosten: niets aan, alleen de overlay, alleen het dashboard en allebei. Drie rondes in wisselende volgorde, samen ongeveer 13 minuten.

1. Zet de FPS-begrenzing in de grafische opties van iRacing tijdelijk uit. Een begrenzing verbergt het verlies.
2. Start de overlay met je gewone widgets en sluit een eigen dashboard.
3. Open een AI-sessie op je eigen pc die minstens 20 minuten duurt. Stap in en blijf stilstaan in de pitbox.
4. Start de meting, klik op iRacing en raak muis en toetsenbord niet meer aan.

```powershell
dotnet run -c Release --project tools/vibeRacingHub.FpsTest
```

- **Stoppen** kan met `Ctrl+C`. De overlay wordt daarna altijd weer gestart, met zijn hoofdvenster geminimaliseerd. Sluit het venster van de meting niet met het kruisje: dan gebeurt dat niet.
- **Online** weigert het programma te meten. Het leest iRacing alleen uit en verstuurt niets.
- **Haperingen** worden gemeten als NVIDIA FrameView op de pc staat. Windows vraagt daarvoor één keer om beheerdersrechten. Zeg je nee, dan geeft iRacing alleen de gemiddelde FPS.
- **Geen replay:** daarin verbergen de meeste widgets zich, dus dan lijkt de overlay te licht.
- **Resultaten** komen in `metingen`. Andere opties: `-- --help`.

Stilstaan in de pitbox geeft een eerlijke vergelijking tussen de vier standen, maar niet de FPS van een volle startronde.

## Plaats naast de andere projecten

| Project | Waarvoor | Relatie met de Hub |
|---|---|---|
| [vibeRacingOverlays](https://github.com/c4seum/vibeRacingOverlays) | Widgets over het beeld tijdens het rijden | De Hub kan het starten. Het blijft volledig werken zonder Hub. |
| vibeRacingLiveries (privé) | Liveries maken met Claude | De Hub kan het starten zodra er een geïnstalleerde versie is. |

vibeRacingHub is een onafhankelijk hobbyproject en hoort niet bij iRacing.
