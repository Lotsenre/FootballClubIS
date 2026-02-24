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
            "goal"        => "⚽",
            "yellow_card" => "🟨",
            "red_card"    => "🟥",
            "substitution"=> "🔄",
            _             => "•"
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
       comp.name AS competition
FROM matches m
JOIN clubs hc   ON hc.id = m.home_club_id
JOIN clubs ac   ON ac.id = m.away_club_id
LEFT JOIN competitions comp ON comp.id = m.competition_id
WHERE m.id = @id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                    return new MatchDetailInfo
                    {
                        Id          = r.GetInt32(0),
                        HomeTeam    = r.GetString(1),
                        AwayTeam    = r.GetString(2),
                        HomeScore   = r.IsDBNull(3) ? null : r.GetInt32(3),
                        AwayScore   = r.IsDBNull(4) ? null : r.GetInt32(4),
                        MatchDate   = r.GetDateTime(5),
                        Competition = r.IsDBNull(6) ? null : r.GetString(6)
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

            const string sql = @"
SELECT me.minute,
       per.last_name||' '||per.first_name AS player_name,
       c.name AS team_name,
       me.event_type::text
FROM match_events me
JOIN players pl ON pl.id = me.player_id
JOIN persons per ON per.id = pl.person_id
JOIN clubs c ON c.id = me.club_id
WHERE me.match_id = @id
ORDER BY me.minute, me.id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchEventRow
                    {
                        Minute     = r.IsDBNull(0) ? 0 : r.GetInt32(0),
                        PlayerName = r.GetString(1),
                        TeamName   = r.IsDBNull(2) ? "" : r.GetString(2),
                        EventType  = r.IsDBNull(3) ? "" : r.GetString(3)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<MatchLineupRow>> GetLineupsAsync(int matchId, int clubId)
        {
            var result = new List<MatchLineupRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT COALESCE(ml.shirt_number, 0),
       per.last_name||' '||per.first_name AS full_name,
       pos.code,
       ml.is_starter
FROM match_lineups ml
JOIN players pl ON pl.id = ml.player_id
JOIN persons per ON per.id = pl.person_id
LEFT JOIN positions pos ON pos.id = ml.position_id
WHERE ml.match_id = @mid AND ml.club_id = @cid
ORDER BY ml.is_starter DESC, ml.shirt_number";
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
