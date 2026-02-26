using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FootballClubIS.Models;
using Npgsql;

namespace FootballClubIS.Services
{
    public static class PlayerDataService
    {
        /// <summary>Loads full player profile by user_id.</summary>
        public static async Task<PlayerInfo?> GetPlayerInfoAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            PlayerInfo? info = null;

            // 1. Base player + person + contract + agent
            const string sql = @"
SELECT
    pl.id            AS player_id,
    pl.person_id,
    pl.user_id,
    pl.height_cm,
    pl.dominant_foot::text,
    per.first_name,
    per.last_name,
    per.middle_name,
    per.birth_date,
    per.place_of_birth,
    per.nationality,
    per.photo_path,
    per.achievements,
    a.contact_person AS agent_name,
    pcc.shirt_number,
    pcc.main_position,
    pcc.secondary_position,
    pcc.join_date,
    pcc.contract_end_date,
    pcc.salary,
    cl.name      AS club_name,
    cl.logo_path AS club_logo_path
FROM players pl
JOIN persons per ON per.id = pl.person_id
LEFT JOIN agents a ON a.id = per.agent_id
LEFT JOIN player_current_contract pcc ON pcc.player_id = pl.id
LEFT JOIN clubs cl ON cl.id = pcc.club_id
WHERE pl.user_id = @userId";

            await using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("userId", userId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var rawPhoto    = reader.IsDBNull(reader.GetOrdinal("photo_path"))     ? null : reader.GetString(reader.GetOrdinal("photo_path"));
                    var rawLogo     = reader.IsDBNull(reader.GetOrdinal("club_logo_path")) ? null : reader.GetString(reader.GetOrdinal("club_logo_path"));
                    var nationality = reader.IsDBNull(reader.GetOrdinal("nationality"))    ? null : reader.GetString(reader.GetOrdinal("nationality"));

                    info = new PlayerInfo
                    {
                        PlayerId       = reader.GetInt32(reader.GetOrdinal("player_id")),
                        PersonId       = reader.GetInt32(reader.GetOrdinal("person_id")),
                        UserId         = userId,
                        HeightCm       = reader.IsDBNull(reader.GetOrdinal("height_cm"))    ? null : reader.GetInt32(reader.GetOrdinal("height_cm")),
                        DominantFoot   = reader.IsDBNull(reader.GetOrdinal("dominant_foot")) ? null : reader.GetString(reader.GetOrdinal("dominant_foot")),
                        FirstName      = reader.GetString(reader.GetOrdinal("first_name")),
                        LastName       = reader.GetString(reader.GetOrdinal("last_name")),
                        MiddleName     = reader.IsDBNull(reader.GetOrdinal("middle_name"))   ? null : reader.GetString(reader.GetOrdinal("middle_name")),
                        BirthDate      = reader.IsDBNull(reader.GetOrdinal("birth_date"))    ? null : reader.GetDateTime(reader.GetOrdinal("birth_date")),
                        PlaceOfBirth   = reader.IsDBNull(reader.GetOrdinal("place_of_birth"))? null : reader.GetString(reader.GetOrdinal("place_of_birth")),
                        Nationality    = nationality,
                        PhotoPath      = ImagePathHelper.Resolve(rawPhoto),
                        Achievements   = reader.IsDBNull(reader.GetOrdinal("achievements"))  ? null : reader.GetString(reader.GetOrdinal("achievements")),
                        AgentName      = reader.IsDBNull(reader.GetOrdinal("agent_name"))    ? null : reader.GetString(reader.GetOrdinal("agent_name")),
                        ShirtNumber    = reader.IsDBNull(reader.GetOrdinal("shirt_number"))  ? null : reader.GetInt32(reader.GetOrdinal("shirt_number")),
                        MainPosition   = reader.IsDBNull(reader.GetOrdinal("main_position")) ? null : reader.GetString(reader.GetOrdinal("main_position")),
                        SecondaryPosition = reader.IsDBNull(reader.GetOrdinal("secondary_position")) ? null : reader.GetString(reader.GetOrdinal("secondary_position")),
                        JoinDate       = reader.IsDBNull(reader.GetOrdinal("join_date"))     ? null : reader.GetDateTime(reader.GetOrdinal("join_date")),
                        ContractEndDate= reader.IsDBNull(reader.GetOrdinal("contract_end_date")) ? null : reader.GetDateTime(reader.GetOrdinal("contract_end_date")),
                        Salary         = reader.IsDBNull(reader.GetOrdinal("salary"))        ? null : reader.GetDecimal(reader.GetOrdinal("salary")),
                        ClubName       = reader.IsDBNull(reader.GetOrdinal("club_name"))     ? null : reader.GetString(reader.GetOrdinal("club_name")),
                        ClubLogoPath   = ImagePathHelper.Resolve(rawLogo),
                        NationalityFlagPath = ImagePathHelper.ResolveFlag(nationality)
                    };
                }
            }

