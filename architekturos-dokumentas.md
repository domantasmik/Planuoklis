# Architektūros dokumentas

**Projektas**  Planuoklis: savaitės planuotojas keliems klientams. Sistema išdėsto kliento užduotis ir įpročius laisvame laike pagal griežtąsias taisykles ir parodo, kas netilpo ir kodėl.

## Projektavimas galutinėje sistemoje

**Naudotojo veiksmas**  `testClient1` nustatymuose įrašo „Užduotys ne po: 20:00“ ir sudaro planą nuo 2026-12-14. Ataskaita `report`, kuri buvo pirmadienį 17:15–20:15, nebetelpa. Priežastys: `HR6`, `HR9`, `HR12`.

### Sistemos schema

```mermaid
flowchart LR
    N["Naudotojas"] --> S["Puslapis<br/>index.html"]
    S -->|"GET /clients/testClient1/plan<br/>+ ID ir slaptažodis"| A["ClientController"]
    A -->|"IsLoggedIn(), CanAccess()"| F["AuthService"]
    A --> P["PlanService"]
    P --> R["JsonClientRepository"]
    R --> D[("data/testClient1.json")]
    P -->|"ScheduleInput"| M["Planner"]
    M --> G["GreedyAlgorithm"]
    G -->|"Allows()"| H["Taisyklės HR3–HR12"]
    A -->|"blokai ir netilpę"| S
```

| Komponentas schemoje | Atsakomybė šiame scenarijuje | Vieta galutiniame kode |
| --- | --- | --- |
| Puslapis | Siunčia užklausą, parodo savaitės kalendorių ir netilpusius įrašus | [index.html](src/Planuoklis.Api/wwwroot/index.html), `showPlan`, `drawWeek` |
| AuthService | Kiekvieno controllerio metodo pradžioje tikrina slaptažodį ir ar ID adrese yra prisijungęs klientas | [AuthService.cs](src/Planuoklis.Api/Auth/AuthService.cs), `IsLoggedIn`, `CanAccess` |
| ClientController | Sukuria šio kliento saugyklą, paslaugą ir planuotoją, grąžina JSON | [ClientController.cs](src/Planuoklis.Api/Controllers/ClientController.cs), `Plan` |
| PlanService | Įkelia kliento nustatymus ir įrašus į `ScheduleInput` | [PlanService.cs](src/Planuoklis.App/Services/PlanService.cs), `MakePlan` |
| JsonClientRepository | Skaito tik vieno kliento failą | [JsonClientRepository.cs](src/Planuoklis.App/Storage/JsonClientRepository.cs), `Load` |
| Planner | Tikrina įvestį, kuria tinklelį, sudeda fiksuotus įrašus | [Planner.cs](src/Planuoklis.Scheduler/Planner.cs), `ScheduleWeek` |
| GreedyAlgorithm | Kiekvienai užduočiai ieško ankstyviausio laiko, kurį leidžia visos taisyklės | [GreedyAlgorithm.cs](src/Planuoklis.Scheduler/Algorithms/GreedyAlgorithm.cs), `FirstAllowedStart` |
| HR12NoTasksAfter | Atmeta bloką 17:15–20:15, nes jis baigiasi po 20:00 | [HR12NoTasksAfter.cs](src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs), `Allows` |

**Pasirinkimas ir jo pagrindimas**  Kiekviena taisyklė yra atskira klasė su sąsaja [IHardRule](src/Planuoklis.Scheduler/Rules/IHardRule.cs). Algoritmas taisyklių nežino, tik klausia kiekvienos:

```csharp
if (grid.IsFree(start, end) && rules.All(rule => rule.Allows(item, start, end, grid, settings)))
```

Taisyklių sąrašas yra vienoje vietoje, [HardRules.cs](src/Planuoklis.Scheduler/Rules/HardRules.cs). Tai atvirumo ir uždarumo principas (SOLID „O“): nauja taisyklė pridedama nekeičiant algoritmo ir kitų taisyklių, todėl jų sugadinti negalima.

**Nedidelis pakeitimas ir testas**  HR12 dabar netaikoma įpročiams. Kad būtų taikoma, [HR12NoTasksAfter.cs](src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs) pašalinčiau sąlygą `item is not OneTimeFlexible`. Testas [HR12NoTasksAfterTests.cs](tests/Planuoklis.Scheduler.Tests/HR12NoTasksAfterTests.cs): pirmadienis užimtas 7:00–19:30, nustatymas 21:00, įprotis 120 min. Dabar jis dedamas pirmadienį 19:30, po pakeitimo turi būti antradienį 7:00.

## Pagrindinis kokybės atributas

**Atributas ir įgyvendintas sprendimas**  Palaikomumas: naują taisyklę galima pridėti nekeičiant esamų. Sprendimas: sąsaja `IHardRule` ir sąrašas `HardRules.All()`.

**Pakartojamas bandymas**  Taisyklė HR12 pridėta atskiru pakeitimu `2f38546`. Iš repozitorijos šaknies:

1. `git log --stat --oneline --full-diff -- src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs`
2. `dotnet test`

| Sėkmės kriterijus | Faktinis rezultatas | Išvada ir įrodymas |
| --- | --- | --- |
| Nauja taisyklė = nauja klasė, testai ir viena eilutė sąraše; kitos taisyklės ir planavimo kodas nekeičiami | Pakeisti 4 failai: naujas `HR12NoTasksAfter.cs`, nauji testai, `HardRules.cs` +1 eil., `Settings.cs` +3 eil. (naujas nustatymas) | Pasiekta. 1 komandos išvestis |
| Visi ankstesni testai praeina | 18 ankstesnių ir 3 nauji testai praėjo | Pasiekta. 2 komandos išvestis |

