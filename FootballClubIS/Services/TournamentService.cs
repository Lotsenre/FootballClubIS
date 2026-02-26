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
        /// <summary>Returns tournaments for current season (latest season).</summary>
        public static async Task<List<(int TournamentSeasonId, string Name, string Type)>> GetTournamentsAsync()
        {
            var result = new List<(int, string, string)>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                const string sql = @"
SELECT ts.id, t.name, t.type::text
FROM tournament_seasons ts
JOIN tournaments t ON t.id = ts.tournament_id
JOIN seasons s ON s.id = ts.season_id
WHERE t.type != 'friendly'
  AND s.id = (SELECT id FROM seasons ORDER BY end_date DESC LIMIT 1)
ORDER BY t.name";
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add((r.GetInt32(0), r.GetString(1), r.GetString(2)));
            }
            catch { }
            return result;
        }

        /// <summary>Computes league standings from match results for a given tournament_season_id.</summary>
        public static async Task<List<TournamentStandingRow>> GetStandingsAsync(int tournamentSeasonId)
        {
            var result = new List<TournamentStandingRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                // Compute standings from finished matches
                const string sql = @"
WITH club_matches AS (
    SELECT
        club_id,
        SUM(played) AS played,
        SUM(won) AS won,
        SUM(drawn) AS drawn,
        SUM(lost) AS lost,
        SUM(gf) AS goals_for,
        SUM(ga) AS goals_against,
        SUM(won)*3 + SUM(drawn) AS points
    FROM (
        -- Home games
        SELECT m.home_club_id AS club_id,
               1 AS played,
               CASE WHEN m.home_score > m.away_score THEN 1 ELSE 0 END AS won,
               CASE WHEN m.home_score = m.away_score THEN 1 ELSE 0 END AS drawn,
               CASE WHEN m.home_score < m.away_score THEN 1 ELSE 0 END AS lost,
               COALESCE(m.home_score, 0) AS gf,
               COALESCE(m.away_score, 0) AS ga
        FROM matches m
        WHERE m.tournament_season_id = @tsid AND m.status = 'finished'
        UNION ALL
        -- Away games
        SELECT m.away_club_id AS club_id,
               1 AS played,
               CASE WHEN m.away_score > m.home_score THEN 1 ELSE 0 END AS won,
               CASE WHEN m.away_score = m.home_score THEN 1 ELSE 0 END AS drawn,
               CASE WHEN m.away_score < m.home_score THEN 1 ELSE 0 END AS lost,
               COALESCE(m.away_score, 0) AS gf,
               COALESCE(m.home_score, 0) AS ga
        FROM matches m
        WHERE m.tournament_season_id = @tsid AND m.status = 'finished'
    ) sub
    GROUP BY club_id
)
SELECT
    ROW_NUMBER() OVER (ORDER BY cm.points DESC, (cm.goals_for - cm.goals_against) DESC, cm.goals_for DESC) AS pos,
    cl.name,
    cl.logo_path,
    cm.played, cm.won, cm.drawn, cm.lost,
    cm.goals_for, cm.goals_against, cm.points
FROM club_matches cm
JOIN clubs cl ON cl.id = cm.club_id
ORDER BY cm.points DESC, (cm.goals_for - cm.goals_against) DESC, cm.goals_for DESC";

                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("tsid", tournamentSeasonId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new TournamentStandingRow
                    {
                        Position     = (int)(long)r.GetValue(0),
                        TeamName     = r.GetString(1),
                        TeamLogo     = ImagePathHelper.Resolve(r.IsDBNull(2) ? null : r.GetString(2)),
                        Played       = Convert.ToInt32(r.GetValue(3)),
                        Won          = Convert.ToInt32(r.GetValue(4)),
                        Drawn        = Convert.ToInt32(r.GetValue(5)),
                        Lost         = Convert.ToInt32(r.GetValue(6)),
                        GoalsFor     = Convert.ToInt32(r.GetValue(7)),
                        GoalsAgainst = Convert.ToInt32(r.GetValue(8)),
                        Points       = Convert.ToInt32(r.GetValue(9))
                    });
            }
            catch { }
            return result;
        }

        /// <summary>Returns matches for a given tournament_season_id.</summary>
        public static async Task<List<MatchInfo>> GetTournamentMatchesAsync(int tournamentSeasonId)
        {
            var result = new List<MatchInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            try
            {
                const string sql = @"
SELECT m.id, m.home_club_id, m.away_club_id,
       ch.name, ch.logo_path, ca.name, ca.logo_path,
       m.match_date, m.status::text, m.home_score, m.away_score,
       t.name AS comp_name
FROM matches m
JOIN clubs ch ON ch.id = m.home_club_id
JOIN clubs ca ON ca.id = m.away_club_id
LEFT JOIN tournament_seasons ts ON ts.id = m.tournament_season_id
LEFT JOIN tournaments t ON t.id = ts.tournament_id
WHERE m.tournament_season_id = @tsid
ORDER BY m.match_date DESC LIMIT 50";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("tsid", tournamentSeasonId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchInfo
                    {
                        Id          = r.GetInt32(0),
                        HomeClubId  = r.GetInt32(1),
                        AwayClubId  = r.GetInt32(2),
                        HomeTeam    = r.GetString(3),
                        HomeLogo    = ImagePathHelper.Resolve(r.IsDBNull(4) ? null : r.GetString(4)),
                        AwayTeam    = r.GetString(5),
                        AwayLogo    = ImagePathHelper.Resolve(r.IsDBNull(6) ? null : r.GetString(6)),
                        MatchDate   = r.GetDateTime(7),
                        Status      = r.GetString(8),
                        HomeScore   = r.IsDBNull(9)  ? null : r.GetInt32(9),
                        AwayScore   = r.IsDBNull(10) ? null : r.GetInt32(10),
                        Competition = r.IsDBNull(11) ? null : r.GetString(11)
                    });
            }
            catch { }
            return result;
        }
    }
}