            if (info == null) return null;

            // 2. Aggregate stats (all seasons)
            const string statsSql = @"
SELECT
    COALESCE(SUM(s.matches_played), 0) AS total_matches,
    COALESCE(SUM(s.total_minutes),  0) AS total_minutes,
    COALESCE(SUM(s.goals),          0) AS total_goals,
    COALESCE(SUM(s.assists),        0) AS total_assists,
    COALESCE(SUM(s.yellow_cards),   0) AS yellow_cards,
    COALESCE(SUM(s.red_cards),      0) AS red_cards
FROM season_player_summary s
WHERE s.player_id = @pid";

            await using (var cmd = new NpgsqlCommand(statsSql, conn))
            {
                cmd.Parameters.AddWithValue("pid", info.PlayerId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    // COUNT/SUM return bigint in Postgres, use Convert for safety
                    info.MatchesPlayed  = Convert.ToInt32(r.GetValue(0));
                    info.TotalMinutes   = Convert.ToDouble(r.GetValue(1));
                    info.Goals          = Convert.ToInt32(r.GetValue(2));
                    info.Assists        = Convert.ToInt32(r.GetValue(3));
                    info.YellowCards    = Convert.ToInt32(r.GetValue(4));
                    info.RedCards       = Convert.ToInt32(r.GetValue(5));
                }
            }

            // 3. Starting lineup count
            const string startSql = @"
SELECT COUNT(*) FROM match_lineups
WHERE player_id = @pid AND is_starting = TRUE";

            await using (var cmd = new NpgsqlCommand(startSql, conn))
            {
                cmd.Parameters.AddWithValue("pid", info.PlayerId);
                var scalar = await cmd.ExecuteScalarAsync();
                info.Starts = scalar == null ? 0 : Convert.ToInt32(scalar);
            }

            // 4. Market value history
            const string mvSql = @"
SELECT value_eur, valuation_date
FROM player_market_values
WHERE player_id = @pid
ORDER BY valuation_date ASC";

            await using (var cmd = new NpgsqlCommand(mvSql, conn))
            {
                cmd.Parameters.AddWithValue("pid", info.PlayerId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var val  = r.GetDecimal(0);
                    var date = r.GetDateTime(1);
                    info.MarketValueHistory.Add((date, val));
                }
            }

            if (info.MarketValueHistory.Count > 0)
                info.MarketValue = info.MarketValueHistory[^1].Value;

