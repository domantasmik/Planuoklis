# Planuoklis

A weekly planner for several clients. The core module takes a client's fixed commitments (work, lectures, exams),
tasks and habits, and places the tasks and habits into free time according to hard rules. Whatever doesn't fit is
reported with the reason. Part 3: a REST API in a Docker container, where every client logs in and can reach only
its own data. The console app from Part 2 still works.

- Architecture document (Lithuanian): [`architekturos-dokumentas.md`](architekturos-dokumentas.md)
- Quality attribute test and its result: section 6 of that document, repeat steps below
- Part 1 design document: [`projektavimo-dokumentas.md`](projektavimo-dokumentas.md)

## Tools

- Docker Desktop (tested with Docker 29.2, Compose 5.0), running
- .NET SDK 10 (tested with 10.0.405), only for the tests and the console app
- `curl.exe` (part of Windows 11) for the demo requests

## Run (containers)

From the repository root:

```
docker compose up --build
```

The API listens on `http://localhost:8080`; open that address in a browser for the demo page (login, plan, new task, settings). Its configuration comes from environment variables set in
[`docker-compose.yml`](docker-compose.yml): `DataFolder` (where the clients' files are) and `ASPNETCORE_HTTP_PORTS`.
The repository's `data` folder is mounted into the container, so changes are saved there.
Stop with `Ctrl+C`, then `docker compose down`.

The console app (Part 2) without Docker: `dotnet run --project src/Planuoklis.Console`.

## Test

```
dotnet test
```

25 tests:

| Project | Tests | What they check |
|---|---|---|
| `tests/Planuoklis.Scheduler.Tests` | 17 | The planning module and each hard rule, HR12 included |
| `tests/Planuoklis.App.Tests` | 4 | A repository reaches only its own client's file; linked tasks share a priority |
| `tests/Planuoklis.Api.Tests` | 4 | The real API in memory: own data 200, wrong password 401, another client's id in the URL 403, one client's setting changes only its plan |

## API

Every request logs in with HTTP Basic (`-u clientId:password`). The `{clientId}` in the URL must be the logged-in
client, otherwise the answer is `403`.

| Request | Does |
|---|---|
| `GET /clients/{clientId}/plan?from=2026-12-14&lastDay=2026-12-20` | Makes a plan (`lastDay` empty = 7 days) |
| `GET /clients/{clientId}/backlog` | Everything the client entered |
| `POST /clients/{clientId}/tasks` | Adds a task, e.g. `{"Id":"essay","Minutes":60}`; `409` if the id exists |
| `GET /clients/{clientId}/settings` | The client's settings |
| `PUT /clients/{clientId}/settings` | Replaces the client's settings |

## Sample data

| Client id | Password | Settings | Items |
|---|---|---|---|
| `testClient1` | `test1` | day 07:00–22:00, 15-min break | work Mon–Fri 09–17; gym 3×60 min, only 17–22; report 180 min, due Fri 18 Dec; slides 180 min, due Mon 14 Dec 12:00 |
| `testClient2` | `test2` | day 08:00–20:00, daily limit 240 min | lectures Mon/Wed 10–14; exam Thu 17 Dec 09–12; run 2×60 min; studyMath 120 min, due Thu 17 Dec 09:00; studyPhysics 120 min |

All sample dates are in the week of **Monday 14 December 2026**.

## Demo

Start the containers, then run these in a second PowerShell window from the repository root.
Step 4 changes `data/testClient1.json`; restore it afterwards with `git checkout data`.

1. **Main scenario.**
   `curl.exe -u testClient1:test1 "http://localhost:8080/clients/testClient1/plan?from=2026-12-14"`
   The report gets Mon 17:15–20:15, gym the evenings; `slides` is not placed: `HR9: must end by its deadline`.
2. **Another client's id in the URL.**
   `curl.exe -i -u testClient1:test1 http://localhost:8080/clients/testClient2/backlog` → `403 Forbidden`.
3. **Wrong password.**
   `curl.exe -i -u testClient1:wrong http://localhost:8080/clients/testClient1/backlog` → `401 Unauthorized`.
4. **One client's setting.** Set "no tasks after 20:00" for testClient1:
   `curl.exe -u testClient1:test1 -X PUT -H "Content-Type: application/json" --data "@demo/testClient1-no-tasks-after-20.json" http://localhost:8080/clients/testClient1/settings`
   Plan again as in step 1: the report is not placed, reasons include `HR12: must end by the no-tasks-after time`.
   `curl.exe -u testClient2:test2 "http://localhost:8080/clients/testClient2/plan?from=2026-12-14"` gives the same plan as before the change.
5. **Tests.** `dotnet test`: 25 passed.

## Repeat the quality attribute test (maintainability)

Target: a new hard rule is one new class plus one line in the rule list; no other rule and no planning code changes;
all earlier tests still pass. Rule HR12 ("a task ends by the no-tasks-after time") was added this way.

1. See which files the rule changed:
   `git log --stat --oneline --full-diff -- src/Planuoklis.Scheduler/Rules/HR12NoTasksAfter.cs`
2. Run every test: `dotnet test`.

The expected result is in section 6 of the architecture document.

## Structure

| Project | Responsibility |
|---|---|
| `src/Planuoklis.Scheduler` | The planning module. No dependencies on storage, HTTP or other projects. |
| `src/Planuoklis.App` | Services (plan, add task, settings, backlog) and storage behind `IClientRepository` (one JSON file per client). |
| `src/Planuoklis.Api` | The REST API: login and client check (`Auth/AuthService.cs`, called first in every controller method), then calls the services. |
| `src/Planuoklis.Console` | The Part 2 console menu. Only asks and prints. |

Hard rules:

| Rule | Meaning |
|---|---|
| HR3 | Inside the item's allowed time of day, if it has one |
| HR6 | A break of the set length before and after every block |
| HR8 | Tasks and habits per day stay within the daily limit |
| HR9 | A task ends by its deadline |
| HR10 | A task starts after the tasks it depends on have ended |
| HR11 | A habit at most once per day |
| HR12 | A task ends by the client's "no tasks after" time, if set |
