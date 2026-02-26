-- ============================================================
-- Нормализация статистики игроков
-- Проблема: 2 вратаря по 100% времени, нереалистичные данные
-- Решение: добавить ротацию, скорректировать минуты
-- ============================================================

-- 1. Добавить запасного вратаря (player 15) в матчи 1-8 как sub, 0 минут
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(1, 15, FALSE, 0), (2, 15, FALSE, 0), (3, 15, FALSE, 0), (4, 15, FALSE, 0),
(5, 15, FALSE, 0), (6, 15, FALSE, 0), (7, 15, FALSE, 0), (8, 15, FALSE, 0);

-- 2. Добавить запасного вратаря (player 9) в матчи 9-10 как sub, 0 минут
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(9,  9, FALSE, 0), (10,  9, FALSE, 0);

-- 3. Скорректировать минуты: Батраков (id=1) не может играть все 90 мин во всех 10 матчах
UPDATE match_lineups SET minutes_played = 75 WHERE match_id = 3  AND player_id = 1;
UPDATE match_lineups SET minutes_played = 80 WHERE match_id = 6  AND player_id = 1;
UPDATE match_lineups SET minutes_played = 70 WHERE match_id = 10 AND player_id = 1;

-- 4. Маштаков (id=18) — снять пару матчей
UPDATE match_lineups SET minutes_played = 65 WHERE match_id = 4  AND player_id = 18;
UPDATE match_lineups SET minutes_played = 72 WHERE match_id = 8  AND player_id = 18;

-- 5. Добавить запасных игроков (которые выходят на замену) в некоторые матчи
-- Дурто (id=14) — замена в матчах 1, 3, 6
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(1, 14, FALSE, 12), (3, 14, FALSE, 20), (6, 14, FALSE, 10);

-- Козлов (id=24) — замена в матчах 2, 4, 7
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(2, 24, FALSE, 8), (4, 24, FALSE, 10);

-- Мемель-Кос. (id=12) — замена в матчах 3, 5
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(3, 12, FALSE, 25), (5, 12, FALSE, 15);

-- Карпин (id=10) — замена в матчах 1, 6, 7
INSERT INTO match_lineups (match_id, player_id, is_starting, minutes_played) VALUES
(1, 10, FALSE, 5), (6, 10, FALSE, 8), (7, 10, FALSE, 17);

-- 6. Следователь (id=20) — скорректировать, не может 90 мин во всех
UPDATE match_lineups SET minutes_played = 78 WHERE match_id = 5  AND player_id = 20;
UPDATE match_lineups SET minutes_played = 82 WHERE match_id = 7  AND player_id = 20;
UPDATE match_lineups SET minutes_played = 75 WHERE match_id = 9  AND player_id = 20;