            return info;
        }

        /// <summary>Loads full player profile by player id (pl.id).</summary>
        public static async Task<PlayerInfo?> GetPlayerInfoByPlayerIdAsync(int playerId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            PlayerInfo? info = null;

            const string sql = @"
SELECT
    pl.id            AS player_id,
    pl.person_id,
    pl.user_id,
    pl.height_cm,
    pl.dominant_foot::text,
    per.first_name,
    per.last_name,
    per.middle_name,
    per.birth_date,
    per.place_of_birth,
    per.nationality,
    per.photo_path,
    per.achievements,
    a.contact_person AS agent_name,
    pcc.shirt_number,
    pcc.main_position,
    pcc.secondary_position,
    pcc.join_date,
    pcc.contract_end_date,
    pcc.salary,
    cl.name      AS club_name,
    cl.logo_path AS club_logo_path
FROM players pl
JOIN persons per ON per.id = pl.person_id
LEFT JOIN agents a ON a.id = per.agent_id
LEFT JOIN player_current_contract pcc ON pcc.player_id = pl.id
LEFT JOIN clubs cl ON cl.id = pcc.club_id
WHERE pl.id = @pid";

            await using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("pid", playerId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var rawPhoto2    = reader.IsDBNull(reader.GetOrdinal("photo_path"))     ? null : reader.GetString(reader.GetOrdinal("photo_path"));
                    var rawLogo2     = reader.IsDBNull(reader.GetOrdinal("club_logo_path")) ? null : reader.GetString(reader.GetOrdinal("club_logo_path"));
                    var nationality2 = reader.IsDBNull(reader.GetOrdinal("nationality"))    ? null : reader.GetString(reader.GetOrdinal("nationality"));

                    info = new PlayerInfo
                    {
                        PlayerId          = reader.GetInt32(reader.GetOrdinal("player_id")),
                        PersonId          = reader.GetInt32(reader.GetOrdinal("person_id")),
                        UserId            = reader.IsDBNull(reader.GetOrdinal("user_id"))          ? null : reader.GetInt32(reader.GetOrdinal("user_id")),
                        HeightCm          = reader.IsDBNull(reader.GetOrdinal("height_cm"))        ? null : reader.GetInt32(reader.GetOrdinal("height_cm")),
                        DominantFoot      = reader.IsDBNull(reader.GetOrdinal("dominant_foot"))    ? null : reader.GetString(reader.GetOrdinal("dominant_foot")),
                        FirstName         = reader.GetString(reader.GetOrdinal("first_name")),
                        LastName          = reader.GetString(reader.GetOrdinal("last_name")),
                        MiddleName        = reader.IsDBNull(reader.GetOrdinal("middle_name"))      ? null : reader.GetString(reader.GetOrdinal("middle_name")),
                        BirthDate         = reader.IsDBNull(reader.GetOrdinal("birth_date"))       ? null : reader.GetDateTime(reader.GetOrdinal("birth_date")),
                        PlaceOfBirth      = reader.IsDBNull(reader.GetOrdinal("place_of_birth"))   ? null : reader.GetString(reader.GetOrdinal("place_of_birth")),
                        Nationality       = nationality2,
                        PhotoPath         = ImagePathHelper.Resolve(rawPhoto2),
                        Achievements      = reader.IsDBNull(reader.GetOrdinal("achievements"))     ? null : reader.GetString(reader.GetOrdinal("achievements")),
                        AgentName         = reader.IsDBNull(reader.GetOrdinal("agent_name"))       ? null : reader.GetString(reader.GetOrdinal("agent_name")),
                        ShirtNumber       = reader.IsDBNull(reader.GetOrdinal("shirt_number"))     ? null : reader.GetInt32(reader.GetOrdinal("shirt_number")),
                        MainPosition      = reader.IsDBNull(reader.GetOrdinal("main_position"))    ? null : reader.GetString(reader.GetOrdinal("main_position")),
                        SecondaryPosition = reader.IsDBNull(reader.GetOrdinal("secondary_position")) ? null : reader.GetString(reader.GetOrdinal("secondary_position")),
                        JoinDate          = reader.IsDBNull(reader.GetOrdinal("join_date"))        ? null : reader.GetDateTime(reader.GetOrdinal("join_date")),
                        ContractEndDate   = reader.IsDBNull(reader.GetOrdinal("contract_end_date")) ? null : reader.GetDateTime(reader.GetOrdinal("contract_end_date")),
                        Salary            = reader.IsDBNull(reader.GetOrdinal("salary"))           ? null : reader.GetDecimal(reader.GetOrdinal("salary")),
                        ClubName          = reader.IsDBNull(reader.GetOrdinal("club_name"))        ? null : reader.GetString(reader.GetOrdinal("club_name")),
                        ClubLogoPath      = ImagePathHelper.Resolve(rawLogo2),
                        NationalityFlagPath = ImagePathHelper.ResolveFlag(nationality2)
                    };
                }
            }

            if (info == null) return null;

            const string statsSql = @"
