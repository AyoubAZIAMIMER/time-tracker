# TimeTracker

A fast, minimal **Windows desktop** app for logging focused work sessions and hitting a
monthly hours goal — built with **.NET 8 · WPF · MVVM · SQLite**. Everything is stored
locally; no login, no cloud.

Design language: a mix of Notion (clean/minimal), Toggl (time tracking), and TickTick
(checklists). Dark and light themes included.

---

## Running it

The .NET 8 SDK is installed **user-locally** at `%USERPROFILE%\.dotnet` (it is not on your
global PATH). Use the helper scripts:

```powershell
# Build + launch (Debug)
.\run.ps1

# Build a self-contained single-file EXE (no .NET needed to run it) -> .\publish\TimeTracker.exe
.\publish.ps1
```

Or manually:

```powershell
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
dotnet run --project src\TimeTracker.App\TimeTracker.App.csproj
```

---

## Features

- **Dashboard** — today / week / month totals, monthly-goal progress bar, remaining hours,
  the daily pace needed to reach the goal, a quick-add box, today's sessions, the daily
  checklist, and the weekly-target grid — all on one fast screen.
- **Quick logging** — type `18:04-18:37 South Korea DL` and press **Enter**. Handles
  midnight crossings (`23:19-00:00` = 41 min) and optional notes.
- **Timer** — Start / Pause / Resume / Stop. Stopping saves the session and shows an inline
  notes prompt. Paused time is recorded as a break.
- **Calendar** — month grid with per-day totals, session counts, and note markers; click a
  day to see and edit its sessions.
- **Statistics** — total/average/longest session, most-productive weekday, current & longest
  streaks, plus weekly and monthly trend bar charts.
- **Daily checklist** — five prayers in the mosque, gym (only on configured days), and
  "extra work completed".
- **Settings** — monthly goal, theme (Dark/Light/System), per-weekday targets, gym days,
  reminder time, minimize-to-tray, export (CSV / Excel), database backup, and note search.
- **System tray** — closing minimizes to the tray; right-click to open, start the timer, or
  quit. A daily desktop reminder nudges you to start working.

## Keyboard shortcuts

| Shortcut | Action |
|----------|--------|
| `Ctrl`+`1..5` | Jump to Dashboard / Timer / Calendar / Statistics / Settings |
| `Ctrl`+`N` | Focus the quick-add box (Dashboard) |
| `Enter` | Add the typed session |
| `Space` | Timer: start / pause / resume |
| `Esc` | Timer: stop |
| `Ctrl`+`J` | Toggle theme |

---

## Architecture

```
TimeTracker.sln
├─ src/TimeTracker.Core        ← no UI: models, data access, business logic (unit-testable)
│   ├─ Models/                 WorkSession, DailyChecklist, summaries/DTOs
│   ├─ Data/                   Database (SQLite + migrations), Dapper repositories
│   └─ Services/               TimeTracking, Timer, Statistics, Export, Backup, Settings, QuickEntryParser
└─ src/TimeTracker.App         ← WPF (MVVM with CommunityToolkit.Mvvm)
    ├─ ViewModels/             ShellViewModel + one PageViewModel per screen
    ├─ Views/                  matching UserControls (ViewModel-first DataTemplates)
    ├─ Themes/                 Dark.xaml, Light.xaml (palettes) + Controls.xaml (styles)
    └─ Services/               ThemeManager, NotificationService, ReminderService
```

- **Separation of concerns:** `Core` has zero WPF references. The UI depends on `Core`.
- **DI:** everything is wired in `App.xaml.cs` via `Microsoft.Extensions.DependencyInjection`.
- **Single source of truth:** `TimeTrackingService` raises `SessionsChanged`; every view
  refreshes from it, so edits anywhere update everywhere.
- **Data:** SQLite via `Microsoft.Data.Sqlite` + `Dapper`. Times stored as ISO-8601 text;
  schema versioned with `PRAGMA user_version`.

## Data & storage

- Database: `%APPDATA%\TimeTracker\timetracker.db` (WAL mode).
- Backups: `%APPDATA%\TimeTracker\backups\` (Settings → Backup now).
- Set the `TIMETRACKER_DB` environment variable to point at an alternate database.
- Build artifacts are redirected to `%LOCALAPPDATA%\TimeTracker\build` so OneDrive doesn't
  sync `bin`/`obj`.
