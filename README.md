# Planuoklis

A weekly planner. The core module takes a client's fixed commitments (work, lectures, exams), tasks and habits,
and places the tasks and habits into free time according to hard rules. Whatever doesn't fit is reported with
the reason. This is the Part 2 prototype: a console app with two pre-made clients stored in JSON files.

## Tools

- .NET SDK 10 (tested with 10.0.102)
- No database, no external services, no API keys, no configuration files

## Run

From the repository root:

```
dotnet run --project src/Planuoklis.Console
```

The app reads the clients from `./data`, so it must be started from the repository root.

## Test

```
dotnet test
```

18 tests: 14 for the planning module (`tests/Planuoklis.Scheduler.Tests`), and in `tests/Planuoklis.App.Tests`
3 for client data isolation plus 1 for linked tasks sharing a priority (a high-priority task depending on a
low-priority one raises it, and both are planned in dependency order).

## Sample data

| Client id     | File                     | Settings                                   | Items |
|---------------|--------------------------|--------------------------------------------|-------|
| `testClient1` | `data/testClient1.json`  | day 07:00–22:00, 15-min break              | work Mon–Fri 09–17; gym 3×60 min, only 17–22; report 180 min, due Fri 18 Dec; slides 180 min, due Mon 14 Dec 12:00 |
| `testClient2` | `data/testClient2.json`  | day 08:00–20:00, daily limit 240 min       | lectures Mon/Wed 10–14; exam Thu 17 Dec 09–12; run 2×60 min; studyMath 120 min, due Thu 17 Dec 09:00; studyPhysics 120 min |

All sample dates are in the week of **Monday 14 December 2026**.

## Demo

The demo changes the data files. Restore them afterwards with `git checkout data`.

1. **Main scenario.** Start the app, enter client `testClient1`, choose `1) Plan`, start date `2026-12-14`,
   last day empty (= 7 days).
   - The report goes to Mon 17:15–20:15 (15-min break after work), gym to the evenings, one per day.
   - `slides` doesn't fit: `HR9: must end by its deadline` (it is due Mon 12:00 and only 07:00–09:00 is free before it).
   - Plan again with last day `2026-12-15`: only two days, so the third gym session doesn't fit:
     `HR11: a habit only once per day`.
2. **Other client, other settings.** Restart, enter `testClient2`, plan from `2026-12-14`, last day empty.
   - Monday is full at the 4-hour daily limit, so `run` moves to Tuesday (HR8) and the second `run` to Wednesday (HR11).
   - None of testClient1's items appear.
3. **Error case.** Choose `2) Add task`: name `A`, 60 min, no deadline, priority Medium, depends on `B`.
   Add task `B`, 60 min, no deadline, priority Medium, depends on `A`. Choose `1) Plan`:
   the plan is refused with `A is part of a circular dependency.` and `B is part of a circular dependency.`
4. **Settings.** Choose `4) Settings`, change the daily limit or the break, and plan again to see a different result.
5. **Client separation.** Run `dotnet test` and see `ClientIsolationTests`: a repository created for one client
   can only read and write that client's file, refuses to save another client, and rejects ids like `../testClient2`.

## Structure

| Project                   | Responsibility |
|---------------------------|----------------|
| `src/Planuoklis.Scheduler` | The planning module. No dependencies on storage, UI or other projects. |
| `src/Planuoklis.App`       | Services (plan, add task, settings) and storage behind `IClientRepository` (JSON files now, a database later). |
| `src/Planuoklis.Console`   | The console menu. Only asks and prints; all logic is in the services. |

How the planning module works:

1. The input is validated (time window, times on the cell size, unknown or circular dependencies). Problems stop planning.
2. A grid of cells (15 min by default) is built for the productive time only: each day's hours, inside the planned period.
3. Fixed items take their cells.
4. The greedy algorithm sorts the tasks (deadline first, then priority, dependencies before the tasks that need them)
   and gives each one the earliest free time that every hard rule allows.
5. An item with no such time is reported: `no free time`, or the hard rules that blocked every free time,
   each with its description (e.g. `HR9: must end by its deadline`).

Hard rules:

| Rule | Meaning |
|------|---------|
| HR3  | Inside the item's allowed time of day, if it has one |
| HR6  | A break of the set length before and after every block |
| HR8  | Tasks and habits per day stay within the daily limit |
| HR9  | A task ends by its deadline |
| HR10 | A task starts after the tasks it depends on have ended |
| HR11 | A habit at most once per day |
