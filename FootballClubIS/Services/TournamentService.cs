using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.ViewModels;
using Npgsql;

namespace FootballClubIS.Services
{
    public static class TournamentService
    {
        public static async Task<List<(int Id, string Name, string Type)>> GetTournamentsAsync()
        {
            var result = new List<(int, string, string)>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                const string sql = "SELECT id, name, COALESCE(type::text,'league') FROM competitions ORDER BY name";
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add((r.GetInt32(0), r.GetString(1), r.GetString(2)));
            }
            catch { }
            return result;
        }

        public static async Task<List<TournamentStandingRow>> GetStandingsAsync(int competitionId)
        {
            var result = new List<TournamentStandingRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                const string sql = @"
SELECT
    ROW_NUMBER() OVER (ORDER BY points DESC, (goals_for - goals_against) DESC) AS pos,
    cl.name AS team,
    ts.played, ts.won, ts.drawn, ts.lost,
    ts.goals_for, ts.goals_against, ts.points
FROM tournament_standings ts
JOIN clubs cl ON cl.id = ts.club_id
WHERE ts.competition_id = @cid
ORDER BY ts.points DESC, (ts.goals_for - ts.goals_against) DESC";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", competitionId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new TournamentStandingRow
                    {
                        Position      = (int)(long)r.GetValue(0),
                        TeamName      = r.GetString(1),
                        Played        = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2)),
                        Won           = r.IsDBNull(3) ? 0 : Convert.ToInt32(r.GetValue(3)),
                        Drawn         = r.IsDBNull(4) ? 0 : Convert.ToInt32(r.GetValue(4)),
                        Lost          = r.IsDBNull(5) ? 0 : Convert.ToInt32(r.GetValue(5)),
                        GoalsFor      = r.IsDBNull(6) ? 0 : Convert.ToInt32(r.GetValue(6)),
                        GoalsAgainst  = r.IsDBNull(7) ? 0 : Convert.ToInt32(r.GetValue(7)),
                        Points        = r.IsDBNull(8) ? 0 : Convert.ToInt32(r.GetValue(8))
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<MatchInfo>> GetTournamentMatchesAsync(int competitionId)
        {
            var result = new List<MatchInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                const string sql = @"
SELECT m.id, ch.name, ch.logo_path, ca.name, ca.logo_path, m.match_date, m.status::text, m.home_score, m.away_score, comp.name
FROM matches m
JOIN clubs ch ON ch.id=m.home_club_id
JOIN clubs ca ON ca.id=m.away_club_id
LEFT JOIN competitions comp ON comp.id=m.competition_id
WHERE m.competition_id=@cid
ORDER BY m.match_date DESC LIMIT 50";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", competitionId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchInfo
                    {
                        Id          = r.GetInt32(0),
                        HomeTeam    = r.GetString(1),
                        HomeLogo    = r.IsDBNull(2) ? null : r.GetString(2),
                        AwayTeam    = r.GetString(3),
                        AwayLogo    = r.IsDBNull(4) ? null : r.GetString(4),
                        MatchDate   = r.GetDateTime(5),
                        Status      = r.GetString(6),
                        HomeScore   = r.IsDBNull(7) ? null : r.GetInt32(7),
                        AwayScore   = r.IsDBNull(8) ? null : r.GetInt32(8),
                        Competition = r.IsDBNull(9) ? null : r.GetString(9)
                    });
            }
            catch { }
            return result;
        }
    }
}