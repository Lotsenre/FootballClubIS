-- ============================================================
-- Миграция: сдвиг дат на 1 год вперёд (2024→2025, 2025→2026)
-- Чтобы данные были актуальны для текущего периода
-- ============================================================

-- 1. Обновить сезон 2024/2025 → 2025/2026
UPDATE seasons SET name = '2025/2026', start_date = '2025-07-01', end_date = '2026-06-30'
WHERE id = 2;

-- Обновить сезон 2023/2024 → 2024/2025
UPDATE seasons SET name = '2024/2025', start_date = '2024-07-01', end_date = '2025-06-30'
WHERE id = 1;

-- 2. Сдвинуть все даты матчей на 1 год вперёд
UPDATE matches SET match_date = match_date + INTERVAL '1 year';

-- 3. Сдвинуть все тренировки на 1 год вперёд (Feb 2025 → Feb 2026)
UPDATE trainings SET training_date = training_date + INTERVAL '1 year';

-- 4. Добавить 3 предстоящих матча в марте 2026
INSERT INTO matches (home_club_id, away_club_id, tournament_season_id, match_date, status, home_score, away_score)
VALUES
(1, 4, 2, '2026-03-07 18:00', 'planned', NULL, NULL),   -- Оскол vs Торпедо
(2, 1, 2, '2026-03-21 16:00', 'planned', NULL, NULL),   -- Динамо vs Оскол
(1, 5, 4, '2026-03-28 19:00', 'planned', NULL, NULL);   -- Кубок: Оскол vs Металлург

-- 5. Обновить контракты: сдвинуть end_date на 1 год
UPDATE player_contracts SET end_date = end_date + INTERVAL '1 year' WHERE end_date IS NOT NULL;
UPDATE coach_contracts  SET end_date = end_date + INTERVAL '1 year' WHERE end_date IS NOT NULL;
UPDATE player_contracts SET start_date = start_date + INTERVAL '1 year' WHERE start_date IS NOT NULL;
UPDATE coach_contracts  SET start_date = start_date + INTERVAL '1 year' WHERE start_date IS NOT NULL;

-- 6. Обновить дисквалификации и травмы (player_status_log)
UPDATE player_status_log SET
    start_date = start_date + INTERVAL '1 year',
    expected_end_date = CASE WHEN expected_end_date IS NOT NULL THEN expected_end_date + INTERVAL '1 year' END,
    actual_end_date = CASE WHEN actual_end_date IS NOT NULL THEN actual_end_date + INTERVAL '1 year' END;

-- 7. Добавить посещаемость тренировок для всех 15 тренировок
-- (training 1 уже имеет записи, добавляем для 2-15)
-- Используем всех 25 игроков клуба (id 1-25)
DO $$
DECLARE
    t_id INT;
    p_id INT;
BEGIN
    FOR t_id IN 2..15 LOOP
        FOR p_id IN 1..25 LOOP
            -- Игрок 19 (Работник) — травма, не посещает некоторые
            IF p_id = 19 AND t_id <= 8 THEN
                INSERT INTO training_attendances (training_id, player_id, attended, notes)
                VALUES (t_id, p_id, FALSE, 'Травма')
                ON CONFLICT DO NOTHING;
            ELSE
                INSERT INTO training_attendances (training_id, player_id, attended, notes)
                VALUES (t_id, p_id, TRUE, NULL)
                ON CONFLICT DO NOTHING;
            END IF;
        END LOOP;
    END LOOP;
END $$;

-- 8. Обновить даты бюджетных операций
UPDATE club_budget SET operation_date = operation_date + INTERVAL '1 year';

-- 9. Обновить даты зарплатных выплат
UPDATE salary_payments SET payment_date = payment_date + INTERVAL '1 year';

-- 10. Обновить даты рыночных стоимостей
UPDATE player_market_values SET valuation_date = valuation_date + INTERVAL '1 year';

-- 11. Обновить даты трансферов
UPDATE transfers SET transfer_date = transfer_date + INTERVAL '1 year';
