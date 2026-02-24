using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Npgsql;

namespace FootballClubIS.Services
{
    public class AdminSystemStats
    {
        public int          TotalUsers      { get; set; }
        public int          BlockedAccounts { get; set; }
        public List<string> RecentEvents    { get; set; } = new();
    }

    public class AdminUserItem
    {
        public int      Id        { get; set; }
        public string   Email     { get; set; } = "";
        public string   Role      { get; set; } = "";
        public bool     IsActive  { get; set; }
        public DateTime? LastLogin { get; set; }

        public string StatusDisplay  => IsActive ? "Активен" : "Заблокирован";
        public string LastLoginDisplay => LastLogin.HasValue ? LastLogin.Value.ToString("dd.MM.yyyy HH:mm") : "—";
    }

    public class AdminMatchItem
    {
        public int      Id           { get; set; }
        public string   HomeTeam     { get; set; } = "";
        public string   AwayTeam     { get; set; } = "";
        public DateTime MatchDate    { get; set; }
        public int?     HomeScore    { get; set; }
        public int?     AwayScore    { get; set; }
        public string?  Competition  { get; set; }
        public string   Status       { get; set; } = "";

        public string ScoreDisplay => HomeScore.HasValue && AwayScore.HasValue
            ? $"{HomeScore} : {AwayScore}"
            : "—";
        public string DateDisplay => MatchDate.ToString("dd.MM.yyyy");
    }

    public class AdminTournamentItem
    {
        public int    Id     { get; set; }
        public string Name   { get; set; } = "";
        public string Type   { get; set; } = "";
        public string Season { get; set; } = "";
        public int    TeamsCount { get; set; }
    }

    public class AdminPlayerItem
    {
        public int     PlayerId    { get; set; }
        public string  FullName    { get; set; } = "";
        public string? Position    { get; set; }
        public string? Nationality { get; set; }
        public string? Club        { get; set; }
        public DateTime? DateOfBirth { get; set; }

        public string AgeDisplay => DateOfBirth.HasValue
            ? $"{(int)((DateTime.Today - DateOfBirth.Value).TotalDays / 365.25)} лет"
            : "—";
    }

    public class AdminReferenceClub
    {
        public int    Id      { get; set; }
        public string Name    { get; set; } = "";
        public string City    { get; set; } = "";
        public string Country { get; set; } = "";
    }

    public static class AdminService
    {
        public static async Task<AdminSystemStats> GetSystemStatsAsync()
        {
            var stats = new AdminSystemStats();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            try
            {
                const string sql = "SELECT COUNT(*), SUM(CASE WHEN is_active=FALSE THEN 1 ELSE 0 END) FROM users";
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    stats.TotalUsers      = r.IsDBNull(0) ? 0 : (int)(long)r.GetValue(0);
                    stats.BlockedAccounts = r.IsDBNull(1) ? 0 : (int)(long)r.GetValue(1);
                }
            }
            catch { }

            try
            {
                const string evSql = @"
SELECT u.email || ' (' || u.role::text || ') — вход: ' ||
       COALESCE(TO_CHAR(u.last_login_at, 'DD.MM.YYYY HH24:MI'), 'никогда')
FROM users u
WHERE u.last_login_at IS NOT NULL
ORDER BY u.last_login_at DESC
LIMIT 10";
                await using var cmd = new NpgsqlCommand(evSql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    stats.RecentEvents.Add(r.GetString(0));
            }
            catch { }

            return stats;
        }

