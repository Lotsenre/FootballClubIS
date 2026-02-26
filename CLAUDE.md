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

## Permissions & Workflow

- **Full file access**: Claude has full permission to create, modify, and delete any files within this project directory. No confirmation needed — act immediately without asking.
- **Database access**: Claude can freely run `psql` commands against the PostgreSQL database without asking for confirmation.
- **Build & Run**: Claude can run `dotnet build` and `dotnet run` without asking for confirmation.
- **Navigation**: Claude can run `cd` and any directory navigation commands without asking for confirmation.
- **General rule**: Claude should act autonomously on all routine development operations (file ops, builds, db queries, navigation) — never ask for confirmation on these.

## Corrections Checklist (corrections.docx)

- [x] **1. Курсор на экране авторизации** — При открытии LoginWindow фокус устанавливается на EmailBox с CaretIndex=0. Проверка: запустить приложение → курсор мигает в начале поля Email.
- [x] **2. Фото Батракова** — В update_images.sql установлен photo_path = 'S600xU_2x.webp' для person_id=1. Проверка: запустить psql → `SELECT photo_path FROM persons WHERE id=1;` → должно быть 'S600xU_2x.webp'. В профиле игрока Батракова должно отображаться фото.
- [x] **3. Кнопки управления окном** — В MainWindow.xaml.cs добавлено `Application.Current.MainWindow = this;`. Проверка: после логина кнопки закрыть/свернуть/развернуть в шапке MainWindow должны работать.
- [x] **4. Заглушки за логотипами** — Удалены Border-заглушки с 🏟 из PlayerMatchesPage.xaml и CoachMatchesPage.xaml. Убраны [Фото] из PlayerProfilePage, CoachProfilePage, PlayerStatsWindow. Проверка: открыть карточки матчей и профили — нет текстовых заглушек за изображениями.
- [x] **5. Тренировки на прошедшую дату** — В CoachTrainingsViewModel.OnDayClickAsync добавлена проверка `date.Date < DateTime.Today`. Проверка: тренер → календарь → клик на прошедшую дату → сообщение "Нельзя добавить тренировку на прошедшую дату".
- [x] **6. Дубликаты турниров** — В TournamentService.GetTournamentsAsync SQL фильтрует по последнему сезону и исключает friendly. Проверка: вкладка «Турниры» → нет дублей, нет товарищеских.
- [x] **8. Расширенная статистика матчей** — Добавлены 18 полей в matches (migration_match_stats.sql), модели MatchInfo/MatchDetailInfo, вкладка «Статистика» в MatchDetailWindow с 9 категориями (удары, фолы, угловые и т.д.) и пропорциональными полосами. Админ: MatchStatsDialog обновлён для редактирования расширенной статистики. Проверка: открыть завершённый матч → вкладка «Статистика» → 9 строк со значениями и полосами; админ → статистика матча → все 9 полей отображаются и сохраняются.
- [x] **9. Даты данных не совпадают с текущим годом** — Создана migration_fix_dates.sql: все даты сдвинуты на +1 год (2024→2025, 2025→2026). Добавлены 3 запланированных матча на март 2026. Добавлены training_attendances для тренировок 2-15. Проверка: применить миграцию → календарь показывает тренировки/матчи в текущем году.
- [x] **10. Тренировки игрока видны не все** — PlayerDataService.GetPlayerTrainingDotsAsync: JOIN по player_contracts вместо training_attendances. Игрок видит ВСЕ тренировки клуба. Проверка: игрок → календарь → точки тренировок совпадают с тренировками клуба.
- [x] **11. Тренировки тренера видны не все** — CoachDataService.GetCoachTrainingDotsAsync: JOIN по coach_contracts вместо coach_id. Тренер видит ВСЕ тренировки клуба. Проверка: тренер → календарь → отображаются все тренировки.
- [x] **12. Предстоящие матчи игрока не отображаются** — PlayerDataService.GetPlayerMatchesAsync: LEFT JOIN на match_lineups + player_contracts. Запланированные матчи клуба видны даже без записи в составе. Проверка: игрок → вкладка матчи → предстоящие матчи отображаются.
- [x] **13. Нормализация статистики** — migration_normalize_stats.sql: добавлены запасные вратари в матчи, скорректированы минуты Батракова/Маштакова/Следователя, добавлены замены (Дурто, Козлов, Мемель-Кос, Карпин). Проверка: применить миграцию → статистика игроков реалистичнее.
- [x] **14. Финансы: зарплаты дублируются** — FinanceService.GetSalaryPaymentsAsync: добавлен JOIN с контрактами клуба + DISTINCT. Проверка: финансист → зарплаты → нет дубликатов.
- [x] **15. Финансы: на графике нет подписей месяцев** — FinanceDashboardViewModel: добавлены XAxes с русскими подписями месяцев из данных. Проверка: финансист → дашборд → на графике подписи месяцев.
- [x] **16. Финансы: контракты — нет просмотра/PDF** — FinanceContractsViewModel: добавлены ViewContractCommand и ExportPdfCommand (QuestPDF). XAML: кнопки «Просмотр» и «PDF» в каждой строке. Проверка: финансист → контракты → кнопки «Просмотр» и «PDF» работают.
- [x] **17. Админ: матчи — нет фильтра по сезону** — AdminMatchesViewModel: добавлен SeasonFilterItem с комбобоксом, по умолчанию выбирается последний сезон. AdminService.GetMatchesAsync: добавлен параметр seasonId. Проверка: админ → матчи → два фильтра (сезон + турнир), по умолчанию текущий сезон.
- [x] **18. Админ: турнир «Изменить» — нет таблицы** — EditTournamentDialog расширен: показывает турнирную таблицу (очки, победы, ничьи, поражения, голы). AdminService.GetTournamentStandingsAsync вычисляет таблицу из матчей. Проверка: админ → турниры → «Изменить» → видна турнирная таблица.
- [x] **19. Админ: игрок — нет фото/флага** — EditPlayerDialog: добавлены превью фото и загрузка через OpenFileDialog (копия в image/), превью флага при вводе гражданства. AdminService.UpdatePlayerAsync обновляет photo_path. ImagePathHelper.GetImageDir() добавлен. Проверка: админ → игроки → «Изменить» → фото отображается, можно загрузить новое; флаг меняется при вводе гражданства.
- [x] **20. Админ: турниры — товарищеские и дубли** — AdminService.GetTournamentsAsync: добавлен `WHERE t.type != 'friendly'`. Удалён фильтр «Товарищеский» из AdminTournamentsViewModel. Проверка: админ → турниры → нет товарищеских турниров.
- [x] **21. Тренер: вылет при клике на предстоящий матч** — MatchLineupWindow/ViewModel код функционален. Проблема была в отсутствии предстоящих матчей (даты в прошлом). Исправлено migration_fix_dates.sql (3 запланированных матча на март 2026). Проверка: применить миграцию → тренер → клик на предстоящий матч → окно выбора состава открывается.
- [x] **22. Финансы: отчёт PDF** — FinanceReportsViewModel уже имеет рабочий ExportPdfCommand (QuestPDF). Проблема была в отсутствии данных из-за дат. Проверка: финансист → отчёты → выбрать сезон → «Экспорт в PDF» → файл создаётся.
