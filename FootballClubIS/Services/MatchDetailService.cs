using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Npgsql;

namespace FootballClubIS.Services
{
    public class MatchDetailInfo
    {
        public int      Id          { get; set; }
        public string   HomeTeam    { get; set; } = "";
        public string   AwayTeam    { get; set; } = "";
        public int?     HomeScore   { get; set; }
        public int?     AwayScore   { get; set; }
        public DateTime MatchDate   { get; set; }
        public string?  Competition { get; set; }

        // Extended stats
        public int HomeShots { get; set; }
        public int AwayShots { get; set; }
        public int HomeShotsOnTarget { get; set; }
        public int AwayShotsOnTarget { get; set; }
        public int HomeFouls { get; set; }
        public int AwayFouls { get; set; }
        public int HomeCorners { get; set; }
        public int AwayCorners { get; set; }
        public int HomeOffsides { get; set; }
        public int AwayOffsides { get; set; }
        public int HomePossession { get; set; }
        public int AwayPossession { get; set; }
        public int HomeFreeKicks { get; set; }
        public int AwayFreeKicks { get; set; }
        public int HomeYellows { get; set; }
        public int AwayYellows { get; set; }
        public int HomeReds { get; set; }
        public int AwayReds { get; set; }

        public string ScoreDisplay => HomeScore.HasValue && AwayScore.HasValue
            ? $"{HomeScore} : {AwayScore}"
            : "- : -";
        public string DateDisplay => MatchDate.ToString("d MMMM yyyy");
    }

    public class MatchEventRow
    {
        public int    Minute     { get; set; }
        public string PlayerName { get; set; } = "";
        public string TeamName   { get; set; } = "";
        public string EventType  { get; set; } = "";

        public string MinuteDisplay => $"{Minute}'";
        public string Icon => EventType switch
        {
            "goal"         => "\u26BD",
            "yellow_card"  => "\uD83D\uDFE8",
            "red_card"     => "\uD83D\uDFE5",
            "substitution" => "\uD83D\uDD04",
            _              => "\u2022"
        };
    }

    public class MatchLineupRow
    {
        public int    ShirtNumber { get; set; }
        public string FullName    { get; set; } = "";
        public string? Position   { get; set; }
        public bool   IsStarter   { get; set; }
        public string Role        => IsStarter ? "Основа" : "Замена";
    }

    public static class MatchDetailService
    {
        public static async Task<MatchDetailInfo?> GetMatchInfoAsync(int matchId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT m.id,
       hc.name AS home_team,
       ac.name AS away_team,
       m.home_score, m.away_score,
       m.match_date,
       t.name AS competition,
       COALESCE(m.home_shots, 0), COALESCE(m.away_shots, 0),
       COALESCE(m.home_shots_on_target, 0), COALESCE(m.away_shots_on_target, 0),
       COALESCE(m.home_fouls, 0), COALESCE(m.away_fouls, 0),
       COALESCE(m.home_corners, 0), COALESCE(m.away_corners, 0),
       COALESCE(m.home_offsides, 0), COALESCE(m.away_offsides, 0),
       COALESCE(m.home_possession, 50), COALESCE(m.away_possession, 50),
       COALESCE(m.home_free_kicks, 0), COALESCE(m.away_free_kicks, 0),
       COALESCE(m.home_yellows, 0), COALESCE(m.away_yellows, 0),
       COALESCE(m.home_reds, 0), COALESCE(m.away_reds, 0)
FROM matches m
JOIN clubs hc ON hc.id = m.home_club_id
JOIN clubs ac ON ac.id = m.away_club_id
LEFT JOIN tournament_seasons ts ON ts.id = m.tournament_season_id
LEFT JOIN tournaments t ON t.id = ts.tournament_id
WHERE m.id = @id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                    return new MatchDetailInfo
                    {
                        Id               = r.GetInt32(0),
                        HomeTeam         = r.GetString(1),
                        AwayTeam         = r.GetString(2),
                        HomeScore        = r.IsDBNull(3) ? null : r.GetInt32(3),
                        AwayScore        = r.IsDBNull(4) ? null : r.GetInt32(4),
                        MatchDate        = r.GetDateTime(5),
                        Competition      = r.IsDBNull(6) ? null : r.GetString(6),
                        HomeShots        = r.GetInt32(7),
                        AwayShots        = r.GetInt32(8),
                        HomeShotsOnTarget= r.GetInt32(9),
                        AwayShotsOnTarget= r.GetInt32(10),
                        HomeFouls        = r.GetInt32(11),
                        AwayFouls        = r.GetInt32(12),
                        HomeCorners      = r.GetInt32(13),
                        AwayCorners      = r.GetInt32(14),
                        HomeOffsides     = r.GetInt32(15),
                        AwayOffsides     = r.GetInt32(16),
                        HomePossession   = r.GetInt32(17),
                        AwayPossession   = r.GetInt32(18),
                        HomeFreeKicks    = r.GetInt32(19),
                        AwayFreeKicks    = r.GetInt32(20),
                        HomeYellows      = r.GetInt32(21),
                        AwayYellows      = r.GetInt32(22),
                        HomeReds         = r.GetInt32(23),
                        AwayReds         = r.GetInt32(24)
                    };
            }
            catch { }
            return null;
        }

