# Ontwikkelen

De Hub leest iRacing één keer uit en laat overlays en dashboards daarop draaien, elk op een eigen tabblad. Waarom het zo is opgezet, staat in het [plan](plan.md).

Bouwen vraagt de .NET 8-SDK en de submodules: `git submodule update --init`.

## Release en DEV

| | Release | DEV |
|---|---|---|
| Voor | Iedereen | Alleen deze pc |
| Bouwen | Tag pushen, GitHub bouwt | `.\publish-dev.ps1` |
| Overlays en dashboards erin | De releases in `external` | De werkmappen naast deze repository: `..\vibeRacingOverlays\app` en `..\vibeRacingDashboards` |
| Instellingen van de Hub | `%APPDATA%\vibeRacingHub` | `%APPDATA%\vibeRacingHub-dev` |
| Instellingen van de onderdelen | `vibeRacingOverlays`, `vibeRacingDashboards` | `vibeRacingOverlays-dev`, `vibeRacingDashboards-dev` |
| Te herkennen aan | Versienummer in de titelbalk | "vibeRacingHub DEV", in oranje |
| Team en Liveries | Niet zichtbaar | Zichtbaar als "Planned" |

- `publish-dev.ps1` maakt "vibeRacingHub DEV" in het Startmenu. Draait die al, dan wordt hij netjes afgesloten en opnieuw gestart.
- Een gewone build (`dotnet run -c Release --project src/vibeRacingHub`) is ook een DEV-versie. Ontbreken de werkmappen, dan gebruikt hij de submodules.
- Release en DEV kunnen naast elkaar geïnstalleerd zijn en draaien.
- **Elk onderdeel werkt ook los**, als eigen programma met dezelfde instellingen. Draait het al los, dan toont de tegel "Move to the Hub".

De plaatjes en het icoon maakt het programma zelf: `vibeRacingHub.exe --pictures MAP`. Test een echt venster met `--data MAP`, dan blijven je instellingen onaangeraakt.

**Melding van een nieuwe versie:** alleen een release kijkt op GitHub. Bekijk de melding in een DEV-versie met `--update-feed BESTAND`, met daarin `{ "tag_name": "v2099.1.1", "html_url": "https://github.com/c4seum/vibeRacingHub/releases" }`. De controle zelf (`UpdateCheck`, `UpdateWatch`) staat in de repository van de overlay.

Testen:

```powershell
dotnet run -c Release --project tests/vibeRacingHub.Tests
```

Staat er nog een Hub open die uit de bouwmap is gestart, gebruik dan `-c Debug`.

## Een release maken

Eerst de onderdelen, dan de Hub. Een Hub met een onderdeel dat geen release is, wordt geweigerd.

1. Maak zo nodig releases van de overlay en de dashboards.
2. Zet de submodules erop: `git -C external/vibeRacingOverlays checkout v2026.52.1` en hetzelfde voor `external/vibeRacingDashboards`.
3. Vraag het volgende nummer op (jaar.week.versie): `..\vibeRacingOverlays\app\tools\next-version.ps1 -Root .`
4. Zet in `CHANGELOG.md` de kop met dat nummer en de datum onder `## [Unreleased]`.
5. Draai de tests, commit en push.
6. `git tag v2026.52.1` en `git push origin v2026.52.1`. GitHub bouwt de installer en de zip.

## FPS per widget meten

Opent de widgets van de overlay een voor een op je linkermonitor en meet wat elk kost, terwijl jij rijdt. Dubbelklik op `Widgettest.cmd`, of start:

```powershell
.\Widgettest.cmd
```

- **Wanneer je wilt**, ook online en midden in een race. Het programma leest iRacing alleen uit. Rijd gewoon door; in de garage wacht de meting.
- **Duur:** drie rondes, samen ongeveer 24 minuten rijden. Stop eerder met `Ctrl+C`: wat gemeten is, blijft bewaard. Na elke ronde staat er een tussenstand.
- **Zet de FPS-begrenzing van iRacing uit.** Een begrenzing verbergt het verlies.
- **Je eigen overlay** en instellingen blijven zoals ze zijn. De test opent eigen widgets met de standaardinstellingen.
- **Lezen van het resultaat:** elke widget wordt vergeleken met lege stukken ervoor en erna op dezelfde plek van de baan. Is het verlies kleiner dan de marge, dan is het niet van toeval te onderscheiden.
- **Resultaten** komen in `metingen`. Andere opties: `.\Widgettest.cmd --help`.

## FPS meten: overlay en dashboard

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

