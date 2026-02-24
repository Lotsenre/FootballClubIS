# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Football Club IS** — a WPF desktop application for managing a football club. Built with C# 13 / .NET 9.0, PostgreSQL, and Material Design. Follows MVVM pattern.

## Build & Run

```bash
# Build
dotnet build FootballClubIS/FootballClubIS.csproj

# Release build
dotnet build FootballClubIS/FootballClubIS.csproj -c Release

# Run
dotnet run --project FootballClubIS/FootballClubIS.csproj
```

No test project exists. No linter configured.

## Database Setup

PostgreSQL on `localhost:5433`, database `football_club`. Schema and seed data:

```bash
psql -U postgres -f coursework_db.sql
psql -U postgres -d football_club -f test_data.sql
```

Connection string is hardcoded in `FootballClubIS/Services/DatabaseService.cs` (host, port, user, password).

## Architecture

### MVVM Structure

- `Models/` — data classes (e.g., `User.cs`)
- `ViewModels/` — logic layer; extend `BaseViewModel` which implements `INotifyPropertyChanged` via `SetProperty<T>()`
- `Views/` — XAML windows/pages with code-behind limited to UI wiring
- `Services/` — `AuthService` (BCrypt login) and `DatabaseService` (Npgsql connections)
- `Helpers/RelayCommand.cs` — `ICommand` implementation used by all ViewModels
- `Converters.cs` — WPF value converters (`StringToVisibilityConverter`, `InverseBoolConverter`, `ThemeTextConverter`)
- `Themes/` — `LightTheme.xaml` and `DarkTheme.xaml`; switched at runtime by replacing merged dictionaries in `App.xaml`

### Key Dependencies

| Package | Purpose |
|---|---|
| Npgsql 10 | PostgreSQL driver |
| BCrypt.Net-Next 4 | Password hashing |
| MaterialDesignThemes 5 | UI component library |
| LiveChartsCore.SkiaSharpView.WPF | Charts |

### Database Schema Highlights

- `users` table: email, password_hash, role (`player`/`coach`/`finance`/`admin`), is_active
- `players`, `coaches`, `matches`, `match_lineups`, `match_events`, `transfers`, `club_budget`, `trainings`, `salary_payments`
- PostgreSQL enums for roles, statuses, event types
- Trigger: auto-suspends players on red card accumulation
- Views: player stats aggregation, seasonal summaries, budget overviews

### Authentication Flow

`LoginViewModel` → `AuthService.LoginAsync(email, password)` → Npgsql query → BCrypt.Verify → updates `last_login_at` → fires `LoginSucceeded` event with `User` object → caller opens role-specific `MainWindow`.

## Implementation Status

Core auth + login UI is complete. Per-role dashboards (player, coach, finance, admin), player management, match tracking, financials, and training screens are **not yet implemented**.
