@echo off
chcp 65001 >nul
setlocal

echo ============================================
echo   Football Club IS — Пересоздание БД
echo ============================================
echo.

set PGHOST=localhost
set PGPORT=5433
set PGUSER=postgres
set PGDATABASE=football_club

set /p PGPASSWORD=Введите пароль от PostgreSQL:

echo.
echo [1/6] Удаление и создание базы данных...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d postgres -c "DROP DATABASE IF EXISTS %PGDATABASE%;" 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: Не удалось удалить базу данных. Проверьте пароль и что PostgreSQL запущен.
    goto :fail
)
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d postgres -c "CREATE DATABASE %PGDATABASE%;" 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: Не удалось создать базу данных.
    goto :fail
)
echo    OK

echo [2/6] Применение схемы (coursework_db.sql)...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f coursework_db.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: coursework_db.sql
    goto :fail
)
echo    OK

echo [3/6] Загрузка тестовых данных (test_data.sql)...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f test_data.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: test_data.sql
    goto :fail
)
echo    OK

echo [4/6] Миграция: расширенная статистика матчей (migration_match_stats.sql)...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f migration_match_stats.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: migration_match_stats.sql
    goto :fail
)
echo    OK

echo [5/6] Миграция: сдвиг дат +1 год (migration_fix_dates.sql)...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f migration_fix_dates.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: migration_fix_dates.sql
    goto :fail
)
echo    OK

echo [6/6] Миграция: нормализация статистики + обновление фото (migration_normalize_stats.sql, update_images.sql)...
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f migration_normalize_stats.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: migration_normalize_stats.sql
    goto :fail
)
psql -h %PGHOST% -p %PGPORT% -U %PGUSER% -d %PGDATABASE% -f update_images.sql >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ОШИБКА: update_images.sql
    goto :fail
)
echo    OK

echo.
echo ============================================
echo   База данных успешно пересоздана!
echo ============================================
echo.
pause
exit /b 0

:fail
echo.
echo ============================================
echo   ОШИБКА! Проверьте вывод выше.
echo ============================================
echo.
pause
exit /b 1