SELECT
    COALESCE(SUM(s.matches_played), 0) AS total_matches,
    COALESCE(SUM(s.total_minutes),  0) AS total_minutes,
    COALESCE(SUM(s.goals),          0) AS total_goals,
    COALESCE(SUM(s.assists),        0) AS total_assists,
    COALESCE(SUM(s.yellow_cards),   0) AS yellow_cards,
    COALESCE(SUM(s.red_cards),      0) AS red_cards
FROM season_player_summary s
WHERE s.player_id = @pid2";

            await using (var cmd = new NpgsqlCommand(statsSql, conn))
            {
                cmd.Parameters.AddWithValue("pid2", info.PlayerId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    info.MatchesPlayed = Convert.ToInt32(r.GetValue(0));
                    info.TotalMinutes  = Convert.ToDouble(r.GetValue(1));
                    info.Goals         = Convert.ToInt32(r.GetValue(2));
                    info.Assists       = Convert.ToInt32(r.GetValue(3));
                    info.YellowCards   = Convert.ToInt32(r.GetValue(4));
                    info.RedCards      = Convert.ToInt32(r.GetValue(5));
                }
            }

            const string startSql = @"SELECT COUNT(*) FROM match_lineups WHERE player_id = @pid3 AND is_starting = TRUE";
            await using (var cmd = new NpgsqlCommand(startSql, conn))
            {
                cmd.Parameters.AddWithValue("pid3", info.PlayerId);
                var scalar = await cmd.ExecuteScalarAsync();
                info.Starts = scalar == null ? 0 : Convert.ToInt32(scalar);
            }

            const string mvSql = @"