        public static async Task<List<AdminUserItem>> GetUsersAsync()
        {
            var result = new List<AdminUserItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT id, email, role::text, is_active, last_login_at
FROM users
ORDER BY id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminUserItem
                    {
                        Id        = r.GetInt32(0),
                        Email     = r.GetString(1),
                        Role      = r.IsDBNull(2) ? "" : r.GetString(2),
                        IsActive  = r.GetBoolean(3),
                        LastLogin = r.IsDBNull(4) ? null : r.GetDateTime(4)
                    });
            }
            catch { }
            return result;
        }

        public static async Task SetUserActiveAsync(int userId, bool isActive)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "UPDATE users SET is_active=@active WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("active", isActive);
            cmd.Parameters.AddWithValue("id", userId);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task CreateUserAsync(string email, string role, string passwordHash)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO users (email, password_hash, role, is_active) VALUES (@e, @p, @r::user_role, TRUE)",
                conn);
            cmd.Parameters.AddWithValue("e", email);
            cmd.Parameters.AddWithValue("p", passwordHash);
            cmd.Parameters.AddWithValue("r", role);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task DeleteUserAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "UPDATE users SET is_active=FALSE WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("id", userId);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task<List<AdminMatchItem>> GetMatchesAsync()
        {
            var result = new List<AdminMatchItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT m.id,
       hc.name AS home_team,
       ac.name AS away_team,
       m.match_date,
       m.home_score,
       m.away_score,
       comp.name AS competition,
       m.status::text
FROM matches m
JOIN clubs hc   ON hc.id = m.home_club_id
JOIN clubs ac   ON ac.id = m.away_club_id
LEFT JOIN competitions comp ON comp.id = m.competition_id
ORDER BY m.match_date DESC
LIMIT 200";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminMatchItem
                    {
                        Id          = r.GetInt32(0),
                        HomeTeam    = r.GetString(1),
                        AwayTeam    = r.GetString(2),
                        MatchDate   = r.GetDateTime(3),
                        HomeScore   = r.IsDBNull(4) ? null : r.GetInt32(4),
                        AwayScore   = r.IsDBNull(5) ? null : r.GetInt32(5),
                        Competition = r.IsDBNull(6) ? null : r.GetString(6),
                        Status      = r.IsDBNull(7) ? "" : r.GetString(7)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<AdminTournamentItem>> GetTournamentsAsync()
        {
            var result = new List<AdminTournamentItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT c.id, c.name, c.type::text,
       COALESCE(s.name, '—') AS season,
       (SELECT COUNT(*) FROM season_teams st WHERE st.competition_id=c.id AND st.season_id=s.id)
FROM competitions c
LEFT JOIN seasons s ON s.id = (
    SELECT st2.season_id FROM season_teams st2 WHERE st2.competition_id=c.id
    ORDER BY st2.season_id DESC LIMIT 1)
ORDER BY c.name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminTournamentItem
                    {
                        Id         = r.GetInt32(0),
                        Name       = r.GetString(1),
                        Type       = r.IsDBNull(2) ? "" : r.GetString(2),
                        Season     = r.IsDBNull(3) ? "—" : r.GetString(3),
                        TeamsCount = r.IsDBNull(4) ? 0 : (int)(long)r.GetValue(4)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<AdminPlayerItem>> GetPlayersAsync()
        {
            var result = new List<AdminPlayerItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT pl.id,
       per.last_name||' '||per.first_name AS full_name,
       pos.code,
       per.nationality,
       cl.name AS club,
       per.date_of_birth
FROM players pl
JOIN persons per ON per.id = pl.person_id
LEFT JOIN player_contracts pc ON pc.player_id = pl.id AND pc.is_active = TRUE
LEFT JOIN positions pos ON pos.id = pc.main_position_id
LEFT JOIN clubs cl ON cl.id = pc.club_id
ORDER BY per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminPlayerItem
                    {
                        PlayerId    = r.GetInt32(0),
                        FullName    = r.GetString(1),
                        Position    = r.IsDBNull(2)  ? null : r.GetString(2),
                        Nationality = r.IsDBNull(3)  ? null : r.GetString(3),
                        Club        = r.IsDBNull(4)  ? null : r.GetString(4),
                        DateOfBirth = r.IsDBNull(5)  ? null : r.GetDateTime(5)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<AdminReferenceClub>> GetClubsAsync()
        {
            var result = new List<AdminReferenceClub>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = "SELECT id, name, city, country FROM clubs ORDER BY name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminReferenceClub
                    {
                        Id      = r.GetInt32(0),
                        Name    = r.GetString(1),
                        City    = r.IsDBNull(2) ? "" : r.GetString(2),
                        Country = r.IsDBNull(3) ? "" : r.GetString(3)
                    });
            }
            catch { }
            return result;
        }
    }
}
