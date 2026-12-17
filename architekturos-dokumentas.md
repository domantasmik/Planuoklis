# Planuoklis: architektūros dokumentas (III etapas)

Planuoklis yra savaitės planuotojas keliems klientams. Klientas yra vienas žmogus su savo darbo erdve: nustatymais, fiksuotais užsiėmimais, užduotimis ir įpročiais. Pagrindinis modulis išdėsto užduotis ir įpročius laisvame laike pagal griežtąsias taisykles, o tai, kas netilpo, pateikia su priežastimi. Sistema veikia kaip REST API „Docker“ konteineryje.

## 1. Sistemos sandara

```mermaid
flowchart LR
  K[Klientas<br/>curl arba kita programa] -->|HTTP užklausa<br/>su prisijungimu| F
  subgraph C[Docker konteineris]
    F[TenantAuthorizationFilter<br/>kas jungiasi ir ar gali] --> E[API galiniai taškai<br/>Program.cs]
    E --> S[Paslaugos<br/>PlanService, TaskService,<br/>SettingsService, BacklogService]
    S --> R[JsonClientRepository<br/>vieno kliento failas]
    S --> P[Planner]
    P --> G[GreedyAlgorithm]
    G --> H[Griežtosios taisyklės<br/>HR3 ... HR12]
  end
  R --> D[(data/kliento_id.json<br/>prijungtas aplankas)]
```

| Komponentas | Atsakomybė | Kodas |
|---|---|---|
| TenantAuthorizationFilter | Kiekvienai užklausai patikrina slaptažodį ir ar adrese nurodytas klientas yra prisijungęs klientas. Jei ne, grąžina 401 arba 403 | [Auth/TenantAuthorizationFilter.cs](src/Planuoklis.Api/Auth/TenantAuthorizationFilter.cs) |
| API galiniai taškai | HTTP užklausą paverčia paslaugos kvietimu, o rezultatą atsakymu. Logikos neturi | [Program.cs](src/Planuoklis.Api/Program.cs) |
| Paslaugos | Plano sudarymas, užduoties pridėjimas, nustatymai, įvestų duomenų peržiūra. Kiekviena dirba tik su jai perduota saugykla | [Services/](src/Planuoklis.App/Services/) |
| JsonClientRepository | Skaito ir rašo vieno kliento failą. Kurį klientą, nustatoma sukuriant, todėl kito kliento failo pasiekti negalima | [JsonClientRepository.cs](src/Planuoklis.App/Storage/JsonClientRepository.cs) |
| Planner | Patikrina įvestį, sukuria laiko tinklelį, sudeda fiksuotus užsiėmimus ir perduoda likusius algoritmui | [Planner.cs](src/Planuoklis.Scheduler/Planner.cs) |
| GreedyAlgorithm | Surikiuoja užduotis ir kiekvienai randa ankstyviausią laisvą laiką, kurį leidžia visos taisyklės | [GreedyAlgorithm.cs](src/Planuoklis.Scheduler/Algorithms/GreedyAlgorithm.cs) |
| Griežtosios taisyklės | Kiekviena atskira klasė atsako, ar blokas gali būti tuo laiku | [Rules/](src/Planuoklis.Scheduler/Rules/) |

**Duomenų kelias.** Įvestis: `GET /clients/testClient1/plan?from=2026-12-14` su prisijungimu `testClient1:test1`.

