# Plan vibeRacingHub

Opgesteld op 22 december 2026. De gebruiker koos dezelfde dag om met het dashboard te beginnen; de eerste versie daarvan is gebouwd. De overige keuzes in [hoofdstuk 9](#9-open-keuzes) zijn nog open.

## 1. Samenvatting

- **Vorm:** een mengvorm. Eén Hub-venster met lichte planners en rekenhulpen erin. De overlay, liveries en het dashboard draaien als eigen programma's die de Hub start.
- **Eerst het dashboard**, daarna programma's starten, startprofielen, brandstof vooraf berekenen en iRating berekenen. Zonder server, account of iRacing-login.
- **Telemetrie:** de Hub gebruikt `vibeRacingOverlays.Data` rechtstreeks uit de repository van de overlay, vastgezet op een release. Er komt geen kopie.
- **Dashboard op een vierde monitor:** een gewoon venster in een eigen proces. Een browserversie voor tablet of telefoon kan later.
- **Team en planning:** eerst lokaal, met bestanden en tekst om te delen. Live delen vraagt een server en komt pas als het lokaal bevalt.
- **iRacing-login valt voorlopig af:** iRacing geeft op dit moment geen nieuwe client-ID's uit voor de data-API.

## 2. Schets van het hoofdscherm

![Schets van het hoofdscherm](schets-hoofdscherm.svg)

De schets toont het eindbeeld van het startscherm, niet versie 0.1. Kleuren en vormen zijn neutraal. De Hub kan later de nieuwe UI-stijl van vibeRacingOverlays overnemen.

## 3. Ideeën

Omvang is relatief: **S** is een los scherm of rekenhulp, **M** heeft eigen opslag en meerdere schermen, **L** is een project op zich.

| Idee | Voor wie | Wat het oplevert | Omvang | Benodigde data | Voorstel |
|---|---|---|---|---|---|
| **Programma's starten met profielen** | Iedereen | Eén klik voor alles wat bij een race hoort, per situatie een eigen set | S | Paden op deze pc | 0.1 |
| **Brandstof vooraf** | Endurance- en sprintrijders | Startbrandstof, aantal stops en marge voordat je instapt | S | Raceduur, rondetijd, verbruik en tankinhoud, met de hand | 0.1 |
| **iRating-berekening** | Iedereen die op rating rijdt | Verwachte winst of verlies per eindpositie | S | Eigen iRating, aantal auto's, SOF. De formule staat al in `RatingMath` | 0.1 |
| **Checklist voor de race** | Iedereen | Niets vergeten: setup, brandstof, spraakchat | S | Eigen lijst | 0.2 |
| **Stintplanner** | Endurancerijders | Wie rijdt wanneer, met pitstops en eindtijd | M | Brandstof vooraf, stoptijd, rijders | 0.2 |
| **Eventplanning** | Teamleiders | Agenda met tijdzones, taken en agenda-export (`.ics`) | M | Met de hand ingevoerd | 0.2 |
| **Teammanagement** | Teamleiders | Rijders, beschikbaarheid en rol per event | M lokaal, L live | Zelfgekozen namen, met toestemming | 0.2 lokaal |
| **Dashboard vierde monitor** | Rijders met een extra scherm | Alles in beeld zonder het racebeeld te bedekken | L | Live telemetrie | **Eerst**, in aanbouw |
| **Sessielogboek** | Iedereen | Eigen rondetijden en verbruik per auto en circuit; vult de planners vanzelf | M | Live telemetrie van de eigen auto | 0.4 |
| **Setup-vergelijking** | Rijders die setups testen | Verschillen naast elkaar, met notities | M | Setup-export van iRacing of setup-info uit de sessie, eerst te onderzoeken | 0.4 |
| **Back-up van iRacing-instellingen** | Iedereen | Besturing en beeldinstellingen terugzetten na een update of nieuwe pc | S | Eigen bestanden in `Documenten\iRacing` | 0.4 |
| **Live teamdeling** | Endurance-teams | Brandstof en stint van de rijder zien, "box deze ronde" sturen | L | Server en toestemming per rijder | Na 1.0 |
| **Seizoensplanner** | Rijders met meerdere series | Welke weken en circuits, wat je nog mist | M | Data-API, nu niet beschikbaar; anders handwerk | Wachten |

Uitgebreide analyse van rijtelemetrie, zoals bochten naast elkaar leggen, staat er bewust niet in. Dat is een product op zich.

Het **sessielogboek** is het idee met het meeste effect op de rest: brandstof, stints en setups worden beter zodra de Hub je eigen gemeten waarden kent.

### Past vibeRacingLiveries erin?

Ja, als programma dat de Hub start. Niet als module:

- Het is gebouwd met Electron, React en TypeScript; de overlay en de voorgestelde Hub met WPF en C#.
- Het heeft een eigen proces, eigen instellingen en een eigen koppeling met Claude.
- Er is nu alleen een ontwikkelversie (`npm run dev`). Er moet eerst een geïnstalleerde of draagbare versie komen. Dat is werk in die repository.

## 4. Architectuur

### Opties

| | A. Losse apps met launcher | B. Alles als module in één app | **C. Mengvorm (aanbevolen)** |
|---|---|---|---|
| Techniek | Elke tool een eigen exe | Eén WPF-app | WPF-Hub met lichte modules, plus losse processen voor live onderdelen |
| Samenhang | Laag: elk zijn eigen data en venster | Hoog | Hoog voor planning, los waar dat veiliger is |
| Als iets vastloopt | Alleen die tool | Alles, ook het dashboard | Planner kan de Hub meenemen; overlay en dashboard rijden door |
| Installatie en updates | Veel installers | Eén | Eén Hub, plus de bestaande installers |
| Elke kleine tool | Zwaar: eigen project, exe en venster | Licht | Licht |
| Liveries | Past | Past niet zonder herbouw | Past |

**Aanbeveling: C.** De planners delen rijders, events en verbruik en horen dus bij elkaar. Alles wat tijdens het rijden draait, krijgt een eigen proces.

**Regel om te kiezen:** gebruik je het tijdens het rijden, of heeft het een andere techniek? Dan een eigen proces. Anders een module.

### Techniek

- **C# en WPF**, net als de overlay. Dat maakt hergebruik van code en later van de UI-stijl mogelijk.
- **.NET 10** voor de Hub. De ondersteuning van .NET 8 is op 10 november 2026 gestopt; .NET 10 loopt tot november 2028 ([Microsoft](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/)). Een .NET 10-app kan de huidige `vibeRacingOverlays.Data` (`net8.0-windows`) gebruiken. Op deze pc staat nu alleen de .NET 8-SDK, dus het dashboard is voorlopig voor .NET 8 gebouwd. Overstappen is één regel per project.
- **Geen pluginsysteem.** Modules zijn gewone klassen achter één kleine interface. Plugins van derden zijn pas zinvol als iemand erom vraagt.

```
src/
  vibeRacingHub.Core        gegevens en rekenwerk: events, stints, brandstof (zonder UI, met tests)
  vibeRacingHub.App         hoofdvenster, modules, programma's starten
  vibeRacingHub.Dash        dashboard als eigen exe (gebouwd)
external/
  vibeRacingOverlays        git-submodule op een vaste releasetag
```

### Gedeelde telemetrie zonder kopie

`vibeRacingOverlays.Data` is er geschikt voor: een los project zonder UI, dat niets van de overlay-app gebruikt.

| Manier | Voordeel | Nadeel |
|---|---|---|
| Bestanden kopiëren | Direct klaar | Loopt uit elkaar. **Niet doen.** |
| **Git-submodule op een releasetag** | Werkt nu, zonder iets aan de overlay te wijzigen | Haalt de hele repository binnen; bijwerken is een bewuste stap |
| Eigen pakket (NuGet) | Netste scheiding, met versienummers | Extra release-stap; de overlay-repository moet het pakket gaan maken |
| De overlay stuurt data naar de Hub | Eén lezer | De Hub werkt dan niet zonder overlay. **Niet doen.** |

**Aanbeveling:** begin met de submodule en stap over op een pakket als bijwerken vaak werk kost. Afspraken:

1. Een verbetering aan `Data` gaat altijd in de repository van de overlay, nooit in de Hub.
2. De Hub wijst naar een releasetag en wordt bewust bijgewerkt. De bouwcontrole laat zien of er iets breekt.
3. Overlay en dashboard lezen elk zelf het gedeelde geheugen van iRacing. Alleen lezen, dus dat kan naast elkaar.

Drie punten uit de huidige code:

- `SourceMode.Auto` start een **nagemaakte race** als iRacing niet draait. De Hub moet `SourceMode.IRacing` gebruiken, anders komen verzonnen ronden in het logboek.
- `FuelTracker` meet per proces. Start je het dashboard halverwege, dan heeft het een ander gemiddelde dan de overlay. Toon daarom over hoeveel ronden is gemeten.
- Toerental, versnelling, gas, rem, banden, vlaggen en pitgegevens zitten sinds 22 december in `Data`, maar nog in geen release (de laatste is v1.5.0). De submodule staat daarom op commit `9a3ba18` van `main`. Zet hem op de eerstvolgende releasetag.
- Het schakeltoerental van de auto ontbreekt nog in `Data`. Het dashboard gebruikt nu het hoogste toerental dat het zelf heeft gezien.

De telemetrie draait alleen als een onderdeel die nodig heeft. Een open Hub met alleen de planner leest niets.

### Installatie en updates

- **Eigen installatie per programma**, per gebruiker en zonder beheerdersrechten, zoals de overlay nu.
- De Hub vindt de overlay via de bestaande Windows-registratie (map en versie). Bij een draagbare versie wijst de gebruiker de exe aan.
- **Versie 0.1:** een script maakt een lokale testversie. Nog geen installer.
- **Vanaf 1.0:** probeer [Velopack](https://docs.velopack.io/getting-started/csharp), dat installer en automatische updates levert. Het alternatief is de `Setup` van de overlay algemener maken. Die staat nu vast op één programma.
- **Updates van een privé-repository:** de updatecontrole van de overlay werkt alleen met openbare releases. Zolang de Hub privé is, installeer je updates met de hand. Bouw nooit een GitHub-sleutel in de app in. Later kan de broncode publiek worden, of alleen een aparte repository met releases.
- De Hub meldt later ook een nieuwe versie van de overlay en opent de releasepagina. De overlay bijwerken blijft een keuze van de gebruiker.

### Als er iets vastloopt

| Wat valt uit | Gevolg | Aanpak |
|---|---|---|
| Fout in een planner | Melding in die module; de rest werkt door | Fouten per module opvangen, loggen en direct opslaan bij elke wijziging |
| De Hub zelf | Overlay, dashboard en andere programma's draaien door | Onafhankelijk starten; de Hub sluit ze niet mee af |
| Het dashboard | Alleen dat scherm | De Hub start het opnieuw, maximaal drie keer |
| De overlay | Alleen de widgets | De Hub toont "gestopt" met een startknop |
| Een planner die blijft hangen | Het Hub-venster reageert niet | Zwaar werk buiten de UI. Een module kan de Hub nog steeds meenemen: dat is de prijs van modules in één app |

Instellingen en events volgen het vangnet van de overlay: dagelijkse back-ups, een leesbare foutmelding en nooit stil terugvallen op standaardwaarden.

### Programma's starten

- Per programma: naam, exe, argumenten, volgorde, wachttijd en "alleen starten als het nog niet draait".
- Een startprofiel is een set programma's, bijvoorbeeld "Endurance" of "Oefenen".
- De Hub stopt alleen programma's die de gebruiker aanwijst, en vraagt ze netjes te sluiten. Geforceerd afsluiten kan iemands werk weggooien.
- Alleen programma's die de gebruiker zelf heeft toegevoegd. Een geïmporteerd profiel start nooit iets zonder bevestiging.

## 5. De overlay blijft zelfstandig

1. De overlay weet niet dat de Hub bestaat. Er komt geen verplichte koppeling in.
2. Eigen installer, eigen updates en eigen instellingen blijven.
3. De Hub gebruikt alleen wat de overlay nu al biedt:
   - starten; een tweede start toont het venster dat al open is;
   - netjes afsluiten met het bestaande signaal `Local\vibeRacingOverlays-exit-<proces-id>`.
4. De Hub leest of schrijft `settings.json` van de overlay niet.
5. Bij elke Hub-release: verwijder de Hub en controleer dat de overlay start, tekent en zijn layouts heeft.

Wil de Hub later een layout kiezen, dan krijgt de overlay daarvoor een eigen, optionele opdracht. Dat is dan ook zonder Hub bruikbaar.

## 6. Onderdelen in detail

### Dashboard op een vierde monitor

| | **Gewoon venster (aanbevolen)** | Browser op dezelfde pc | Browser op tablet of telefoon |
|---|---|---|---|
| Belasting van de race-pc | Naar verwachting het laagst | Extra browserproces, tekent ook op de race-pc | Alleen data versturen |
| Installatie | Zit in de Hub | Lokale webserver en browser | Webserver, netwerktoegang en firewall |
| Vertraging | Laag | Laag | Afhankelijk van wifi |
| Geschikt voor OBS | Vensteropname | Ja | Niet van toepassing |

**Aanbeveling:** een gewoon, ondoorzichtig WPF-venster in een eigen proces. Het hoeft niet doorzichtig over het spel te liggen, dus het kan eenvoudiger tekenen dan de overlay. Voeg de browserversie pas toe als er vraag naar is, en dan standaard uit en alleen op het eigen netwerk met een koppelcode.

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
- Het tekenwerk van de overlay zit nog in de overlay-app zelf. Het dashboard tekent daarom zijn eigen, eenvoudige blokken. Later kan de nieuwe UI-stijl worden overgenomen.

**Stand op 22 december 2026:** de drie pagina's werken met de demo, liggend en staand. Schermkeuze, een ontbrekend scherm en onleesbare instellingen zijn getest op een pc met twee schermen. In de demo gebruikt het dashboard ongeveer 5% van één processorkern op 2560 x 1440. Nog niet getest: met iRacing zelf, met vier schermen, en een scherm dat tijdens het rijden wegvalt.

**FPS-impact:** nog niet gemeten; elk extra venster kost iets. Dus meten voordat het standaard aan staat:

- Tekstblokken op 10 Hz, toerental en pedalen op 20 Hz, alleen hertekenen bij verandering. Zo is het gebouwd.
- Meet dezelfde replay of AI-race drie keer met en drie keer zonder dashboard. Noteer gemiddelde FPS en de 1% laagste.
- Voorstel voor de grens: niet meer dan 1% verlies gemiddeld en geen zichtbare haperingen.
- Test ook een vierde monitor met een andere verversingssnelheid dan de drie raceschermen.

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

| Versie | Inhoud | Klaar als |
|---|---|---|
| **0.1** | Hoofdvenster, programma's en startprofielen, brandstof vooraf, iRating-berekening | Je start je hele race-opstelling met één klik en controleert een brandstofberekening met een echte race |
| **0.2** | Events, teamleden, stintplanner, checklist, delen als tekst en bestand | Een endurance is volledig in de Hub gepland en via chat gedeeld |
| **0.3**, naar voren gehaald | Dashboard op extra monitor | De FPS-meting blijft binnen de afgesproken grens |
| **0.4** | Sessielogboek, daarna setup-vergelijking en back-up van instellingen | De planner vult je eigen verbruik in |
| **1.0** | Installer, updates, definitieve UI-stijl | Een ander kan de Hub zonder hulp installeren |
| **Daarna** | Server voor teams, browserdashboard, data-API | Alleen als er vraag is en de regels het toelaten |

- 0.1 gebruikt uit `Data` alleen de iRating-formule.
- De volgorde is nu: dashboard, dan 0.1 en 0.2. Het dashboard start los, tot het hoofdvenster er is.

## 9. Open keuzes

1. ~~Wat komt als eerste?~~ Gekozen, zie onder.
2. **Akkoord met de mengvorm?** Voorstel: ja, met C#, WPF en .NET 10. Het dashboard is een eigen programma en past in elke vorm; dit moet vaststaan voordat het hoofdvenster wordt gebouwd.
3. Taal van de Hub: Nederlands zoals liveries, Engels zoals de overlay, of beide.
4. Welke programma's horen in je eerste startprofiel?
5. Rijd je endurance met een vast team, en waar overleggen jullie? Dat bepaalt hoe delen moet werken.
6. Vierde monitor: grootte, resolutie, liggend of staand.
7. Blijft de Hub privé, wordt hij publiek, of komen alleen de releases publiek? Dit bepaalt of automatische updates kunnen.
8. Wil je op termijn een server beheren, met de kosten en verantwoordelijkheid uit hoofdstuk 6?

**Gemaakte keuzes**

| Datum | Keuze |
|---|---|
| 22-12-2026 | Het dashboard komt als eerste, vóór de starter en de planner |
