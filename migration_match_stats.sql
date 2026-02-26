-- ============================================================
-- Миграция: добавление расширенной статистики матчей
-- Новые поля для home/away: shots, shots_on_target, fouls,
-- corners, offsides, possession, free_kicks, yellow_cards, red_cards
-- ============================================================

ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_shots           INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_shots           INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_shots_on_target INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_shots_on_target INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_fouls           INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_fouls           INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_corners         INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_corners         INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_offsides        INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_offsides        INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_possession      INT DEFAULT 50;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_possession      INT DEFAULT 50;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_free_kicks      INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_free_kicks      INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_yellows         INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_yellows         INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS home_reds            INT DEFAULT 0;
ALTER TABLE matches ADD COLUMN IF NOT EXISTS away_reds            INT DEFAULT 0;

-- Заполним данные для прошедших матчей
UPDATE matches SET
    home_shots = 14, away_shots = 8,
    home_shots_on_target = 7, away_shots_on_target = 3,
    home_fouls = 12, away_fouls = 15,
    home_corners = 6, away_corners = 3,
    home_offsides = 2, away_offsides = 4,
    home_possession = 58, away_possession = 42,
    home_free_kicks = 15, away_free_kicks = 12,
    home_yellows = 1, away_yellows = 3,
    home_reds = 0, away_reds = 0
WHERE id = 1; -- Оскол 3:1 Динамо

UPDATE matches SET
    home_shots = 9, away_shots = 16,
    home_shots_on_target = 3, away_shots_on_target = 8,
    home_fouls = 18, away_fouls = 10,
    home_corners = 4, away_corners = 7,
    home_offsides = 3, away_offsides = 1,
    home_possession = 40, away_possession = 60,
    home_free_kicks = 18, away_free_kicks = 10,
    home_yellows = 3, away_yellows = 1,
    home_reds = 0, away_reds = 0
WHERE id = 2; -- Спартак 0:2 Оскол

UPDATE matches SET
    home_shots = 11, away_shots = 12,
    home_shots_on_target = 5, away_shots_on_target = 5,
    home_fouls = 14, away_fouls = 16,
    home_corners = 5, away_corners = 5,
    home_offsides = 3, away_offsides = 3,
    home_possession = 52, away_possession = 48,
    home_free_kicks = 14, away_free_kicks = 16,
    home_yellows = 2, away_yellows = 2,
    home_reds = 0, away_reds = 0
WHERE id = 3; -- Оскол 2:2 Торпедо

UPDATE matches SET
    home_shots = 7, away_shots = 18,
    home_shots_on_target = 3, away_shots_on_target = 9,
    home_fouls = 16, away_fouls = 8,
    home_corners = 3, away_corners = 8,
    home_offsides = 4, away_offsides = 2,
    home_possession = 38, away_possession = 62,
    home_free_kicks = 16, away_free_kicks = 8,
    home_yellows = 3, away_yellows = 0,
    home_reds = 0, away_reds = 0
WHERE id = 4; -- Металлург 1:3 Оскол

UPDATE matches SET
    home_shots = 20, away_shots = 4,
    home_shots_on_target = 10, away_shots_on_target = 1,
    home_fouls = 6, away_fouls = 18,
    home_corners = 9, away_corners = 1,
    home_offsides = 1, away_offsides = 5,
    home_possession = 68, away_possession = 32,
    home_free_kicks = 6, away_free_kicks = 18,
    home_yellows = 0, away_yellows = 4,
    home_reds = 0, away_reds = 1
WHERE id = 5; -- Оскол 4:0 Энергия

UPDATE matches SET
    home_shots = 12, away_shots = 13,
    home_shots_on_target = 5, away_shots_on_target = 5,
    home_fouls = 13, away_fouls = 14,
    home_corners = 5, away_corners = 6,
    home_offsides = 2, away_offsides = 3,
    home_possession = 49, away_possession = 51,
    home_free_kicks = 13, away_free_kicks = 14,
    home_yellows = 2, away_yellows = 2,
    home_reds = 0, away_reds = 0
WHERE id = 6; -- Сокол 2:2 Оскол

UPDATE matches SET
    home_shots = 13, away_shots = 7,
    home_shots_on_target = 6, away_shots_on_target = 2,
    home_fouls = 10, away_fouls = 14,
    home_corners = 7, away_corners = 3,
    home_offsides = 2, away_offsides = 3,
    home_possession = 56, away_possession = 44,
    home_free_kicks = 10, away_free_kicks = 14,
    home_yellows = 1, away_yellows = 2,
    home_reds = 0, away_reds = 0
WHERE id = 7; -- Оскол 1:0 Спартак

UPDATE matches SET
    home_shots = 15, away_shots = 10,
    home_shots_on_target = 7, away_shots_on_target = 4,
    home_fouls = 11, away_fouls = 13,
    home_corners = 6, away_corners = 4,
    home_offsides = 1, away_offsides = 2,
    home_possession = 54, away_possession = 46,
    home_free_kicks = 11, away_free_kicks = 13,
    home_yellows = 1, away_yellows = 2,
    home_reds = 0, away_reds = 0
WHERE id = 8; -- Оскол 2:1 Сокол

UPDATE matches SET
    home_shots = 16, away_shots = 14,
    home_shots_on_target = 8, away_shots_on_target = 6,
    home_fouls = 12, away_fouls = 11,
    home_corners = 7, away_corners = 5,
    home_offsides = 2, away_offsides = 3,
    home_possession = 55, away_possession = 45,
    home_free_kicks = 12, away_free_kicks = 11,
    home_yellows = 1, away_yellows = 1,
    home_reds = 0, away_reds = 0
WHERE id = 9; -- Кубок: Оскол 3:2 Металлург

UPDATE matches SET
    home_shots = 10, away_shots = 15,
    home_shots_on_target = 4, away_shots_on_target = 7,
    home_fouls = 17, away_fouls = 9,
    home_corners = 4, away_corners = 6,
    home_offsides = 5, away_offsides = 2,
    home_possession = 42, away_possession = 58,
    home_free_kicks = 17, away_free_kicks = 9,
    home_yellows = 3, away_yellows = 1,
    home_reds = 1, away_reds = 0
WHERE id = 10; -- Кубок: Торпедо 1:2 Оскол