## SaaS veikimas ir paleidimas

**Prisijungimas ir klientų izoliacija**  Kiekviena užklausa siunčia ID ir slaptažodį (HTTP Basic). Kiekvienas `ClientController` metodas pirmiausia kviečia [AuthService.cs](src/Planuoklis.Api/Auth/AuthService.cs): `IsLoggedIn` netenkinus grąžinamas `401` (blogas slaptažodis), `CanAccess` netenkinus `403` (ID adrese nėra prisijungęs klientas). `testClient1` skaitant ir keičiant `/clients/testClient2/...` gautas `403`, `testClient2` duomenys nepakito. Testas: `Anna_cannot_read_or_change_jonas_by_changing_the_id_in_the_url` ([TenantApiTests.cs](tests/Planuoklis.Api.Tests/TenantApiTests.cs)).

**Rolės**  Rolių nėra: vienas klientas yra vienas žmogus. Veiksmas leidžiamas arba draudžiamas pagal klientą: `POST /clients/testClient1/tasks` su `testClient1` prisijungimu grąžina `201`, su `testClient2` prisijungimu `403`.

**Kliento konfigūracija**  `testClient1` nustatymas „Užduotys ne po“ pakeistas į 20:00. Planas nuo 2026-12-14:

| | testClient1 | testClient2 |
| --- | --- | --- |
| Prieš | `report` Pr 17:15–20:15 | `studyMath` Pr 8:00, `studyPhysics` Pr 14:00, `run` An ir Tr 8:00 |
| Po | `report` netilpo (HR6, HR9, HR12) | nepakito |

Testas: `Annas_setting_changes_only_her_plan` ([TenantApiTests.cs](tests/Planuoklis.Api.Tests/TenantApiTests.cs)).

**API užklausa**  `GET /clients/testClient1/plan?from=2026-12-14` prisijungimą ima iš savo antraštės, datas iš adreso, nustatymus ir įrašus iš `data/testClient1.json`. Saugykla, paslauga ir planuotojas sukuriami kiekvienai užklausai, sesijų ir statinių duomenų nėra. Todėl užklausą gali aptarnauti bet kuris procesas su tuo pačiu duomenų aplanku.

**Vietinis paleidimas**  Reikia įjungto „Docker Desktop“ ([README](README.md), „Tools“). Komanda: `docker compose up --build`. [docker-compose.yml](docker-compose.yml) nustato aplinkos kintamuosius `DataFolder` ir `ASPNETCORE_HTTP_PORTS`; numatytoji reikšmė yra [appsettings.json](src/Planuoklis.Api/appsettings.json), o aplinkos kintamasis ją pakeičia. Ją skaito `ClientController` per `IConfiguration`.

## Architektūros dokumentas ir AI

### Kas pasikeitė nuo I etapo ir kodėl

**Pradinis projektas**  [projektavimo-dokumentas.md](projektavimo-dokumentas.md), 5 ir 7 skyriai.

| I etapo planas | Galutinis sprendimas | Pakeitimo priežastis ir pasekmė |
| --- | --- | --- |
| TypeScript, Fastify, React | C#, .NET 10, „ASP.NET Core“ | C# skaitau geriau, todėl galėjau atidžiau peržiūrėti AI sugeneruotą kodą |
| SQLite su darbo erdvės ID | Vienas JSON failas kiekvienam klientui | Paprasčiau, nereikia duomenų bazės. Saugykla sukuriama vienam failui, todėl kito kliento duomenų nepasiekia |
| Taisyklių nustatymai viename duomenų bazės lauke | Laukas `Settings` klasėje | JSON neturi schemos, todėl naujam nustatymui nereikia keisti saugyklos |
| Sąsaja su kalendoriumi, užduočių sąrašu ir pokalbiu | Puslapis su savaitės kalendoriumi, įrašų sąrašu ir nustatymais, be pokalbio | Pokalbiui reikėjo AI (žr. kitą eilutę) |
| AI pokalbis per AWS „Bedrock“ | Neįgyvendinta | Baigėsi AWS kreditai |
| Kokybės bandyme keisti lanksčių tikslų tvarką | Keičiamas HR12 nustatymas | Lanksčių tikslų tvarka neįgyvendinta. Atributas ir tikslas nepakeisti |

### AI panaudojimas

| Įrankis ir užduotis | Kas sugeneruota ir panaudota | Ką atmetėte ar perrašėte ir kodėl | Kaip patikrinote |
| --- | --- | --- | --- |
| Claude Code: planavimo modulis | Tinklelis, taisyklės, algoritmas | Atmečiau antrą plano kopiją šalia tinklelio ir persidengimo tikrinimą: tinklelio langelis arba laisvas, arba užimtas | Testai su ranka apskaičiuotais rezultatais |
| Claude Code: taisyklės | Taisyklių klasės ir testai | Pašalinau taisykles „nepersidengia“ ir „dienos valandose“: tai užtikrina tinklelis | Kiekvienos taisyklės testai |
| Claude Code: užduočių įvedimas | Paslaugos ir konsolė | Susietos užduotys turi vieną prioritetą; užduočiai su terminu prioriteto neklausiama; logika perkelta iš konsolės į paslaugas | `TaskServiceTests` |
| Claude Code: III etapas | API, prisijungimas, „Docker“, puslapis, šio dokumento juodraštis | Atmečiau atskirą naudotoją su rolėmis: užtenka slaptažodžio kliento įraše | 25 testai ir demonstracija konteineryje |

Kiekvieną failą peržiūrėjau prieš įkeldamas.

**AI kaip sistemos funkcija**  Nėra.