1. Filtras iškoduoja antraštę `Authorization`, įkelia `data/testClient1.json` ir palygina slaptažodį ([TenantAuthorizationFilter.cs:23](src/Planuoklis.Api/Auth/TenantAuthorizationFilter.cs#L23)). Adrese nurodytas `testClient1` sutampa su prisijungusiu klientu, todėl užklausa leidžiama toliau ([28 eilutė](src/Planuoklis.Api/Auth/TenantAuthorizationFilter.cs#L28)).
2. Galinis taškas apskaičiuoja laikotarpį nuo 2026-12-14 00:00 iki 2026-12-21 00:00 ir sukuria `PlanService` su šio kliento saugykla ir nauju `Planner` ([Program.cs:21-29](src/Planuoklis.Api/Program.cs#L21-L29)).
3. `PlanService` įkelia kliento duomenis ir sudeda nustatymus bei visus įrašus į `ScheduleInput` ([PlanService.cs](src/Planuoklis.App/Services/PlanService.cs)).
4. `Planner` patikrina įvestį, sukuria tinklelį ir pažymi darbą pirmadienį–penktadienį 9:00–17:00 kaip užimtą ([Planner.cs:15-22](src/Planuoklis.Scheduler/Planner.cs#L15-L22)).
5. `GreedyAlgorithm` deda užduotis eilės tvarka. Kiekvienam laikui klausia visų taisyklių ([GreedyAlgorithm.cs:83](src/Planuoklis.Scheduler/Algorithms/GreedyAlgorithm.cs#L83)). `slides` turi baigtis pirmadienį 12:00, o iki tol laisva tik 7:00–9:00, todėl HR9 jį atmeta.
6. Rezultatas grąžinamas JSON formatu:

```json
{
  "blocks": [
    { "id": "work",   "start": "2026-12-14T09:00:00", "end": "2026-12-14T17:00:00" },
    { "id": "report", "start": "2026-12-14T17:15:00", "end": "2026-12-14T20:15:00" },
    { "id": "gym",    "start": "2026-12-14T20:30:00", "end": "2026-12-14T21:30:00" },
    ...
  ],
  "notPlaced": [
    { "id": "slides", "cause": "BlockedByRules", "reasons": ["HR9: must end by its deadline"] }
  ]
}
```

## 2. Projektavimo sprendimas naudotojo veiksme

**Veiksmas:** `testClient1` nustato, kad užduotys turi baigtis iki 20:00, ir paprašo plano. Pagrindinis modulis čia veikia kartu su III etape pridėta taisykle HR12 ir kliento nustatymu.

1. `PUT /clients/testClient1/settings` su `"NoTasksAfter": "20:00:00"` per `SettingsService` įrašo nustatymą tik į `data/testClient1.json`.
2. `GET /clients/testClient1/plan?from=2026-12-14` eina tuo pačiu keliu kaip 1 skyriuje.
3. Algoritmas klausia visų taisyklių, ar ataskaitą galima dėti pirmadienį 17:15–20:15. HR12 atsako „ne“, nes blokas baigiasi po 20:00:

```csharp
public sealed class HR12NoTasksAfter : IHardRule
{
    public string Id => "HR12";
    public string Description => "must end by the no-tasks-after time";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item is not OneTimeFlexible || settings.NoTasksAfter is null)
            return true;

        DateTime latestEnd = DateOnly.FromDateTime(start).ToDateTime(settings.NoTasksAfter.Value);
        return end <= latestEnd;
    }
}
```

4. Darbo dienomis vakare tinkamo laiko nėra, o savaitgalis jau po termino. Ataskaita patenka į netilpusių sąrašą su priežastimis `HR6`, `HR9` ir `HR12`.

**Kodėl taip sudaryta.** Visos taisyklės įgyvendina tą pačią sąsają `IHardRule` ([IHardRule.cs](src/Planuoklis.Scheduler/Rules/IHardRule.cs)), o jų sąrašas yra vienoje vietoje:

```csharp
public static IHardRule[] All() =>
[
    new HR3Window(),
    new HR6Break(),
    new HR8DailyLimit(),
    new HR9Deadline(),
    new HR10Dependencies(),
    new HR11HabitOncePerDay(),
    new HR12NoTasksAfter(),
];
```

Algoritmas konkrečių taisyklių nežino. Jis tik klausia kiekvienos:

```csharp
if (grid.IsFree(start, end) && rules.All(rule => rule.Allows(item, start, end, grid, settings)))
```

Tai atvirumo ir uždarumo principas (SOLID „O“): sistemą galima papildyti nauja taisykle nekeičiant algoritmo ir kitų taisyklių. Išspręsta problema: jei visos sąlygos būtų viename algoritmo metode, kiekviena nauja taisyklė keistų jau patikrintą kodą ir galėtų sugadinti kitas taisykles. Tas pats principas taikomas algoritmui: `Planner` gauna `IPlacementAlgorithm` per konstruktorių ([Planner.cs](src/Planuoklis.Scheduler/Planner.cs)), todėl godųjį algoritmą galima pakeisti kitu nekeičiant `Planner`.

**Paprastesni sprendimai, kuriuos pasirinkau sąmoningai.** API nenaudoja priklausomybių įterpimo konteinerio ir „ASP.NET“ autentifikavimo sistemos. Kiekvienas galinis taškas pats sukuria saugyklą, paslaugą ir planuotoją ([Program.cs](src/Planuoklis.Api/Program.cs)). Objektų nedaug, o taip iš kodo iškart matyti, kad kiekviena užklausa viską kuria iš naujo ir nieko neperima iš ankstesnės.

**Kur atlikčiau pakeitimą ir ką patikrinčiau testu.**

| Pakeitimas | Kur | Testas |
|---|---|---|
| HR12 taikoma ir įpročiams | [HR12NoTasksAfter.cs](src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs): pašalinti sąlygą `item is not OneTimeFlexible` | [HR12NoTasksAfterTests.cs](tests/Planuoklis.Scheduler.Tests/HR12NoTasksAfterTests.cs): įprotis su nustatymu 21:00 persikelia iš pirmadienio 19:30 į antradienį 7:00 |
| Nauja taisyklė, pvz., „įpročiai ne savaitgaliais“ | Nauja klasė `HR13...` aplanke `Rules` ir viena eilutė `HardRules.All()` | Naujas testų failas: įprotis, kuriam laisvas tik šeštadienis, netelpa ir nurodoma `HR13`. Visi ankstesni testai praeina |

## 3. Prisijungimas ir klientų atskyrimas

**Modelis.** Klientas yra vienintelis naudotojo objektas:

```csharp
public sealed record Client
{
    public required string Id { get; init; }        // "testClient1", taip pat failo vardas
    public required string Name { get; init; }
    public string Password { get; init; } = "";      // demonstracijai laikomas atviru tekstu
    public required ClientData Data { get; init; }  // nustatymai ir visi įrašai
}
```

**Kaip serveris tikrina teises.** Kiekviena užklausa siunčia antraštę `Authorization: Basic base64(id:slaptažodis)`. Filtras, kuris taikomas visiems adresams `/clients/{clientId}/...`, atlieka dvi patikras:

```csharp
string? loggedInId = LoggedInClientId(request.Headers.Authorization.ToString());
if (loggedInId is null)
    return Results.Unauthorized();                                   // 401: nėra prisijungimo arba blogas slaptažodis

string requestedId = (string)request.RouteValues["clientId"]!;
if (requestedId != loggedInId)
    return Results.StatusCode(StatusCodes.Status403Forbidden);       // 403: adrese kito kliento ID
```

Tad pakeitus ID adrese, pvz., `testClient1` prisijungus ir kreipiantis į `/clients/testClient2/backlog`, gaunamas 403. Antroji apsauga yra saugykla: ji sukuriama vienam klientui, atmeta ID su ženklais `../` ir atsisako įrašyti kitą klientą ([JsonClientRepository.cs](src/Planuoklis.App/Storage/JsonClientRepository.cs)).

**Rolės.** Atskirų rolių sistemoje nėra. Vienas klientas yra vienas žmogus, todėl jo darbo erdvėje nėra kitų žmonių, kuriems reikėtų kitokių teisių. Leidžiamas ir draudžiamas veiksmas parodomas pagal klientą: užduoties pridėjimą ir nustatymų keitimą serveris leidžia savo darbo erdvėje ir draudžia kito kliento darbo erdvėje.

**Patikrinimas:** [TenantApiTests.cs](tests/Planuoklis.Api.Tests/TenantApiTests.cs) paleidžia tikrą API atmintyje:

| Testas | Rezultatas |
|---|---|
| `Anna_reads_her_own_backlog` | 200 |
| `Wrong_password_or_no_login_gives_401` | 401 |
| `Anna_cannot_read_or_change_jonas_by_changing_the_id_in_the_url` | 403 skaitant ir pridedant užduotį; Jono duomenys nepakito |
| `Annas_setting_changes_only_her_plan` | žr. 4 skyrių |

## 4. Vieno kliento nustatymas

Abiejų klientų planas nuo 2026-12-14 prieš ir po to, kai `testClient1` nustato `NoTasksAfter = 20:00`:

| | testClient1 | testClient2 |
|---|---|---|
| Prieš | `report` pirmadienį 17:15–20:15; netilpo `slides` (HR9) | `studyMath` Pr 8:00–10:00, `studyPhysics` Pr 14:00–16:00, `run` An ir Tr 8:00; netilpusių nėra |
| Po | `report` netilpo (HR6, HR9, HR12); `gym` persikėlė į pirmadienį 17:15; netilpo ir `slides` (HR9) | tas pats planas |

Tas pats patikrinama automatiškai teste `Annas_setting_changes_only_her_plan`: Anos užduotis persikelia iš pirmadienio 19:30 į antradienio 7:00, o Jono lieka pirmadienį 19:30.

## 5. Konteineriai ir API be būsenos

Paleidimas viena komanda iš repozitorijos šaknies: `docker compose up --build`. [Dockerfile](Dockerfile) sukompiliuoja API su .NET SDK atvaizdu ir paleidžia jį su „ASP.NET“ vykdymo aplinka. Konfigūracija ateina iš aplinkos kintamųjų, nurodytų [docker-compose.yml](docker-compose.yml):

```yaml
environment:
  DataFolder: /data              # kur API ieško klientų failų
  ASPNETCORE_HTTP_PORTS: "8080"  # prievadas konteinerio viduje
volumes:
  - ./data:/data
```

API kintamąjį perskaito per „ASP.NET“ konfigūraciją, kuri apima aplinkos kintamuosius: `app.Configuration["DataFolder"]` ([Program.cs:15](src/Planuoklis.Api/Program.cs#L15)).

**Kodėl užklausai nereikia ankstesnės užklausos būsenos.** Pavyzdys: `GET /clients/testClient1/plan?from=2026-12-14`.

- Prisijungimas tikrinamas iš šios užklausos antraštės pagal kliento failą. Sesijų ir slapukų nėra.
- Saugykla, paslauga ir planuotojas sukuriami šiai užklausai ir po atsakymo išmetami. Statinių laukų su duomenimis nėra.
- Visa būsena yra failuose `data/*.json`. Plano rezultatas neišsaugomas, todėl kiekvienas `GET plan` sudaromas iš naujo iš to, kas faile.

Todėl konteinerį galima paleisti iš naujo tarp dviejų užklausų, o du konteineriai su tuo pačiu duomenų aplanku atsakytų vienodai.

## 6. Kokybės atributas: palaikomumas

**Atributas ir tikslas (nepakeisti nuo I etapo):** naują planavimo taisyklę turi būti galima pridėti nekeičiant esamų.

**Sąlygos:** pridedama taisyklė „užduotys nededamos po nustatyto laiko“, laikas nurodomas kliento nustatymuose. Taisyklė pridėta atskiru „git“ pakeitimu (commit), į kurį nepateko joks kitas darbas.

**Sėkmės kriterijus:** naujai taisyklei pakanka vienos naujos klasės su testais ir vienos eilutės taisyklių sąraše. Kitos taisyklės ir planavimo kodas (`Planner`, `GreedyAlgorithm`, `ReasonFinder`) nesikeičia, o visi ankstesni testai praeina.

**Sprendimas:** sąsaja `IHardRule` ir sąrašas `HardRules.All()` (2 skyrius).

**Kaip pakartoti:**

1. `git log --stat --oneline --full-diff -- src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs` parodo, kuriuos failus pakeitė taisyklės pakeitimas.
2. `dotnet test` paleidžia visus testus.

**Faktinis rezultatas:**

| Failas | Pakeitimas |
|---|---|
| `src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs` | naujas, 18 eilučių |
| `tests/Planuoklis.Scheduler.Tests/HR12NoTasksAfterTests.cs` | naujas, 3 testai |
| `src/Planuoklis.Scheduler/Rules/HardRules.cs` | +1 eilutė |
| `src/Planuoklis.Scheduler/Models/Input/Settings.cs` | +3 eilutės: naujas nustatymas `NoTasksAfter` |
| Kitos taisyklės, `Planner`, `GreedyAlgorithm`, `ReasonFinder` | nepakeisti |

Visi 18 ankstesnių testų praėjo nepakeisti, kartu su 3 naujais iš viso 21.

**Palyginimas su tikslu:** tikslas pasiektas. Vienintelis pakeitimas už taisyklės ribų yra naujas laukas `Settings` klasėje. Tai nustatymų duomenys, ne kitos taisyklės ar planavimo logika. I etape bijojau, kad naujas nustatymas pareikalaus keisti duomenų bazės struktūrą. Nustatymai saugomi JSON faile, todėl naujas laukas nereikalauja jokio perkėlimo: senuose failuose jo nėra ir jis perskaitomas kaip tuščias, o tada taisyklė nieko neriboja.

**Kas pakeista nuo I etapo plano:** I etape planavau dar patikrinti, kad pakeitus lanksčių tikslų tvarką planas pasikeičia be kodo pakeitimų. Toks nustatymas nebuvo įgyvendintas, todėl kliento nustatymo poveikis tikrinamas su HR12 nustatymu (4 skyrius).

## 7. Kas pasikeitė nuo I etapo ir kodėl

| I etapo planas | Galutinis sprendimas | Priežastis | Pasekmė |
|---|---|---|---|
| TypeScript, Fastify, React, Vitest | C#, .NET 10, „ASP.NET Core“, xUnit | [ĮRAŠYK priežastį] | Planavimo modulis atskiras projektas be priklausomybių, kaip ir planuota |
| SQLite su darbo erdvės ID kiekvienoje lentelėje | Vienas JSON failas kiekvienam klientui | Paprasčiausias būdas be duomenų bazės serverio; saugykla sukuriama vienam failui, todėl kito kliento duomenų užklausa net negali pasiekti | Netinka daugeliui vienu metu rašančių naudotojų; to kursiniame darbe nereikia |
| Kiekvienos taisyklės nustatymai viename duomenų bazės lauke | Įprastas laukas `Settings` klasėje | JSON neturi fiksuotos struktūros, todėl I etape aprašyta rizika neliko | Nauja taisyklė prideda vieną lauką (6 skyrius) |
| Naudotojo sąsaja su kalendoriumi | REST API ir II etapo konsolė | [ĮRAŠYK priežastį] | Demonstracija vykdoma `curl.exe` užklausomis |
| AI pokalbis per AWS Bedrock | Neįgyvendinta | [ĮRAŠYK priežastį] | Užduotys įvedamos per API arba konsolę |
| Prisijungimas į darbo erdvę | Kiekvienoje užklausoje ID ir slaptažodis (HTTP Basic), rolių nėra | Serveris nelaiko sesijų, o vienam žmogui rolių nereikia | Slaptažodis siunčiamas kiekvienoje užklausoje, todėl realiai naudojant reikėtų HTTPS |

**Kas pasitvirtino.** I etape planavau, kad planavimo modulis nesikreips į saugyklą ir AI. Taip ir liko: projektas `Planuoklis.Scheduler` neturi nuorodų į kitus projektus, o API ir konsolė naudoja tą patį modulį be pakeitimų. Taip pat pasitvirtino I etape nurodyta rizika „ar visas taisykles pavyks tikrinti vienodu būdu“: visos septynios taisyklės, net HR8 ir HR11, kurioms reikia visos dienos plano, įgyvendintos per tą pačią sąsają. Tuo įsitikinau pridėdamas HR12 (6 skyrius).

## 8. AI panaudojimas

**Priemonė:** Claude Code („Anthropic“) „VS Code“ aplinkoje.

**Ką panaudojau:** kodo juodraščius visuose projektuose (planavimo modulis, paslaugos, API, konteinerių konfigūracija), testus, README ir šio dokumento juodraštį.

**Ką atmečiau arba perrašiau ir kodėl:**

| Ką pasiūlė AI | Kodėl atmečiau | Kas liko |
|---|---|---|
| Du objektai: plano rezultatas ir atskiras „iki šiol sudarytas planas“; atskiras padėtų blokų sąrašas šalia tinklelio | Planas pats yra tinklelis, antra kopija nereikalinga | Vienas `Grid` objektas |
| Laiko intervalų sąrašai su persidengimo tikrinimu ir taisyklė „blokai nepersidengia“ | Tinklelyje langelis arba laisvas, arba užimtas, todėl persidengimas neįmanomas | Tinklelis su langeliais, be persidengimo taisyklės |
| Taisyklės „dienos valandose“ ir „ne praeityje“ | Struktūra tai jau užtikrina: langelių už dienos valandų ir prieš plano pradžią nėra | Taisyklės pašalintos |
| Pagalbinės klasės `PlacePartInside`, `FixedExpander`, atskiras praleistų terminų sąrašas, loginis laukas kiekvienai taisyklei | Nereikalingi tarpiniai objektai | Kiekvienas netilpęs įrašas turi priežasčių sąrašą |
| Įspėjimų sąrašas ir datų filtras `PlanService` | Nereikalinga: kitų datų įrašai tinklelyje neužima vietos | Pašalinta |
| Didelio prioriteto užduotis gali priklausyti nuo mažo prioriteto užduoties | Prasmės požiūriu tai neįmanoma | Susietos užduotys turi vieną prioritetą, prieš keičiant naudotojo klausiama |
| Užduočiai su terminu klausiama prioriteto | Terminas reiškia didžiausią prioritetą | Prioriteto nebeklausiama |
| Logika konsolėje | Konsolė tik klausia ir spausdina | Logika perkelta į paslaugas |

**Kaip tikrinau:** testų laukiamus rezultatus apskaičiavau pats ranka (pvz., kad Anos užduotis persikels į antradienį 7:00). Kiekvieną failą peržiūrėjau prieš įkeldamas ir priėmiau tik kodą, kurį galiu paaiškinti. Galutinį variantą patikrinau paleidęs visus 25 testus ir README demonstracijos užklausas veikiančiam konteineriui.

**AI pačioje sistemoje:** nėra. I etape planuotas AI pokalbis neįgyvendintas (7 skyrius).
