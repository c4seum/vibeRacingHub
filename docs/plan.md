# Plan vibeRacingHub

Opgesteld op 22 december 2026, bijgewerkt op 23 december: de Hub leest iRacing uit en laat overlays en dashboards daarop draaien, elk op een tabblad. Wat al gekozen is en wat nog open staat, staat in [hoofdstuk 9](#9-open-keuzes).

## 1. Samenvatting

- **Belangrijkste eis:** zo min mogelijk FPS-verlies in iRacing. Bij elke keuze gaat dat voor uiterlijk en gemak ([FPS en programmeertaal](#fps-en-programmeertaal)).
- **Vorm:** één Hub die iRacing één keer uitleest. Overlays en dashboards draaien in de Hub op die gegevens, elk op een eigen tabblad.
- **Los te gebruiken:** elk onderdeel is ook een eigen programma, met dezelfde code en dezelfde instellingen. Het kent de Hub niet.
- **OpenAEC Installer:** het idee van de tegels nemen we over, de code niet ([hoofdstuk 4](#4-architectuur)).
- **Meerdere dashboards**, elk op een eigen scherm.
- **Volgorde:** eerst de Hub met tabbladen en de dashboards (gebouwd), dan installeren (gebouwd) en bijwerken, dan team en planning.
- **Team en planning:** eerst lokaal, met bestanden en tekst om te delen. Live delen vraagt een server en komt pas als het lokaal bevalt.
- **iRacing-login valt voorlopig af:** iRacing geeft op dit moment geen nieuwe client-ID's uit voor de data-API.

## 2. Schets van het hoofdscherm

![Schets van het hoofdscherm](schets-hoofdscherm.svg)

De schets is van vóór de bouw. Zo ziet de Hub er nu uit, in de stijl van de editor van vibeRacingOverlays:

![De startpagina van de Hub](hub.png)

- **Bovenin** staat het startprofiel, met één knop voor alles wat bij die race hoort.
- **Filters** op status (actief, updates) en soort.
- **Elke tegel** heeft een beeld, naam, status, omschrijving, versie en één hoofdknop. Die knop is altijd de logische volgende stap.

| Status van de tegel | Hoofdknop | Ook mogelijk |
|---|---|---|
| Niet geïnstalleerd | Installeren | Kies bestand (draagbare versie) |
| Klaar om te starten | Starten | |
| Actief | Tonen; bij dashboards Beheren | Stoppen |
| Nieuwe versie | Bijwerken | Starten of tonen, wat er past |
| Onderdeel van de Hub | Openen | |
| Binnenkort | Geen | |

## 3. Ideeën

Omvang is relatief: **S** is een los scherm of rekenhulp, **M** heeft eigen opslag en meerdere schermen, **L** is een project op zich.

| Idee | Voor wie | Wat het oplevert | Omvang | Benodigde data | Voorstel |
|---|---|---|---|---|---|
| **Tegels: programma's installeren, starten en bijwerken** | Iedereen | Alles op één plek, met één klik voor alles wat bij een race hoort | M | Catalogus, paden op deze pc | **Stap 1** |
| **Brandstof vooraf** | Endurance- en sprintrijders | Startbrandstof, aantal stops en marge voordat je instapt | S | Raceduur, rondetijd, verbruik en tankinhoud, met de hand | Stap 4 |
| **iRating-berekening** | Iedereen die op rating rijdt | Verwachte winst of verlies per eindpositie | S | Eigen iRating, aantal auto's, SOF. De formule staat al in `RatingMath` | Stap 4 |
| **Checklist voor de race** | Iedereen | Niets vergeten: setup, brandstof, spraakchat | S | Eigen lijst | Stap 4 |
| **Stintplanner** | Endurancerijders | Wie rijdt wanneer, met pitstops en eindtijd | M | Brandstof vooraf, stoptijd, rijders | Stap 4 |
| **Eventplanning** | Teamleiders | Agenda met tijdzones, taken en agenda-export (`.ics`) | M | Met de hand ingevoerd | Stap 4 |
| **Teammanagement** | Teamleiders | Rijders, beschikbaarheid en rol per event | M lokaal, L live | Zelfgekozen namen, met toestemming | Stap 4, lokaal |
| **Dashboards** | Rijders met een of meer extra schermen | Zoveel mogelijk race-informatie zonder het racebeeld te bedekken | L | Live telemetrie | Gebouwd |
| **Sessielogboek** | Iedereen | Eigen rondetijden en verbruik per auto en circuit; vult de planners vanzelf | M | Live telemetrie van de eigen auto | Stap 5 |
| **Setup-vergelijking** | Rijders die setups testen | Verschillen naast elkaar, met notities | M | Setup-export van iRacing of setup-info uit de sessie, eerst te onderzoeken | Stap 5 |
| **Back-up van iRacing-instellingen** | Iedereen | Besturing en beeldinstellingen terugzetten na een update of nieuwe pc | S | Eigen bestanden in `Documenten\iRacing` | Stap 5 |
| **Live teamdeling** | Endurance-teams | Brandstof en stint van de rijder zien, "box deze ronde" sturen | L | Server en toestemming per rijder | Na 1.0 |
| **Seizoensplanner** | Rijders met meerdere series | Welke weken en circuits, wat je nog mist | M | Data-API, nu niet beschikbaar; anders handwerk | Wachten |

Uitgebreide analyse van rijtelemetrie, zoals bochten naast elkaar leggen, staat er bewust niet in. Dat is een product op zich.

Het **sessielogboek** is het idee met het meeste effect op de rest: brandstof, stints en setups worden beter zodra de Hub je eigen gemeten waarden kent.

### Past vibeRacingLiveries erin?

Ja, als programma dat de Hub start. Niet als module:

- Het is gebouwd met Electron, React en TypeScript; de overlay en de voorgestelde Hub met WPF en C#.
- Het heeft een eigen proces, eigen instellingen en een eigen koppeling met Claude.
- Er is nu alleen een ontwikkelversie (`npm run dev`). Tot er een geïnstalleerde of draagbare versie is, kan de tegel niets installeren of starten. Dat is werk in die repository.

## 4. Architectuur

### Gekozen: één Hub met modules die ook los werken

Gekozen door de gebruiker op 23 december 2026. Dit vervangt het eerdere voorstel, waarin alles wat tijdens het rijden draait een eigen programma was.

```
                    iRacing (gedeeld geheugen)
                              │ één keer lezen en rekenen
                   ┌──────────┴──────────┐
                   │   vibeRacingHub     │
                   │  Overzicht (tegels) │
                   ├──────────┬──────────┤
                   │ Overlays │Dashboards│  ← tabbladen, elk een module
                   └──────────┴──────────┘
Los:  vibeRacingOverlays.exe   vibeRacingDashboards.exe   (elk met eigen lezer)
```

| | Eerder voorstel: losse programma's | **Gekozen: modules in de Hub** |
|---|---|---|
| iRacing uitlezen en rekenen | In elk programma | Eén keer |
| Overal dezelfde getallen | Pas met een aparte koppeling | Vanzelf, ook brandstof per ronde en stints |
| Alles in één venster | Nee | Ja, als tabbladen |
| Los te gebruiken | Ja | Ja, met dezelfde code |
| Als iets vastloopt | Alleen dat programma | **Kan alles meenemen**, ook de widgets |

Dat laatste is de prijs. De Hub vangt fouten per onderdeel op en schrijft ze in een logboek, maar een echte crash sluit ook de overlays. Blijkt dat in de praktijk een probleem, dan is los draaien de uitweg.

**Hoe het werkt:**

- Elk onderdeel is een bibliotheek met één ingang: `OverlayModule` in de overlay en `DashboardModule` in het dashboard. Het losse programma is een dun venster om diezelfde ingang.
- De ingang krijgt een lopende `TelemetryService` mee van de Hub, of maakt er zelf een als het programma los draait. Er gaat geen datastroom tussen programma's.
- De Hub zit aan de onderdelen vast in één bestand (`Modules.cs`). Een nieuw onderdeel is daar één klasse erbij.
- **Nooit twee keer tegelijk.** Los en in de Hub gebruiken dezelfde instellingen. Draait een onderdeel al los, dan toont de tegel dat met een knop "Overnemen in de Hub": die sluit het losse programma netjes af en gaat in de Hub verder. Start je het losse programma terwijl de Hub het al draait, dan komt het tabblad naar voren.
- Een onderdeel dat uit staat, kost niets. Staan ze allemaal uit, dan leest de Hub iRacing niet.
- Is de Hub geminimaliseerd, dan zijn alle tabbladen uit het venster en doen ze niets. Widgets en dashboards gaan door.

**Liveries en planners.** De planners worden pagina's in de Hub. vibeRacingLiveries gebruikt een andere techniek en blijft een eigen programma, dat de Hub later kan starten.

### Wat we van de OpenAEC Installer gebruiken

Bekeken op 23 december 2026: de [broncode](https://github.com/OpenAEC-Foundation/openaec-installer) en [releases](https://github.com/OpenAEC-Foundation/openaec-installer/releases) (v2026.51.1). Het programma zelf is niet geïnstalleerd of gestart.

Het is een centraal programma met een tegel per tool. Het ziet via het Windows-register wat geïnstalleerd is, vergelijkt dat met de laatste GitHub-release, en kan installeren, bijwerken en starten.

| | Hun installer gebruiken | Hun code aanpassen | **Zelf bouwen (aanbevolen)** |
|---|---|---|---|
| Onze tegels erin | Nee: de lijst staat vast in hun code en bevat alleen tools van hun website | Ja | Ja |
| Techniek | | Tauri, React en Rust naast onze C# en WPF | C# en WPF, code en stijl deelbaar met de overlay |
| Licentie | | CC BY-SA 4.0: een aangepaste versie die je verspreidt, moet onder dezelfde licentie | Geen verplichtingen |
| Wat wij extra nodig hebben | | Zelf toevoegen | Actief of gestopt zien, stoppen, startprofielen, dashboards per scherm, planners in hetzelfde venster |

**Aanbeveling: zelf bouwen.** Het nuttige deel is klein, en installeren kan onze overlay al bijna helemaal zelf (zie hieronder). Hun logo's, iconen, teksten en kleuren nemen we niet over.

Ideeën die we wel overnemen:

- één hoofdknop per tegel die met de status meegaat, plus filters en "Alles bijwerken";
- eerst downloaden en controleren terwijl het programma open blijft, dan pas vragen om het te sluiten;
- alleen downloaden uit de eigen repository van dat programma, nooit van een ander adres;
- een duidelijke melding als GitHub even geen aanvragen meer toelaat, met de tijd waarop het weer kan.

### Installeren en bijwerken vanuit een tegel

Nog niet gebouwd. Voor programma's die niet in de Hub draaien, komt er één bestand, `catalog.json`, met per programma: naam, omschrijving, repository, naam in het Windows-register en exe. De catalogus zit in de Hub zelf en wordt niet van internet gehaald. Zo kan niemand van buiten een tegel toevoegen die iets installeert.

### Techniek

- **C# en WPF**, net als de overlay. Dat maakt hergebruik van code en later van de UI-stijl mogelijk.
- **.NET 10** voor de Hub. De ondersteuning van .NET 8 is op 10 november 2026 gestopt; .NET 10 loopt tot november 2028 ([Microsoft](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/)). Een .NET 10-app kan de huidige `vibeRacingOverlays.Data` (`net8.0-windows`) gebruiken. Op deze pc staat nu alleen de .NET 8-SDK, dus het dashboard is voorlopig voor .NET 8 gebouwd. Overstappen is één regel per project.
- **Geen pluginsysteem.** Modules zijn gewone klassen achter één kleine interface. Plugins van derden zijn pas zinvol als iemand erom vraagt.

Drie repository's, elk los te bouwen:

| Repository | Wat | Zichtbaarheid |
|---|---|---|
| `vibeRacingOverlays` | Telemetrie en rekenwerk (`Data`), widgets en editor | Openbaar |
| `vibeRacingDashboards` | Alle dashboards. Gebruikt `Data` uit de overlay | Openbaar |
| `vibeRacingHub` | De Hub, de meetprogramma's en dit plan | Openbaar |

De Hub bevat de andere twee als submodule in `external/`. `Directory.Build.props` zorgt dat het dashboard in de Hub dezelfde kopie van de overlay gebruikt als de widgets.

### FPS en programmeertaal

FPS-verlies is de belangrijkste eis. De tekentechniek en hoe vaak je tekent wegen daarbij zwaarder dan de taal: al het rekenwerk in C# kost maar ongeveer 0,24% van één processorkern.

Gemeten op 23 december 2026 met een Ryzen 7 5800X3D en RTX 4070 SUPER, **zonder race**, één keer 20 seconden met één dashboard schermvullend op 2560 x 1440:

| Programma | Eén processorkern | Videokaart |
|---|---|---|
| Dashboard, nagemaakte race | 3,4% (eerder 5 tot 6%) | 1,0% |
| De overlay zoals die toen open stond | 16 tot 18% | 4,6% |

Dit zijn geen FPS-cijfers. Die staan [hieronder](#gemeten-tijdens-het-rijden). De videokaart draait zonder race op een lagere snelheid, dus de percentages kunnen tijdens een race anders zijn. Welke widgets de overlay toen toonde, is niet vastgelegd. Het geeft wel aan waar waarschijnlijk de meeste winst zit: **in de overlay**.

| Onderdeel | Keuze | Waarom |
|---|---|---|
| Telemetrie en rekenwerk | C#, bestaande code | Al heel licht. Herschrijven in C++ of Rust levert hier vrijwel niets op |
| Dashboards | C# met WPF, ondoorzichtig venster | Licht genoeg om mee te beginnen, en de overlay-code past er direct in |
| Dashboards, als de meting tegenvalt | C# met Direct2D | Vervangt alleen het tekenen. Rekenwerk en indeling blijven |
| Hub en planners | C# met WPF | Hoeft tijdens het rijden niets te doen |
| Webtechniek (Electron, Tauri, browser) | Niet voor iets dat tijdens het rijden draait | Start eigen browserprocessen op de race-pc |
| Liveries (Electron) | Blijft zo | Gebruik je niet tijdens het rijden. De Hub zet het niet in een raceprofiel en waarschuwt als het nog open staat |

Regels voor alles wat we bouwen:

1. **Tijdens een race doet het venster van de Hub niets:** geen animaties, geen updatecontrole. Alleen de widgets en dashboards die aan staan, werken.
2. **Alleen tekenen wat verandert**, met een lagere processorprioriteit dan iRacing en nooit doorzichtig als dat niet nodig is.
3. **Eén grens voor alles samen:** overlay, dashboards en Hub, niet per programma. Voorstel: niet meer dan 1% FPS-verlies gemiddeld en geen zichtbare haperingen.
4. **Eerst meten, dan uitbreiden.** Komt een nieuw dashboard boven de grens, dan gaat het niet mee.

### Gemeten tijdens het rijden

Gemeten op 23-12-2026 met `Widgettest.cmd`, in een online training op Paul Ricard. Drie rondes, widgets in hun standaardinstelling op het linkerscherm, over het beeld van iRacing (7680x1440, randloos). Zonder widgets: 103,7 FPS.

| Wat er open stond | FPS-verlies | Processor (één kern = 100%) | Videokaart |
|---|---|---|---|
| Alle widgets samen | **5,5%** (± 0,9) | 13,1% | 2,33% |
| Relative | **2,6%** (± 1,6) | 8,8% | 1,96% |
| Inputs | niet meetbaar | 5,2% | |
| Standings, Track map, Data blocks, Sectors, Fuel calculator, Weather, Delta, Pit rejoin, Corner speed, Fuel delta, Tires, Duel, Car settings | niet meetbaar | | |

"Niet meetbaar" betekent: het verschil valt binnen de meetfout van ongeveer 1,6%. Het is dus geen bewijs dat zo'n widget niets kost.

- **Niet los gemeten:** Faster class, Pit assist, Track rejoin, Radar en Flags. Die hadden op dat moment niets te tonen.
- **Alles samen zat ver boven de voorgestelde grens van 1%.** De oorzaak en de oplossing staan hieronder.
- **Relative** is de enige widget met een meetbaar verlies. Bij vijftien losse metingen kan één uitschieter toeval zijn, maar Relative vraagt ook het meest van processor en videokaart.
- De dashboards zijn daarna apart gemeten, zie onderaan. Overlays en dashboards samen in de Hub nog niet.

**Oorzaak en oplossing (23-12-2026).** Het aantal vensters is het niet: alle widgets stilstaand op het scherm vragen vrijwel niets van de videokaart. Het hertekenen wel. Bij elke verandering tekende de videokaart de hele widget opnieuw, terwijl iRacing juist op de videokaart wacht. Nu tekent de processor de widgets. Om en om gemeten tijdens het rijden, negen keer elk, met alle widgets aan:

| Wie tekent | FPS-verlies | Processor (één kern = 100%) | Videokaart |
|---|---|---|---|
| Videokaart (was) | 4,9% (± 0,8) | 13,5% | ongeveer 1,8% |
| Processor (nu) | **1,1%** (± 0,8) | 15,0% | 0% |

De widgets zien er hetzelfde uit: hooguit 0,12% van de beeldpunten wijkt merkbaar af. Dit geldt voor deze pc, waar de videokaart de FPS bepaalt.

**Dashboards (23-12-2026).** De nieuwe dashboards, elk volledig scherm op het linkerscherm en bovenop iRacing. Negen keer elk, tijdens het rijden in een online training op Paul Ricard met 8 auto's. Zonder dashboard: 104,2 FPS.

| Dashboard | FPS-verlies (± 0,5) | Processor (één kern = 100%) |
|---|---|---|
| Car | -0,4% | 12,8% |
| Driving | -0,6% | 7,9% |
| Track | -0,8% | 6,5% |
| Overview | -0,7% | 5,2% |
| Strategy | -1,1% | 1,5% |
| Standings | -1,2% | 0,8% |
| Overview, getekend door de videokaart | -0,4% | 4,4%, en 0,3% van de videokaart |

- **Geen verlies gemeten.** Min betekent: iets méér FPS dan zonder dashboard, gemiddeld 0,8% (± 0,2). Leeg tegen leeg gaf 0,0% (± 0,15), dus dit is geen toeval. Waarschijnlijk hoeft Windows het stuk iRacing achter het dashboard niet te tonen. Dat is niet los getest.
- **Die winst verbergt wat het tekenen kost.** De dashboards die het meest tekenen, winnen het minst. Het verschil tussen Car en Standings is 0,8%. Op een scherm waar iRacing niet op staat, valt de winst mogelijk weg; verwacht dan hooguit ongeveer 1% verlies. Dat is niet gemeten.
- **Processor of videokaart** maakt voor de FPS geen aantoonbaar verschil. De processor blijft, zoals bij de widgets.
- **Niet gemeten:** een vol veld (Standings tekent dan veel meer), meer dashboards tegelijk en haperingen.
- De vorige, eenvoudigere dashboards gaven hetzelfde beeld: -0,7% (± 0,9).

**Let op:** een dashboard ligt nooit bovenop. Vult iRacing alle schermen, dan verdwijnt het dashboard erachter zodra iRacing voor staat. In de meting is het daarom bovenop gezet.

### Zelfde data als de overlays

iRacing zet zijn telemetrie in gedeeld geheugen. In de Hub leest één `TelemetryService` dat uit, 60 keer per seconde, en maakt daar 20 keer per seconde één overzicht van. Widgets en dashboards lezen allemaal datzelfde overzicht. Het rekenwerk zit in `vibeRacingOverlays.Data`, een los project zonder UI.

**Wat kost dubbel rekenen?** Gemeten op 23 december 2026 op deze pc, met de nagemaakte race van 40 auto's:

| Onderdeel | Belasting van één processorkern |
|---|---|
| Alles volgen en berekenen, 60 en 20 keer per seconde | ongeveer 0,24% |
| Het resultaat (75 kB) 20 keer per seconde als JSON doorgeven, alleen het schrijven | ongeveer 2% |
| Eén dashboard op 2560 x 1440, vooral tekenen | 3 tot 6% |

Het lezen uit het geheugen van iRacing zelf zit hier niet in; dat moet nog met iRacing worden gemeten. Een compacter eigen formaat dan JSON wordt goedkoper, maar elk programma moet het dan ook weer inlezen. Tekenen is het dure deel, niet rekenen.

Daarom draaien de onderdelen in één proces en sturen we niets door tussen programma's: doorsturen kost meer dan het rekenen zelf.

- **Metingen:** circuitvorm, pitverlies, bochtsnelheden en brandstofprofiel bewaart de Hub op de plek waar de overlay ze al bewaart. Het losse dashboard heeft een eigen map en meet dus opnieuw.
- **Verbetering aan `Data`** gaat altijd in de repository van de overlay. Kopiëren doen we niet.
- **De Hub wijst naar een vaste versie** van beide onderdelen en wordt bewust bijgewerkt.

Punten uit de huidige code:

- `SourceMode.Auto` start een **nagemaakte race** als iRacing niet draait. De Hub gebruikt daarom altijd `SourceMode.IRacing`, behalve in een demo.
- De modulevorm van de overlay zit in release v2026.52.1. De submodules staan altijd op een release.
- Het schakeltoerental van de auto ontbreekt nog in `Data`. Het dashboard gebruikt nu het hoogste toerental dat het zelf heeft gezien.

### Installatie en updates

- **Per gebruiker, zonder beheerdersrechten**, zoals de overlay nu.
- **De overlay is er bijna klaar voor.** De release is openbaar, de installer kan stil draaien (`--silent`), meldt zijn map en versie in het Windows-register en kan stil worden verwijderd. Bij een draagbare versie wijst de gebruiker de exe aan.
- **De Hub sluit de overlay eerst zelf netjes af.** De stille installer sluit hem anders geforceerd als hij niet op tijd reageert.
- **Controle van downloads:** GitHub geeft van elk bestand een controlegetal (SHA-256). Klopt dat niet, dan wordt het bestand verwijderd en niets gestart. Dit bewijst dat het bestand gelijk is aan dat op GitHub, niet wie het gemaakt heeft: de installer die ik controleerde (1.4.0) heeft geen digitale handtekening. Windows kan daarom een waarschuwing tonen.
- **Overlays en dashboards zitten in de Hub** en komen met dezelfde installatie mee. Wie alleen de overlay wil, gebruikt de bestaande installer.
- **Bijwerken gebeurt nooit vanzelf** en nooit tijdens een race. De Hub meldt het; de gebruiker klikt.
- **De Hub zelf** heeft een installer en een draagbare versie, gemaakt met dezelfde code als die van de overlay. Hij meldt een nieuwe versie op de startpagina, met een link naar de downloadpagina. De losse dashboards doen hetzelfde in hun lijst.
- **Release en DEV:** anderen installeren de release, met alleen releases van de onderdelen. Op de eigen pc draait DEV, met de werkmappen van de onderdelen en eigen instellingen. Zie [ontwikkelen.md](ontwikkelen.md).
- **Openbare repository's:** downloaden zonder inloggen kan alleen daar. Overlays, Dashboards en de Hub zijn openbaar; liveries is privé. Bouw nooit een GitHub-sleutel in de app in.

### Als er iets vastloopt

| Wat valt uit | Gevolg | Aanpak |
|---|---|---|
| Fout in een planner | Melding in die module; de rest werkt door | Fouten per module opvangen, loggen en direct opslaan bij elke wijziging |
| Fout in een widget, dashboard of tabblad | De rest werkt door | Fouten worden per onderdeel opgevangen en gelogd; een blok dat niet kan lezen, zegt dat zelf |
| De Hub crasht | Widgets en dashboards zijn ook weg | Opnieuw starten zet alles terug zoals het stond. Los draaien voorkomt het |
| Het venster van de Hub blijft hangen | Widgets en dashboards kunnen meehaperen, want ze delen één tekenthread | Zwaar werk buiten de UI houden. Meten of dit speelt; dan kunnen dashboards een eigen thread krijgen |

Instellingen en events volgen het vangnet van de overlay: dagelijkse back-ups, een leesbare foutmelding en nooit stil terugvallen op standaardwaarden.

### Programma's starten

- Per programma: naam, exe, argumenten, volgorde, wachttijd en "alleen starten als het nog niet draait".
- Een startprofiel is een set programma's, bijvoorbeeld "Endurance" of "Oefenen".
- De Hub stopt alleen programma's die de gebruiker aanwijst, en vraagt ze netjes te sluiten. Geforceerd afsluiten kan iemands werk weggooien.
- Alleen programma's die de gebruiker zelf heeft toegevoegd. Een geïmporteerd profiel start nooit iets zonder bevestiging.

## 5. Onderdelen blijven zelfstandig

1. De overlay en het dashboard weten niet dat de Hub bestaat. Er zit geen verplichte koppeling in.
2. Elk heeft een eigen programma met eigen instellingen. De overlay houdt ook zijn eigen installer en updates.
3. De Hub leest of schrijft de instellingen van een onderdeel nooit zelf. Dat doet de code van het onderdeel, ook als het in de Hub draait.
4. Bij elke Hub-release: controleer dat overlay en dashboard ook zonder Hub starten, tekenen en hun instellingen houden.

## 6. Onderdelen in detail

### Meerdere dashboards

Eén module met meerdere vensters, in de repository `vibeRacingDashboards`. Elk venster is een dashboard dat zijn scherm onthoudt. Een lijst met kaarten opent en sluit ze en kiest het scherm.

| Dashboard | Inhoud | Stand |
|---|---|---|
| **Overview** | Stand per klasse, relative, kaart, brandstof, de auto voor en achter je, weer, banden, sectoren en pedalen | Gebouwd |
| **Standings** | Alle klassen met licentie, iRating, tijden, banden en stops; tempo, pitstops en snelste ronden van je klasse | Gebouwd |
| **Strategy** | Brandstof, verbruik per ronde tegen het doel, waar je na een stop terugkomt, tempo van je klasse, eigen ronden, weer en banden | Gebouwd |
| **Track** | Grote kaart, relative, radar, vlaggen, verkeer en bochtsnelheden | Gebouwd |
| **Car** | Versnelling, pedalen, delta, sectoren, bochten, banden, instellingen en rondetijden | Gebouwd |
| **Driving** | Versnelling, toeren, relative, delta, brandstof en verkeer. Wisselt zelf tussen race, kwalificatie en pit | Gebouwd |

- "Gebouwd" betekent: werkt met de nagemaakte race. Wat er in de praktijk van iRacing komt, verschilt per auto en sessie en moet met iRacing worden getest.
- Elke tegel is een widget van vibeRacingOverlays, in de stijl Klasse of Focus. Een verbetering aan een widget komt zo ook op de dashboards. Wat de overlay niet heeft, is van dezelfde bouwstenen gemaakt.
- Zelf een dashboard samenstellen uit tegels kan daarna. De indeling is daar al op gebouwd.
- Geen namen: startnummer, positie en klasse ([hoofdstuk 7](#7-voorwaarden-van-iracing)).

**Wat we van Track Thirty Two ONE leerden.** Bekeken op 23 december 2026, met toestemming van de gebruiker, op het eigen scherm en via de [website](https://www.trackthirtytwo.com/one). Het is een gesloten plug-in voor SimHub. De plug-in leest de sim één keer uit en voedt daarmee al hun dashboards: hetzelfde principe als onze Hub.

| Idee | Bij ons |
|---|---|
| Eén bron voor alle schermen | De Hub |
| Een dashboard per taak in plaats van één vol scherm | Zes dashboards |
| Een groot overzicht voor naast je, een klein dashboard voor bij het stuur | Overview en Driving |
| Zeggen dat er nog gemeten wordt in plaats van een half getal tonen | In elke tegel |

Hun [licentie](https://www.trackthirtytwo.com/eula) verbiedt hergebruik van formules, scripts, indelingen en beelden. We nemen alleen algemene ideeën over. Indeling, berekeningen, teksten en vormgeving zijn van onszelf. Hun bestanden zijn niet geopend.

### Vorm en belasting van een dashboard

| | **Gewoon venster (aanbevolen)** | Browser op dezelfde pc | Browser op tablet of telefoon |
|---|---|---|---|
| Belasting van de race-pc | Naar verwachting het laagst | Extra browserproces, tekent ook op de race-pc | Alleen data versturen |
| Installatie | Zit in de Hub | Lokale webserver en browser | Webserver, netwerktoegang en firewall |
| Vertraging | Laag | Laag | Afhankelijk van wifi |
| Geschikt voor OBS | Vensteropname | Ja | Niet van toepassing |

**Gekozen:** een gewoon, ondoorzichtig WPF-venster. Het hoeft niet doorzichtig over het spel te liggen, dus het kan eenvoudiger tekenen dan de overlay. Voeg de browserversie pas toe als er vraag naar is, en dan standaard uit en alleen op het eigen netwerk met een koppelcode.

**Indeling:** een raster van blokken, liggend en staand. Pagina's voor Race, Kwalificatie en Pit; de pitpagina verschijnt vanzelf in de pitstraat.

```
Race, liggend
┌───────────────┬─────────────────────┬───────────────┐
│ Positie P4    │        3            │ Laatste ronde │
│ Ronde 12 / 32 │      6.840          │ Beste ronde   │
├───────────────┤    184 km/u         ├───────────────┤
│ Voor   +1,8   │                     │ Brandstof     │
│ Achter -0,9   │  gas ▇▇▇▇  rem ▁    │ 17 ronden     │
├───────────────┴─────────────────────┴───────────────┤
│ Relatief: 3 voor en 3 achter      │ Vlag · weer     │
└───────────────────────────────────┴─────────────────┘
```

- Onthoud de monitor als apparaat, niet als "scherm 4". Is hij weg, open dan niets over het racebeeld heen.

**FPS-impact:** [geen meetbaar verlies](#gemeten-tijdens-het-rijden) met één dashboard tegelijk. Regels bij uitbreiden:

- Pedalen en toerental op 20 Hz, tekst op 10 Hz, grote tabellen op 2 Hz, en alleen hertekenen bij verandering. Zo is het gebouwd.
- **De processor tekent, niet de videokaart** (23-12-2026), net als bij de widgets. De dashboards van nu tonen veel meer dan die van de meting hierboven en kostten 0,5 tot 1,3% van de videokaart. Getekend door de processor is dat 0%, voor 3 tot 17% van één processorkern (nagemaakte race, 2560x1440). Tijdens het rijden [kostte het geen meetbare FPS](#gemeten-tijdens-het-rijden).
- Meet met `tools/vibeRacingHub.FpsTest` (uitleg in de [README](../README.md#fps-meten-overlay-en-dashboard)): stilstaand in de pitbox van een AI-sessie, niet in een replay. In een replay verbergen de meeste widgets zich.
- Voorstel voor de grens: niet meer dan 1% verlies gemiddeld en geen zichtbare haperingen.
- Test ook een dashboardscherm met een andere verversingssnelheid dan de drie raceschermen.

> **Let op bij het aansluiten van een vierde monitor.** De overlay noemt drie schermen "Left", "Middle" en "Right", maar vier schermen "Screen 1" tot en met "Screen 4". Volgens de code vindt een widget op "Left" of "Right" zijn scherm dan niet meer en springt hij naar het hoofdscherm. Dit is niet op vier schermen getest. Het moet in de overlay worden opgelost voordat het dashboard zin heeft.

### Teammanagement en planning

| Wat | Lokaal | Server nodig | Account nodig |
|---|---|---|---|
| Events, rijders, stints, brandstof | Ja | | |
| Schema delen als tekst, afbeelding of bestand | Ja | | |
| Afspraken in ieders agenda (`.ics`) | Ja | | |
| Bericht in het eigen Discord-kanaal via een webhook | Ja, de gebruiker maakt zelf de webhook | | |
| Beschikbaarheid zelf invullen vanaf een telefoon | | Ja | Code of account |
| Samen tegelijk bewerken | | Ja | Code of account |
| Live brandstof, stint en "box deze ronde" | | Ja | Code of account |

**Eenvoudige eerste versie zonder server**

1. Eén persoon beheert het event: starttijd met tijdzone, duur, auto en circuit.
2. Rijders krijgen een zelfgekozen naam en blokken waarin ze kunnen rijden.
3. De planner vult stints in op basis van brandstof en rondetijd, en waarschuwt bij gaten, te lange stints en te weinig rijtijd per rijder. De grenzen vul je zelf in volgens het reglement van de race.
4. Delen: "Kopieer als tekst" of een eventbestand. Bij importeren toont de Hub eerst wat er verandert.
5. Tijdens de race vink je stops af; de rest van het schema schuift mee.

Zo'n eventbestand bevat namen en beschikbaarheid. De Hub zegt dat bij het exporteren.

**Later met server**

- **Vorm:** een kleine dienst, bijvoorbeeld Cloudflare Workers met een database.
- **Kosten:** het gratis pakket kent 100.000 verzoeken per dag; betaald begint bij 5 dollar per maand ([Cloudflare](https://developers.cloudflare.com/workers/platform/pricing/)). Planning past daar ruim in. Live delen niet zomaar: een 24-uursrace met één zender en vijf kijkers die elke twee seconden ophalen, is al 259.200 verzoeken. Daarvoor is een blijvende verbinding nodig, met een eigen kostenberekening.
- **Toegang:** begin met een teamcode en versleuteling op de pc's zelf, zonder accounts. Inloggen met Discord kan later. Nooit een iRacing-login delen.
- **Verborgen kosten:** beheer, storingen tijdens een race, misbruik, back-ups en vragen van gebruikers.
- **Privacy:** zodra je gegevens van anderen op een server bewaart, geldt waarschijnlijk de AVG voor jou als beheerder. Reken op een privacyverklaring, zo min mogelijk gegevens, een bewaartermijn, export en verwijderen. iRacing-leden kunnen vanaf 13 jaar oud zijn; houd daar rekening mee.

Niet uitgezocht: welke telemetrie iRacing aan teamgenoten geeft terwijl een ander rijdt. Dat moet blijken uit een echte teamrace, en bepaalt wat live delen oplevert.

## 7. Voorwaarden van iRacing

Gelezen op 22 december 2026. Dit is een samenvatting door een programmeur, geen juridisch advies.

### Login en data-API

- **Nieuwe client-ID's zijn gepauzeerd.** Zonder client-ID kan een nieuwe app de data-API niet gebruiken. iRacing meldt heropening op het forum en in de release notes, zonder datum ([registratie](https://oauth.iracing.com/oauth2/book/client_registration.html), [supportartikel](https://support.iracing.com/support/solutions/articles/31000177790-oauth-client-credentials)).
- **Inloggen met e-mail en wachtwoord via een andere app bestaat niet meer** sinds 9 december 2025. iRacing raadt leden aan hun gegevens nooit aan een andere app te geven ([supportartikel](https://support.iracing.com/support/solutions/articles/31000173894-enabling-or-disabling-legacy-read-only-authentication)).
- **Als het weer opengaat:** een app die je verspreidt, moet de gebruiker laten inloggen op de pagina van iRacing zelf ("authorization code" met PKCE). De variant met wachtwoord is alleen voor een paar vooraf aangemelde gebruikers, dus niet voor een app die je verspreidt ([documentatie](https://oauth.iracing.com/oauth2/book/authorization_code_flow.html), [beperkte variant](https://oauth.iracing.com/oauth2/book/password_limited_flow.html)). Of inloggen kan terugkeren naar een app op de eigen pc, staat niet in de gelezen documentatie.
- **Geen omweg:** de website uitlezen met een script mag niet zonder schriftelijke toestemming ([Conditions of Use](https://iracingstudios.com/legal/conditions-of-use/)). Ook geen client-ID van een andere app lenen.

De lokale telemetrie (SDK) is een aparte weg en heeft geen login nodig.

### Namen en customer-ID's van anderen

iRacing schrijft dat apps van derden de naam of het customer-ID van een lid niet mogen tonen, publiceren of blootstellen, "in any context", zonder uitdrukkelijke en intrekbare toestemming ([artikel, bijgewerkt 9 december 2026](https://support.iracing.com/support/solutions/articles/31000179757)). Er staat geen uitzondering voor tonen op je eigen scherm. Ook staat er dat iRacing geen apps goedkeurt, en dat een technische sleutel geen toestemming is.

Voor de Hub betekent dat:

| Onderdeel | Keuze |
|---|---|
| Teamleden | Zelfgekozen naam, met de hand ingevoerd. Bij delen vraagt de Hub of de rijder akkoord is; verwijderen kan altijd |
| Dashboard | Standaard startnummer, positie en klasse. Geen namen |
| iRating-berekening | Alleen getallen, geen namen |
| Sessielogboek | Alleen eigen ronden. Niets over andere rijders bewaren |
| Customer-ID's | Nergens tonen, bewaren of versturen |

De overlay toont nu wel namen, lokaal. De gebruiker besloot op 30 september 2026 daar nog niets aan te doen. Dit plan verandert dat niet.

### Overige voorwaarden

Uit de [Terms of Use en EULA](https://iracingstudios.com/legal/terms-of-use-eula/), bijgewerkt in oktober 2026:

- Data uit de dienst is van iRacing (4.1). Accounts of wachtwoorden delen mag niet (5.2).
- Software die data "verzamelt" uit de dienst is verboden (6.1e), net als data aan anderen leveren voor iets van waarde (6.1f) en commercieel gebruik (6.3).
- Verbinden mag alleen via wegen die iRacing toestaat, voor persoonlijk en niet-commercieel gebruik (6.5).

**Er blijft dus een grijs gebied**, ook voor de overlay en andere apps: iRacing levert de SDK zelf, maar geeft geen toestemming per app en kan toegang intrekken. Verklein het risico: gratis, lokaal, alleen lezen, geen data van anderen en niets aan iRacing wijzigen. Vraag advies voordat je geld vraagt, donaties koppelt aan functies of live data via een server deelt.

## 8. Fasering

| Stap | Inhoud | Waar | Klaar als |
|---|---|---|---|
| **1. Hub met tabbladen** (gebouwd) | Eén keer uitlezen, overlays en dashboards als tabblad, tegels met aan, uit en overnemen | Hub, overlay | Een race gereden met overlays en dashboards vanuit de Hub, en de losse programma's werken nog |
| **2. Dashboards** (gebouwd) | Overview, Standings, Strategy, Track, Car, Driving | Dashboard | Getest met iRacing, en de FPS-meting blijft binnen de grens |
| **3. Installeren en bijwerken** | Installer voor de Hub (gebouwd), melding van nieuwe versies (gebouwd), startprofielen, andere programma's starten | Hub | Je start alles voor een race met één klik |
| **4. Team en planning** | Events, rijders, stintplanner, brandstof vooraf, iRating, checklist, delen als tekst en bestand | Hub | Een endurance is volledig in de Hub gepland en via chat gedeeld |
| **5. Logboek en beheer** | Sessielogboek, setup-vergelijking, back-up van instellingen | Hub | De planner vult je eigen verbruik in |
| **Versie 1.0** | Installer en updates van de Hub, definitieve UI-stijl | Hub | Een ander kan de Hub zonder hulp installeren |
| **Daarna** | Server voor teams, browserdashboard, data-API | | Alleen als er vraag is en de regels het toelaten |

- Meet na elke wijziging aan widgets of dashboards opnieuw, met de widgettest of de FPS-meting ([README](../README.md)).

## 9. Open keuzes

1. ~~Wat komt als eerste?~~ Gekozen, zie onder.
2. ~~Losse programma's of modules?~~ Gekozen, zie onder.
3. ~~Taal van de Hub?~~ Engels, zie onder.
4. Welke programma's horen in je eerste startprofiel?
5. Rijd je endurance met een vast team, en waar overleggen jullie? Dat bepaalt hoe delen moet werken.
6. Schermen voor de dashboards: hoeveel, welke resolutie, liggend of staand.
7. ~~Blijft de Hub privé?~~ Openbaar, zie onder.
8. Wil je op termijn een server beheren, met de kosten en verantwoordelijkheid uit hoofdstuk 6?

**Gemaakte keuzes**

| Datum | Keuze |
|---|---|
| 22-12-2026 | Het dashboard komt als eerste, vóór de starter en de planner |
| 23-12-2026 | De Hub wordt het centrale programma om overlays, dashboards, team en toekomstige onderdelen aan te sturen, met een tegel per onderdeel |
| 23-12-2026 | Er komen meerdere dashboards met zoveel mogelijk race-informatie |
| 23-12-2026 | Dashboards gebruiken dezelfde data als de overlays |
| 23-12-2026 | Zo min mogelijk FPS-verlies is de belangrijkste eis en gaat boven al het andere |
| 23-12-2026 | Alle onderdelen werken in de Hub als tabblad. De Hub haalt de gegevens binnen en laat overlays en dashboards die gebruiken. Onderdelen blijven ook los te gebruiken; de overlay mag daarvoor worden verbouwd |
| 23-12-2026 | Het dashboard krijgt een eigen repository: `vibeRacingDashboards` |
| 23-12-2026 | Dashboards zijn in het Engels, in gewone korte taal, met de stijlen van de widgets en veel meer informatie. De Hub volgt in het Engels, omdat de overlay dat ook is |
| 23-12-2026 | De Hub krijgt de vormgeving van de editor van vibeRacingOverlays, met een startpagina met banner en tegels naar het idee van OpenAEC |
| 23-12-2026 | Er zijn twee versies: een release die anderen installeren, en een DEV-versie als eigen testomgeving. In een release zitten alleen releases van de onderdelen, in DEV altijd DEV-versies |
| 23-12-2026 | Versienummers zijn `v(jaar.week.versie)`, bijvoorbeeld v2026.52.1. Dat geldt voor alle onderdelen |
| 23-12-2026 | De Hub en de dashboards worden openbaar. De dashboards heten voortaan `vibeRacingDashboards` |
| 23-12-2026 | In de release zijn Team en Liveries nog niet te zien. Overlays en Dashboards krijgen de tag Beta |
