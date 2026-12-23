# vibeRacingHub

Het centrale programma voor racetools rond iRacing. De Hub leest iRacing één keer uit en laat overlays en dashboards daarop draaien, elk op een eigen tabblad.

> **Status:** in aanbouw. De Hub werkt met overlays en dashboards, maar is nog niet tijdens een echte race getest. Er is nog geen installer.

- [Plan](docs/plan.md): architectuur, ideeën, regels van iRacing, fasering en open keuzes
- [Schets van het hoofdscherm](docs/schets-hoofdscherm.svg)

## De Hub

![De startpagina van de Hub](docs/hub.png)

| Tabblad | Wat je er doet |
|---|---|
| **Home** | Onderdelen aan- en uitzetten, en zien wat iRacing doet |
| **Overlays** | De widgets van [vibeRacingOverlays](https://github.com/c4seum/vibeRacingOverlays) indelen en instellen |
| **Dashboards** | De dashboards van [vibeRacingDashboard](https://github.com/c4seum/vibeRacingDashboard) openen en een scherm geven |

Bouwen en starten vraagt de .NET 8-SDK en de submodules:

```powershell
git submodule update --init
```

```powershell
dotnet run -c Release --project src/vibeRacingHub
```

- **Elk onderdeel werkt ook los**, als eigen programma met dezelfde instellingen. Draait het al los, dan toont de tegel "Move to the Hub".
- **Welke widgets je ziet:** een gewone build gebruikt dezelfde instellingen als de DEV-versie van de overlay (`%APPDATA%\vibeRacingOverlays-dev`). Met `-p:ReleaseBuild=true` gebruikt de Hub de widgets van je geïnstalleerde versie. Draait er nog een overlay van voor deze verbouwing, sluit die dan eerst zelf: de Hub kan dat bij oudere versies niet.
- **Tijdens het rijden** kun je de Hub minimaliseren. Sluit je hem, dan sluiten de widgets en dashboards ook.

De plaatjes en iconen maakt het programma zelf: `vibeRacingHub.exe --pictures MAP`.

Testen: `dotnet run -c Release --project tests/vibeRacingHub.Tests`.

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

## Bijbehorende projecten

| Project | Waarvoor | Relatie met de Hub |
|---|---|---|
| [vibeRacingOverlays](https://github.com/c4seum/vibeRacingOverlays) | Widgets over het beeld tijdens het rijden | Tabblad in de Hub. Werkt ook volledig zonder. |
| [vibeRacingDashboard](https://github.com/c4seum/vibeRacingDashboard) (privé) | Dashboards op extra schermen | Tabblad in de Hub. Werkt ook volledig zonder. |
| vibeRacingLiveries (privé) | Liveries maken met Claude | Eigen programma, nog niet gekoppeld. |

vibeRacingHub is een onafhankelijk hobbyproject en hoort niet bij iRacing.
