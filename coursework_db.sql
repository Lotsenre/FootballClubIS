-- ============================================================
-- База данных: Информационная система управления персоналом
-- и финансами футбольного клуба
-- СУБД: PostgreSQL
-- Версия: 2.0 — нормализована до 3НФ
-- ============================================================


-- ============================================================
-- 1. ТИПЫ ENUM
-- ============================================================

CREATE TYPE user_role            AS ENUM('player', 'coach', 'finance', 'admin');
CREATE TYPE match_status         AS ENUM('planned', 'in_progress', 'finished');
CREATE TYPE coach_role           AS ENUM('head_coach', 'assistant', 'goalkeeper_coach', 'fitness_coach');
CREATE TYPE player_status        AS ENUM('active', 'suspended', 'injured');
CREATE TYPE tournament_type      AS ENUM('league', 'cup', 'friendly');
CREATE TYPE dominant_foot        AS ENUM('left', 'right', 'both');
CREATE TYPE budget_direction     AS ENUM('income', 'expense');
CREATE TYPE transfer_direction   AS ENUM('in', 'out');
CREATE TYPE transfer_type        AS ENUM('transfer', 'free', 'loan');
CREATE TYPE training_type        AS ENUM('physical', 'tactical', 'technical', 'match_practice', 'recovery');
CREATE TYPE training_time_of_day AS ENUM('morning', 'afternoon', 'evening');

-- Новые типы
CREATE TYPE position_group AS ENUM('goalkeeper', 'defender', 'midfielder', 'forward');
CREATE TYPE card_type      AS ENUM('yellow', 'red');

-- Удалены: budget_category (заменена справочной таблицей)
--          match_event_type (заменена тремя отдельными таблицами)


-- ============================================================
-- 2. СПРАВОЧНЫЕ ТАБЛИЦЫ
-- ============================================================

-- Позиции игроков
-- Устраняет нарушение 3НФ: ранее код позиции хранился как VARCHAR
-- без ссылочной целостности; атрибуты позиции (название, группа)
-- теперь не зависят транзитивно от player_id.
CREATE TABLE positions (
    id              SERIAL         PRIMARY KEY,
    code            VARCHAR(10)    NOT NULL UNIQUE,
    full_name       VARCHAR(60)    NOT NULL,
    position_group  position_group NOT NULL
);

-- Категории бюджетных операций
-- Устраняет нарушение 3НФ: direction был частично функционально
-- зависим от category (sponsorship → всегда income, salary → expense).
-- Теперь default_direction хранится в справочнике, а не дублируется.
CREATE TABLE budget_categories (
    id                SERIAL           PRIMARY KEY,
    code              VARCHAR(30)      NOT NULL UNIQUE,
    name              VARCHAR(100)     NOT NULL,
    default_direction budget_direction          -- NULL = допустимо любое направление
);


-- ============================================================
-- 3. ИНФРАСТРУКТУРНЫЕ ТАБЛИЦЫ
-- ============================================================

-- Клубы
CREATE TABLE clubs (
    id            SERIAL  PRIMARY KEY,
    name          VARCHAR(100) NOT NULL UNIQUE,
    city          VARCHAR(100) NOT NULL,
    founded_year  INT     CHECK(founded_year BETWEEN 1800 AND EXTRACT(YEAR FROM CURRENT_DATE)),
    stadium_name  VARCHAR(100),
    logo_path     VARCHAR(255)
);

