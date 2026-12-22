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

## Plaats naast de andere projecten

| Project | Waarvoor | Relatie met de Hub |
|---|---|---|
| [vibeRacingOverlays](https://github.com/c4seum/vibeRacingOverlays) | Widgets over het beeld tijdens het rijden | De Hub kan het starten. Het blijft volledig werken zonder Hub. |
| vibeRacingLiveries (privé) | Liveries maken met Claude | De Hub kan het starten zodra er een geïnstalleerde versie is. |

vibeRacingHub is een onafhankelijk hobbyproject en hoort niet bij iRacing.