        public static async Task<List<MatchEventRow>> GetEventsAsync(int matchId)
        {
            var result = new List<MatchEventRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            // Goals
            try
            {
                const string goalSql = @"
SELECT mg.minute,
       per.last_name||' '||per.first_name,
       CASE WHEN m.home_club_id = pc.club_id THEN hc.name ELSE ac.name END,
       'goal'
FROM match_goals mg
JOIN players pl ON pl.id = mg.scorer_id
JOIN persons per ON per.id = pl.person_id
JOIN matches m ON m.id = mg.match_id
JOIN clubs hc ON hc.id = m.home_club_id
JOIN clubs ac ON ac.id = m.away_club_id
LEFT JOIN player_contracts pc ON pc.player_id = pl.id AND pc.is_active = TRUE
WHERE mg.match_id = @id
ORDER BY mg.minute";
                await using var cmd = new NpgsqlCommand(goalSql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchEventRow
                    {
                        Minute     = r.GetInt32(0),
                        PlayerName = r.GetString(1),
                        TeamName   = r.IsDBNull(2) ? "" : r.GetString(2),
                        EventType  = "goal"
                    });
            }
            catch { }

            // Cards
            try
            {
                const string cardSql = @"
SELECT mc.minute,
       per.last_name||' '||per.first_name,
       CASE WHEN m.home_club_id = pc.club_id THEN hc.name ELSE ac.name END,
       mc.card_type::text
FROM match_cards mc
JOIN players pl ON pl.id = mc.player_id
JOIN persons per ON per.id = pl.person_id
JOIN matches m ON m.id = mc.match_id
JOIN clubs hc ON hc.id = m.home_club_id
JOIN clubs ac ON ac.id = m.away_club_id
LEFT JOIN player_contracts pc ON pc.player_id = pl.id AND pc.is_active = TRUE
WHERE mc.match_id = @id
ORDER BY mc.minute";
                await using var cmd = new NpgsqlCommand(cardSql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var cardType = r.GetString(3);
                    result.Add(new MatchEventRow
                    {
                        Minute     = r.GetInt32(0),
                        PlayerName = r.GetString(1),
                        TeamName   = r.IsDBNull(2) ? "" : r.GetString(2),
                        EventType  = cardType == "red" ? "red_card" : "yellow_card"
                    });
                }
            }
            catch { }

            // Substitutions
            try
            {
                const string subSql = @"
SELECT ms.minute,
       pout.last_name||' '||pout.first_name || ' → ' || pin.last_name||' '||pin.first_name,
       CASE WHEN m.home_club_id = pc.club_id THEN hc.name ELSE ac.name END,
       'substitution'
FROM match_substitutions ms
JOIN players plout ON plout.id = ms.player_out_id
JOIN persons pout ON pout.id = plout.person_id
JOIN players plin ON plin.id = ms.player_in_id
JOIN persons pin ON pin.id = plin.person_id
JOIN matches m ON m.id = ms.match_id
JOIN clubs hc ON hc.id = m.home_club_id
JOIN clubs ac ON ac.id = m.away_club_id
LEFT JOIN player_contracts pc ON pc.player_id = plout.id AND pc.is_active = TRUE
WHERE ms.match_id = @id
ORDER BY ms.minute";
                await using var cmd = new NpgsqlCommand(subSql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchEventRow
                    {
                        Minute     = r.GetInt32(0),
                        PlayerName = r.GetString(1),
                        TeamName   = r.IsDBNull(2) ? "" : r.GetString(2),
                        EventType  = "substitution"
                    });
            }
            catch { }

            result.Sort((a, b) => a.Minute.CompareTo(b.Minute));
            return result;
        }

        public static async Task<List<MatchLineupRow>> GetLineupsAsync(int matchId, int clubId)
        {
            var result = new List<MatchLineupRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT COALESCE(pc.shirt_number, 0),
       per.last_name||' '||per.first_name AS full_name,
       pos.code,
       ml.is_starting
FROM match_lineups ml
JOIN players pl ON pl.id = ml.player_id
JOIN persons per ON per.id = pl.person_id
LEFT JOIN player_contracts pc ON pc.player_id = pl.id AND pc.is_active = TRUE
LEFT JOIN positions pos ON pos.id = pc.main_position_id
WHERE ml.match_id = @mid
  AND pc.club_id = @cid
ORDER BY ml.is_starting DESC, pc.shirt_number";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("mid", matchId);
                cmd.Parameters.AddWithValue("cid", clubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchLineupRow
                    {
                        ShirtNumber = r.GetInt32(0),
                        FullName    = r.GetString(1),
                        Position    = r.IsDBNull(2) ? null : r.GetString(2),
                        IsStarter   = r.GetBoolean(3)
                    });
            }
            catch { }
            return result;
        }
    }
}