-- Пользователи системы
CREATE TABLE users (
    id             SERIAL      PRIMARY KEY,
    email          VARCHAR(150) NOT NULL UNIQUE,
    password_hash  TEXT         NOT NULL,
    role           user_role    NOT NULL,
    is_active      BOOLEAN      NOT NULL DEFAULT TRUE,
    last_login_at  TIMESTAMP,
    created_at     TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Агенты
CREATE TABLE agents (
    id              SERIAL      PRIMARY KEY,
    company_name    VARCHAR(150) NOT NULL,
    contact_person  VARCHAR(150),
    email           VARCHAR(150),
    phone           VARCHAR(50)
);

-- Сезоны
CREATE TABLE seasons (
    id          SERIAL     PRIMARY KEY,
    name        VARCHAR(20) NOT NULL UNIQUE,
    start_date  DATE        NOT NULL,
    end_date    DATE        NOT NULL CHECK(end_date > start_date)
);

-- Турниры
CREATE TABLE tournaments (
    id       SERIAL          PRIMARY KEY,
    name     VARCHAR(100)    NOT NULL,
    type     tournament_type NOT NULL,
    country  VARCHAR(50)
);

-- Связь турниров и сезонов (M:N)
CREATE TABLE tournament_seasons (
    id             SERIAL PRIMARY KEY,
    tournament_id  INT    NOT NULL REFERENCES tournaments(id),
    season_id      INT    NOT NULL REFERENCES seasons(id),
    UNIQUE(tournament_id, season_id)
);


-- ============================================================
-- 4. ПЕРСОНАЛ
-- ============================================================

-- Суперотип: общие личные данные игроков и тренеров
-- Устраняет дублирование: first_name, last_name, birth_date,
-- nationality, photo_path, agent_id присутствовали в обеих таблицах.
CREATE TABLE persons (
    id              SERIAL      PRIMARY KEY,
    first_name      VARCHAR(50) NOT NULL,
    last_name       VARCHAR(50) NOT NULL,
    middle_name     VARCHAR(50),
    birth_date      DATE        NOT NULL,
    place_of_birth  VARCHAR(100),
    nationality     VARCHAR(50) NOT NULL,
    photo_path      VARCHAR(255),
    achievements    TEXT,
    agent_id        INT         REFERENCES agents(id)
);

-- Игроки — только специфичные физические атрибуты
CREATE TABLE players (
    id             SERIAL        PRIMARY KEY,
    person_id      INT           NOT NULL UNIQUE REFERENCES persons(id),
    user_id        INT           UNIQUE REFERENCES users(id),
    height_cm      INT           CHECK(height_cm BETWEEN 140 AND 220),
    dominant_foot  dominant_foot
);

-- Контракты игроков (хранит историю; текущий = is_active = TRUE)
-- Устраняет нарушение 3НФ: salary, shirt_number, club_id зависели
-- от контракта, а не от самого игрока (игрок может менять клуб/зарплату).
CREATE TABLE player_contracts (
    id                     SERIAL        PRIMARY KEY,
    player_id              INT           NOT NULL REFERENCES players(id),
    club_id                INT           NOT NULL REFERENCES clubs(id),
    shirt_number           INT           NOT NULL CHECK(shirt_number BETWEEN 1 AND 99),
    main_position_id       INT           NOT NULL REFERENCES positions(id),
    secondary_position_id  INT           REFERENCES positions(id),
    join_date              DATE          NOT NULL,
    contract_end_date      DATE          NOT NULL CHECK(contract_end_date > join_date),
    salary                 NUMERIC(12,2) NOT NULL CHECK(salary >= 0),
    goal_bonus             NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK(goal_bonus >= 0),
    win_bonus              NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK(win_bonus >= 0),
    is_active              BOOLEAN       NOT NULL DEFAULT TRUE
);

-- Один активный контракт на игрока
CREATE UNIQUE INDEX uidx_player_active_contract
    ON player_contracts(player_id) WHERE is_active = TRUE;

-- Уникальный номер в клубе (только среди активных контрактов)
CREATE UNIQUE INDEX uidx_active_shirt_per_club
    ON player_contracts(club_id, shirt_number) WHERE is_active = TRUE;

-- Лог статусов игроков (травмы, дисквалификации)
-- Текущий статус теперь выводится через VIEW player_current_status,
-- а не хранится в players.status (устранена избыточность и риск
-- рассинхронизации).
CREATE TABLE player_status_log (
    id                 SERIAL        PRIMARY KEY,
    player_id          INT           NOT NULL REFERENCES players(id),
    status             player_status NOT NULL,
    reason             TEXT,
    start_date         DATE          NOT NULL DEFAULT CURRENT_DATE,
    expected_end_date  DATE,
    actual_end_date    DATE,
    created_at         TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Тренеры — только специфичные атрибуты
CREATE TABLE coaches (
    id         SERIAL      PRIMARY KEY,
    person_id  INT         NOT NULL UNIQUE REFERENCES persons(id),
    user_id    INT         UNIQUE REFERENCES users(id),
    license    VARCHAR(50)
);

-- Контракты тренеров (хранит историю; текущий = is_active = TRUE)
CREATE TABLE coach_contracts (
    id                 SERIAL        PRIMARY KEY,
    coach_id           INT           NOT NULL REFERENCES coaches(id),
    club_id            INT           NOT NULL REFERENCES clubs(id),
    role               coach_role    NOT NULL,
    join_date          DATE          NOT NULL,
    contract_end_date  DATE          NOT NULL CHECK(contract_end_date > join_date),
    salary             NUMERIC(12,2) NOT NULL CHECK(salary >= 0),
    is_active          BOOLEAN       NOT NULL DEFAULT TRUE
);

-- Один активный контракт на тренера
CREATE UNIQUE INDEX uidx_coach_active_contract
    ON coach_contracts(coach_id) WHERE is_active = TRUE;


-- ============================================================
-- 5. МАТЧИ
-- ============================================================

CREATE TABLE matches (
    id                    SERIAL       PRIMARY KEY,
    home_club_id          INT          NOT NULL REFERENCES clubs(id),
    away_club_id          INT          NOT NULL REFERENCES clubs(id),
    tournament_season_id  INT          NOT NULL REFERENCES tournament_seasons(id),
    match_date            TIMESTAMP    NOT NULL,
    status                match_status NOT NULL DEFAULT 'planned',
    home_score            INT          DEFAULT 0 CHECK(home_score >= 0),
    away_score            INT          DEFAULT 0 CHECK(away_score >= 0),
    home_formation        VARCHAR(10),
    away_formation        VARCHAR(10),
    CHECK(home_club_id != away_club_id)
);

-- Составы на матч
CREATE TABLE match_lineups (
    id              SERIAL  PRIMARY KEY,
    match_id        INT     NOT NULL REFERENCES matches(id) ON DELETE CASCADE,
    player_id       INT     NOT NULL REFERENCES players(id),
    is_starting     BOOLEAN NOT NULL,
    minutes_played  INT     CHECK(minutes_played BETWEEN 0 AND 130),
    UNIQUE(match_id, player_id)
);

-- Голы (с опциональным ассистом в одной строке)
-- Устраняет нарушение 3НФ: в оригинале goal и assist хранились
-- отдельными строками с разной семантикой related_player_id.
CREATE TABLE match_goals (
    id                SERIAL PRIMARY KEY,
    match_id          INT    NOT NULL REFERENCES matches(id) ON DELETE CASCADE,
    scorer_id         INT    NOT NULL REFERENCES players(id),
    assist_player_id  INT    REFERENCES players(id),
    minute            INT    NOT NULL CHECK(minute BETWEEN 0 AND 120),
    extra_minute      INT    NOT NULL DEFAULT 0 CHECK(extra_minute BETWEEN 0 AND 15),
    description       TEXT
);

-- Карточки (жёлтые и красные)
-- Устраняет нарушение 3НФ: тип карточки и удалённый игрок
-- теперь атомарны; related_player_id больше не имеет
-- двусмысленного значения.
CREATE TABLE match_cards (
    id            SERIAL    PRIMARY KEY,
    match_id      INT       NOT NULL REFERENCES matches(id) ON DELETE CASCADE,
    player_id     INT       NOT NULL REFERENCES players(id),
    card_type     card_type NOT NULL,
    minute        INT       NOT NULL CHECK(minute BETWEEN 0 AND 120),
    extra_minute  INT       NOT NULL DEFAULT 0 CHECK(extra_minute BETWEEN 0 AND 15),
    description   TEXT
);

-- Замены
CREATE TABLE match_substitutions (
    id             SERIAL PRIMARY KEY,
    match_id       INT    NOT NULL REFERENCES matches(id) ON DELETE CASCADE,
    player_out_id  INT    NOT NULL REFERENCES players(id),
    player_in_id   INT    NOT NULL REFERENCES players(id),
    minute         INT    NOT NULL CHECK(minute BETWEEN 0 AND 120),
    extra_minute   INT    NOT NULL DEFAULT 0 CHECK(extra_minute BETWEEN 0 AND 15)
);


-- ============================================================
-- 6. СТАТИСТИКА И ФИНАНСЫ
-- ============================================================

-- Рыночная стоимость игроков
CREATE TABLE player_market_values (
    id              SERIAL        PRIMARY KEY,
    player_id       INT           NOT NULL REFERENCES players(id),
    value_eur       NUMERIC(12,2) CHECK(value_eur >= 0),
    valuation_date  DATE          NOT NULL,
    UNIQUE(player_id, valuation_date)
);

-- Выплаты зарплат игрокам
-- Устраняет антипаттерн «дуга»: ранее salary_payments содержала
-- (player_id IS NOT NULL AND coach_id IS NULL) OR наоборот —
-- две взаимоисключающих nullable FK в одной таблице.
CREATE TABLE player_salary_payments (
    id            SERIAL        PRIMARY KEY,
    player_id     INT           NOT NULL REFERENCES players(id),
    amount        NUMERIC(12,2) NOT NULL CHECK(amount > 0),
    payment_date  DATE          NOT NULL,
    season_id     INT           REFERENCES seasons(id)
);

-- Выплаты зарплат тренерам
CREATE TABLE coach_salary_payments (
    id            SERIAL        PRIMARY KEY,
    coach_id      INT           NOT NULL REFERENCES coaches(id),
    amount        NUMERIC(12,2) NOT NULL CHECK(amount > 0),
    payment_date  DATE          NOT NULL,
    season_id     INT           REFERENCES seasons(id)
);

-- Трансферы
CREATE TABLE transfers (
    id             SERIAL             PRIMARY KEY,
    player_id      INT                NOT NULL REFERENCES players(id),
    direction      transfer_direction NOT NULL,
    type           transfer_type      NOT NULL DEFAULT 'transfer',
    from_club_id   INT                REFERENCES clubs(id),
    to_club_id     INT                REFERENCES clubs(id),
    transfer_fee   NUMERIC(14,2)      NOT NULL CHECK(transfer_fee >= 0),
    transfer_date  DATE               NOT NULL,
    season_id      INT                REFERENCES seasons(id),
    notes          TEXT
);

-- Бюджет клуба
CREATE TABLE club_budget (
    id              SERIAL           PRIMARY KEY,
    club_id         INT              NOT NULL REFERENCES clubs(id),
    season_id       INT              NOT NULL REFERENCES seasons(id),
    category_id     INT              NOT NULL REFERENCES budget_categories(id),
    direction       budget_direction NOT NULL,
    amount          NUMERIC(14,2)    NOT NULL CHECK(amount > 0),
    transfer_id     INT              REFERENCES transfers(id),
    description     TEXT,
    operation_date  DATE             NOT NULL,
    created_at      TIMESTAMP        NOT NULL DEFAULT CURRENT_TIMESTAMP
);


-- ============================================================
-- 7. ТРЕНИРОВКИ
-- ============================================================

CREATE TABLE trainings (
    id             SERIAL               PRIMARY KEY,
    club_id        INT                  NOT NULL REFERENCES clubs(id),
    coach_id       INT                  NOT NULL REFERENCES coaches(id),
    type           training_type        NOT NULL,
    time_of_day    training_time_of_day NOT NULL,
    training_date  DATE                 NOT NULL,
    start_time     TIME                 NOT NULL,
    end_time       TIME                 NOT NULL CHECK(end_time > start_time),
    description    TEXT,
    created_at     TIMESTAMP            NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Посещаемость тренировок
-- Новая таблица: ранее trainings не связывала игроков с тренировками.
CREATE TABLE training_attendances (
    id           SERIAL  PRIMARY KEY,
    training_id  INT     NOT NULL REFERENCES trainings(id) ON DELETE CASCADE,
    player_id    INT     NOT NULL REFERENCES players(id),
    attended     BOOLEAN NOT NULL DEFAULT TRUE,
    notes        TEXT,
    UNIQUE(training_id, player_id)
);


-- ============================================================
-- 8. ТРИГГЕРЫ
-- ============================================================

-- Автоматическая дисквалификация при красной карточке.
-- Теперь только пишет в player_status_log; текущий статус
-- игрока выводится через VIEW player_current_status.
CREATE OR REPLACE FUNCTION trg_card_control()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.card_type = 'red' THEN
        INSERT INTO player_status_log (player_id, status, reason, start_date)
        VALUES (
            NEW.player_id,
            'suspended',
            'Red card in match #' || NEW.match_id,
            CURRENT_DATE
        );
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER after_card_event
    AFTER INSERT ON match_cards
    FOR EACH ROW
    EXECUTE FUNCTION trg_card_control();


-- ============================================================
-- 9. ПРЕДСТАВЛЕНИЯ (VIEW)
-- ============================================================

-- Текущий статус игрока (выводится из лога, не хранится в players)
CREATE VIEW player_current_status AS
SELECT
    p.id AS player_id,
    COALESCE(latest_log.status, 'active'::player_status) AS current_status
FROM players p
LEFT JOIN LATERAL (
    SELECT status
    FROM player_status_log psl
    WHERE psl.player_id = p.id
      AND psl.actual_end_date IS NULL
    ORDER BY psl.start_date DESC, psl.id DESC
    LIMIT 1
) latest_log ON TRUE;

-- Текущий контракт игрока (удобный JOIN для приложения)
CREATE VIEW player_current_contract AS
SELECT
    p.id                   AS player_id,
    per.first_name,
    per.last_name,
    per.middle_name,
    pc.club_id,
    pc.shirt_number,
    pos_m.code             AS main_position,
    pos_s.code             AS secondary_position,
    pc.join_date,
    pc.contract_end_date,
    pc.salary,
    pc.goal_bonus,
    pc.win_bonus
FROM players p
JOIN persons per          ON per.id = p.person_id
JOIN player_contracts pc  ON pc.player_id = p.id AND pc.is_active = TRUE
JOIN positions pos_m      ON pos_m.id = pc.main_position_id
LEFT JOIN positions pos_s ON pos_s.id = pc.secondary_position_id;

-- Текущий контракт тренера
CREATE VIEW coach_current_contract AS
SELECT
    c.id           AS coach_id,
    per.first_name,
    per.last_name,
    per.middle_name,
    cc.club_id,
    cc.role,
    cc.join_date,
    cc.contract_end_date,
    cc.salary
FROM coaches c
JOIN persons per         ON per.id = c.person_id
JOIN coach_contracts cc  ON cc.coach_id = c.id AND cc.is_active = TRUE;

-- Статистика игрока за матч
CREATE VIEW match_player_statistics AS
SELECT
    ml.match_id,
    ml.player_id,
    ml.minutes_played,
    COUNT(DISTINCT CASE WHEN mg.scorer_id        = ml.player_id THEN mg.id END) AS goals,
    COUNT(DISTINCT CASE WHEN mg.assist_player_id = ml.player_id THEN mg.id END) AS assists,
    COUNT(DISTINCT CASE WHEN mc.card_type = 'yellow' THEN mc.id END)            AS yellow_cards,
    COUNT(DISTINCT CASE WHEN mc.card_type = 'red'    THEN mc.id END)            AS red_cards
FROM match_lineups ml
LEFT JOIN match_goals mg
    ON  mg.match_id = ml.match_id
    AND (mg.scorer_id = ml.player_id OR mg.assist_player_id = ml.player_id)
LEFT JOIN match_cards mc
    ON  mc.match_id = ml.match_id
    AND mc.player_id = ml.player_id
GROUP BY ml.match_id, ml.player_id, ml.minutes_played;

-- Сезонная сводка по игроку
CREATE VIEW season_player_summary AS
SELECT
    ml.player_id,
    ts.season_id,
    COUNT(DISTINCT ml.match_id)                                                  AS matches_played,
    COALESCE(SUM(ml.minutes_played), 0)                                          AS total_minutes,
    COUNT(DISTINCT CASE WHEN mg.scorer_id        = ml.player_id THEN mg.id END) AS goals,
    COUNT(DISTINCT CASE WHEN mg.assist_player_id = ml.player_id THEN mg.id END) AS assists,
    COUNT(DISTINCT CASE WHEN mc.card_type = 'yellow' THEN mc.id END)            AS yellow_cards,
    COUNT(DISTINCT CASE WHEN mc.card_type = 'red'    THEN mc.id END)            AS red_cards
FROM match_lineups ml
JOIN matches m             ON ml.match_id = m.id
JOIN tournament_seasons ts ON m.tournament_season_id = ts.id
LEFT JOIN match_goals mg
    ON  mg.match_id = ml.match_id
    AND (mg.scorer_id = ml.player_id OR mg.assist_player_id = ml.player_id)
LEFT JOIN match_cards mc
    ON  mc.match_id = ml.match_id
    AND mc.player_id = ml.player_id
GROUP BY ml.player_id, ts.season_id;

-- Сводка бюджета за сезон
CREATE VIEW season_budget_summary AS
SELECT
    cb.club_id,
    cb.season_id,
    SUM(CASE WHEN cb.direction = 'income'  THEN cb.amount ELSE 0          END) AS total_income,
    SUM(CASE WHEN cb.direction = 'expense' THEN cb.amount ELSE 0          END) AS total_expense,
    SUM(CASE WHEN cb.direction = 'income'  THEN cb.amount ELSE -cb.amount END) AS net_balance
FROM club_budget cb
GROUP BY cb.club_id, cb.season_id;