SELECT value_eur, valuation_date
FROM player_market_values
WHERE player_id = @pid4
ORDER BY valuation_date ASC";
            await using (var cmd = new NpgsqlCommand(mvSql, conn))
            {
                cmd.Parameters.AddWithValue("pid4", info.PlayerId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    info.MarketValueHistory.Add((r.GetDateTime(1), r.GetDecimal(0)));
            }

            if (info.MarketValueHistory.Count > 0)
                info.MarketValue = info.MarketValueHistory[^1].Value;

            return info;
        }

        public static async Task<List<MatchInfo>> GetPlayerMatchesAsync(int playerId)
        {
            var result = new List<MatchInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT DISTINCT
    m.id,
    m.home_club_id, m.away_club_id,
    ch.name  AS home_team, ch.logo_path AS home_logo,
    ca.name  AS away_team, ca.logo_path AS away_logo,
    m.match_date,
    m.status::text,
    m.home_score,
    m.away_score,
    t.name AS competition_name
FROM matches m
JOIN clubs ch ON ch.id = m.home_club_id
JOIN clubs ca ON ca.id = m.away_club_id
LEFT JOIN tournament_seasons ts ON ts.id = m.tournament_season_id
LEFT JOIN tournaments t ON t.id = ts.tournament_id
LEFT JOIN match_lineups ml ON ml.match_id = m.id AND ml.player_id = @pid
LEFT JOIN player_contracts pc ON pc.player_id = @pid AND pc.is_active = TRUE
WHERE ml.player_id IS NOT NULL
   OR (pc.club_id IS NOT NULL AND (m.home_club_id = pc.club_id OR m.away_club_id = pc.club_id) AND m.status != 'finished')
ORDER BY m.match_date DESC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("pid", playerId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new MatchInfo
                {
                    Id          = reader.GetInt32(0),
                    HomeClubId  = reader.GetInt32(1),
                    AwayClubId  = reader.GetInt32(2),
                    HomeTeam    = reader.GetString(3),
                    HomeLogo    = ImagePathHelper.Resolve(reader.IsDBNull(4) ? null : reader.GetString(4)),
                    AwayTeam    = reader.GetString(5),
                    AwayLogo    = ImagePathHelper.Resolve(reader.IsDBNull(6) ? null : reader.GetString(6)),
                    MatchDate   = reader.GetDateTime(7),
                    Status      = reader.GetString(8),
                    HomeScore   = reader.IsDBNull(9)  ? null : reader.GetInt32(9),
                    AwayScore   = reader.IsDBNull(10) ? null : reader.GetInt32(10),
                    Competition = reader.IsDBNull(11) ? null : reader.GetString(11)
                });
            }
            return result;
        }

        public static async Task<List<(DateTime Date, string TypeColor, string TimeColor)>>
            GetPlayerTrainingDotsAsync(int playerId, int year, int month)
        {
            var result = new List<(DateTime, string, string)>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT t.training_date, t.type::text, t.time_of_day::text
FROM trainings t
JOIN player_contracts pc ON pc.player_id = @pid AND pc.is_active = TRUE
WHERE t.club_id = pc.club_id
  AND EXTRACT(YEAR FROM t.training_date)  = @year
  AND EXTRACT(MONTH FROM t.training_date) = @month
ORDER BY t.training_date";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("pid",   playerId);
            cmd.Parameters.AddWithValue("year",  year);
            cmd.Parameters.AddWithValue("month", month);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var date = r.GetDateTime(0);
                var type = r.GetString(1);
                var tod  = r.GetString(2);
                result.Add((date, TrainingHelper.TypeColor(type), TrainingHelper.TimeColor(tod)));
            }
            return result;
        }

        public static async Task<List<(DateTime Date, string? OpponentLogoPath)>>
            GetPlayerMatchScheduleAsync(int playerId, int year, int month)
        {
            var result = new List<(DateTime, string?)>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT m.match_date,
       CASE WHEN m.home_club_id = pc.club_id THEN ca.logo_path ELSE ch.logo_path END AS opponent_logo
FROM matches m
JOIN clubs ch ON ch.id = m.home_club_id
JOIN clubs ca ON ca.id = m.away_club_id
JOIN player_contracts pc ON pc.player_id = @pid AND pc.is_active = TRUE
WHERE (m.home_club_id = pc.club_id OR m.away_club_id = pc.club_id)
  AND EXTRACT(YEAR  FROM m.match_date) = @year
  AND EXTRACT(MONTH FROM m.match_date) = @month
ORDER BY m.match_date";

            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("pid", playerId);
                cmd.Parameters.AddWithValue("year", year);
                cmd.Parameters.AddWithValue("month", month);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add((r.GetDateTime(0), ImagePathHelper.Resolve(r.IsDBNull(1) ? null : r.GetString(1))));
            }
            catch { }
            return result;
        }

        public static async Task<List<ContractInfo>> GetPlayerContractsAsync(int playerId)
        {
            var result = new List<ContractInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT
    pc.id, pc.join_date, pc.contract_end_date, pc.salary, pc.is_active,
    pos.full_name AS position_name
FROM player_contracts pc
JOIN positions pos ON pos.id = pc.main_position_id
WHERE pc.player_id = @pid
ORDER BY pc.join_date DESC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("pid", playerId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var posName = r.GetString(5);
                result.Add(new ContractInfo
                {
                    Id        = r.GetInt32(0),
                    StartDate = r.GetDateTime(1),
                    EndDate   = r.IsDBNull(2) ? null : r.GetDateTime(2),
                    Salary    = r.IsDBNull(3) ? null : r.GetDecimal(3),
                    IsActive  = r.GetBoolean(4),
                    Title     = $"Клубный контракт игрока"
                });
            }

            // Also add transfer contract rows if desired
            return result;
        }
    }
}
