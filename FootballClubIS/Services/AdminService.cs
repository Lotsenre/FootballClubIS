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
        public string StatusDisplay => Status switch
        {
            "planned"     => "Запланирован",
            "in_progress" => "Идёт",
            "finished"    => "Завершён",
            _             => Status
        };
    }

    public class AdminTournamentItem
    {
        public int    Id     { get; set; }
        public int    TournamentId { get; set; }
        public string Name   { get; set; } = "";
        public string Type   { get; set; } = "";
        public string Season { get; set; } = "";
        public int    TeamsCount { get; set; }

        public string TypeDisplay => Type switch
        {
            "league"   => "Лига",
            "cup"      => "Кубок",
            "friendly" => "Товарищеский",
            _          => Type
        };
    }

    public class AdminPlayerItem
    {
        public int     PlayerId    { get; set; }
        public int     PersonId    { get; set; }
        public string  FullName    { get; set; } = "";
        public string  FirstName   { get; set; } = "";
        public string  LastName    { get; set; } = "";
        public string? MiddleName  { get; set; }
        public string? Position    { get; set; }
        public int?    PositionId  { get; set; }
        public string? PositionGroup { get; set; }
        public string? Nationality { get; set; }
        public string? Club        { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public int?    ShirtNumber { get; set; }
        public decimal? MarketValue { get; set; }

        public string AgeDisplay => DateOfBirth.HasValue
            ? $"{(int)((DateTime.Today - DateOfBirth.Value).TotalDays / 365.25)} лет"
            : "—";
    }

    public class PositionItem
    {
        public int    Id        { get; set; }
        public string Code      { get; set; } = "";
        public string FullName  { get; set; } = "";
        public string Group     { get; set; } = "";
        public override string ToString() => FullName;
    }

    public class AdminReferenceClub
    {
        public int    Id      { get; set; }
        public string Name    { get; set; } = "";
        public string City    { get; set; } = "";
        public string Stadium { get; set; } = "";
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

        public static async Task UpdateMatchAsync(int matchId, string status, int? homeScore, int? awayScore)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
UPDATE matches SET status = @status::match_status,
                   home_score = @hs,
                   away_score = @as
WHERE id = @id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", matchId);
            cmd.Parameters.AddWithValue("status", status);
            cmd.Parameters.AddWithValue("hs", homeScore ?? 0);
            cmd.Parameters.AddWithValue("as", awayScore ?? 0);
            await cmd.ExecuteNonQueryAsync();
        }

        public class SeasonItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public override string ToString() => Name;
        }

        public static async Task<List<SeasonItem>> GetSeasonsAsync()
        {
            var result = new List<SeasonItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = "SELECT id, name FROM seasons ORDER BY start_date DESC";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new SeasonItem { Id = r.GetInt32(0), Name = r.GetString(1) });
            }
            catch { }
            return result;
        }

        public static async Task<List<AdminMatchItem>> GetMatchesAsync(int? tournamentSeasonId = null, int? seasonId = null)
        {
            var result = new List<AdminMatchItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            var sql = @"
SELECT m.id,
       hc.name AS home_team,
       ac.name AS away_team,
       m.match_date,
       m.home_score,
       m.away_score,
       t.name AS competition,
       m.status::text
FROM matches m
JOIN clubs hc ON hc.id = m.home_club_id
JOIN clubs ac ON ac.id = m.away_club_id
LEFT JOIN tournament_seasons ts ON ts.id = m.tournament_season_id
LEFT JOIN tournaments t ON t.id = ts.tournament_id";
            var conditions = new System.Collections.Generic.List<string>();
            if (tournamentSeasonId.HasValue)
                conditions.Add("m.tournament_season_id = @tsId");
            if (seasonId.HasValue)
                conditions.Add("ts.season_id = @sId");
            if (conditions.Count > 0)
                sql += " WHERE " + string.Join(" AND ", conditions);
            sql += " ORDER BY m.match_date DESC LIMIT 200";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                if (tournamentSeasonId.HasValue)
                    cmd.Parameters.AddWithValue("tsId", tournamentSeasonId.Value);
                if (seasonId.HasValue)
                    cmd.Parameters.AddWithValue("sId", seasonId.Value);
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
SELECT ts.id,
       t.name,
       t.type::text,
       COALESCE(s.name, '—') AS season,
       (SELECT COUNT(DISTINCT club_id) FROM (
            SELECT m.home_club_id AS club_id FROM matches m WHERE m.tournament_season_id = ts.id
            UNION
            SELECT m.away_club_id FROM matches m WHERE m.tournament_season_id = ts.id
        ) clubs) AS teams_count,
       t.id AS tournament_id
FROM tournament_seasons ts
JOIN tournaments t ON t.id = ts.tournament_id
JOIN seasons s ON s.id = ts.season_id
WHERE t.type != 'friendly'
ORDER BY s.start_date DESC, t.name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new AdminTournamentItem
                    {
                        Id           = r.GetInt32(0),
                        Name         = r.GetString(1),
                        Type         = r.IsDBNull(2) ? "" : r.GetString(2),
                        Season       = r.IsDBNull(3) ? "—" : r.GetString(3),
                        TeamsCount   = r.IsDBNull(4) ? 0 : (int)(long)r.GetValue(4),
                        TournamentId = r.GetInt32(5)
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
       per.birth_date,
       pos.position_group::text,
       pc.shirt_number,
       (SELECT pmv.value_eur FROM player_market_values pmv WHERE pmv.player_id = pl.id ORDER BY pmv.valuation_date DESC LIMIT 1),
       per.id AS person_id,
       per.first_name,
       per.last_name,
       per.middle_name,
       pc.main_position_id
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
                        PlayerId      = r.GetInt32(0),
                        FullName      = r.GetString(1),
                        Position      = r.IsDBNull(2)  ? null : r.GetString(2),
                        Nationality   = r.IsDBNull(3)  ? null : r.GetString(3),
                        Club          = r.IsDBNull(4)  ? null : r.GetString(4),
                        DateOfBirth   = r.IsDBNull(5)  ? null : r.GetDateTime(5),
                        PositionGroup = r.IsDBNull(6)  ? null : r.GetString(6),
                        ShirtNumber   = r.IsDBNull(7)  ? null : r.GetInt32(7),
                        MarketValue   = r.IsDBNull(8)  ? null : r.GetDecimal(8),
                        PersonId      = r.GetInt32(9),
                        FirstName     = r.GetString(10),
                        LastName      = r.GetString(11),
                        MiddleName    = r.IsDBNull(12) ? null : r.GetString(12),
                        PositionId    = r.IsDBNull(13) ? null : r.GetInt32(13)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<PositionItem>> GetPositionsAsync()
        {
            var result = new List<PositionItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = "SELECT id, code, full_name, position_group::text FROM positions ORDER BY id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new PositionItem
                    {
                        Id       = r.GetInt32(0),
                        Code     = r.GetString(1),
                        FullName = r.GetString(2),
                        Group    = r.IsDBNull(3) ? "" : r.GetString(3)
                    });
            }
            catch { }
            return result;
        }

        public static async Task UpdatePlayerAsync(int playerId, int personId,
            string firstName, string lastName, string? middleName,
            DateTime? birthDate, string? nationality,
            int? positionId, int? shirtNumber, decimal? marketValue,
            string? photoPath = null)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            // Update person data
            var personSql = @"
UPDATE persons SET first_name = @fn, last_name = @ln, middle_name = @mn,
                   birth_date = COALESCE(@bd, birth_date),
                   nationality = COALESCE(@nat, nationality)";
            if (photoPath != null)
                personSql += ", photo_path = @photo";
            personSql += " WHERE id = @pid";
            await using (var cmd = new NpgsqlCommand(personSql, conn))
            {
                cmd.Parameters.AddWithValue("pid", personId);
                cmd.Parameters.AddWithValue("fn", firstName);
                cmd.Parameters.AddWithValue("ln", lastName);
                cmd.Parameters.AddWithValue("mn", (object?)middleName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("bd", (object?)birthDate ?? DBNull.Value);
                cmd.Parameters.AddWithValue("nat", (object?)nationality ?? DBNull.Value);
                if (photoPath != null)
                    cmd.Parameters.AddWithValue("photo", photoPath);
                await cmd.ExecuteNonQueryAsync();
            }

            // Update contract data (position, shirt number)
            if (positionId.HasValue || shirtNumber.HasValue)
            {
                var sets = new System.Collections.Generic.List<string>();
                if (positionId.HasValue)  sets.Add("main_position_id = @posId");
                if (shirtNumber.HasValue) sets.Add("shirt_number = @sn");
                var contractSql = $"UPDATE player_contracts SET {string.Join(", ", sets)} WHERE player_id = @plid AND is_active = TRUE";
                await using var cmd = new NpgsqlCommand(contractSql, conn);
                cmd.Parameters.AddWithValue("plid", playerId);
                if (positionId.HasValue)  cmd.Parameters.AddWithValue("posId", positionId.Value);
                if (shirtNumber.HasValue) cmd.Parameters.AddWithValue("sn", shirtNumber.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            // Update market value
            if (marketValue.HasValue)
            {
                const string sql = @"
INSERT INTO player_market_values (player_id, valuation_date, value_eur)
VALUES (@plid, CURRENT_DATE, @mv)
ON CONFLICT (player_id, valuation_date) DO UPDATE SET value_eur = @mv";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("plid", playerId);
                cmd.Parameters.AddWithValue("mv", marketValue.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public static async Task UpdateClubAsync(int clubId, string name, string city, string stadium)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = "UPDATE clubs SET name = @name, city = @city, stadium_name = @stadium WHERE id = @id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", clubId);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("city", city);
            cmd.Parameters.AddWithValue("stadium", stadium);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task<List<AdminReferenceClub>> GetClubsAsync()
        {
            var result = new List<AdminReferenceClub>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = "SELECT id, name, city, COALESCE(stadium_name, '') FROM clubs ORDER BY name";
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
                        Stadium = r.GetString(3)
                    });
            }
            catch { }
            return result;
        }

        public class TournamentStandingRow
        {
            public int    Position  { get; set; }
            public string ClubName  { get; set; } = "";
            public int    Played    { get; set; }
            public int    Wins      { get; set; }
            public int    Draws     { get; set; }
            public int    Losses    { get; set; }
            public int    GoalsFor  { get; set; }
            public int    GoalsAgainst { get; set; }
            public int    Points    { get; set; }
            public string GoalDiffDisplay => GoalsFor - GoalsAgainst >= 0
                ? $"+{GoalsFor - GoalsAgainst}" : $"{GoalsFor - GoalsAgainst}";
        }

        public static async Task<List<TournamentStandingRow>> GetTournamentStandingsAsync(int tournamentSeasonId)
        {
            var result = new List<TournamentStandingRow>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
WITH club_stats AS (
    SELECT c.id AS club_id, c.name AS club_name,
           COUNT(m.id) AS played,
           SUM(CASE WHEN (m.home_club_id=c.id AND m.home_score>m.away_score) OR (m.away_club_id=c.id AND m.away_score>m.home_score) THEN 1 ELSE 0 END) AS wins,
           SUM(CASE WHEN m.home_score=m.away_score THEN 1 ELSE 0 END) AS draws,
           SUM(CASE WHEN (m.home_club_id=c.id AND m.home_score<m.away_score) OR (m.away_club_id=c.id AND m.away_score<m.home_score) THEN 1 ELSE 0 END) AS losses,
           SUM(CASE WHEN m.home_club_id=c.id THEN COALESCE(m.home_score,0) ELSE COALESCE(m.away_score,0) END) AS gf,
           SUM(CASE WHEN m.home_club_id=c.id THEN COALESCE(m.away_score,0) ELSE COALESCE(m.home_score,0) END) AS ga
    FROM clubs c
    JOIN matches m ON m.tournament_season_id=@tsId AND m.status='finished' AND (m.home_club_id=c.id OR m.away_club_id=c.id)
    GROUP BY c.id, c.name
)
SELECT club_name, played, wins, draws, losses, gf, ga,
       (wins*3 + draws) AS points
FROM club_stats
ORDER BY points DESC, (gf-ga) DESC, gf DESC";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("tsId", tournamentSeasonId);
                await using var r = await cmd.ExecuteReaderAsync();
                int pos = 1;
                while (await r.ReadAsync())
                    result.Add(new TournamentStandingRow
                    {
                        Position     = pos++,
                        ClubName     = r.GetString(0),
                        Played       = (int)(long)r.GetValue(1),
                        Wins         = (int)(long)r.GetValue(2),
                        Draws        = (int)(long)r.GetValue(3),
                        Losses       = (int)(long)r.GetValue(4),
                        GoalsFor     = (int)(long)r.GetValue(5),
                        GoalsAgainst = (int)(long)r.GetValue(6),
                        Points       = (int)(long)r.GetValue(7)
                    });
            }
            catch { }
            return result;
        }

        public static async Task UpdateTournamentAsync(int tournamentId, string name, string type)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = "UPDATE tournaments SET name = @name, type = @type::tournament_type WHERE id = @id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", tournamentId);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("type", type);
            await cmd.ExecuteNonQueryAsync();
        }

        // --- Match statistics ---

        public class MatchGoalItem
        {
            public int    Id         { get; set; }
            public string Scorer     { get; set; } = "";
            public string? Assist    { get; set; }
            public int    Minute     { get; set; }
            public string Display    => Assist != null ? $"{Minute}' {Scorer} (асс. {Assist})" : $"{Minute}' {Scorer}";
        }

        public class MatchCardItem
        {
            public int    Id       { get; set; }
            public string Player   { get; set; } = "";
            public string CardType { get; set; } = "";
            public int    Minute   { get; set; }
            public string Display  => $"{Minute}' {Player} — {(CardType == "yellow" ? "ЖК" : "КК")}";
        }

        public class MatchPlayerOption
        {
            public int    PlayerId { get; set; }
            public string FullName { get; set; } = "";
            public override string ToString() => FullName;
        }

        public static async Task<List<MatchGoalItem>> GetMatchGoalsAsync(int matchId)
        {
            var result = new List<MatchGoalItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
SELECT mg.id, sp.last_name||' '||sp.first_name,
       CASE WHEN mg.assist_player_id IS NOT NULL THEN ap.last_name||' '||ap.first_name END,
       mg.minute
FROM match_goals mg
JOIN players spl ON spl.id = mg.scorer_id
JOIN persons sp ON sp.id = spl.person_id
LEFT JOIN players apl ON apl.id = mg.assist_player_id
LEFT JOIN persons ap ON ap.id = apl.person_id
WHERE mg.match_id = @mid
ORDER BY mg.minute";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("mid", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchGoalItem
                    {
                        Id     = r.GetInt32(0),
                        Scorer = r.GetString(1),
                        Assist = r.IsDBNull(2) ? null : r.GetString(2),
                        Minute = r.GetInt32(3)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<MatchCardItem>> GetMatchCardsAsync(int matchId)
        {
            var result = new List<MatchCardItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
SELECT mc.id, p.last_name||' '||p.first_name, mc.card_type::text, mc.minute
FROM match_cards mc
JOIN players pl ON pl.id = mc.player_id
JOIN persons p ON p.id = pl.person_id
WHERE mc.match_id = @mid
ORDER BY mc.minute";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("mid", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchCardItem
                    {
                        Id       = r.GetInt32(0),
                        Player   = r.GetString(1),
                        CardType = r.GetString(2),
                        Minute   = r.GetInt32(3)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<MatchPlayerOption>> GetMatchPlayersAsync(int matchId)
        {
            var result = new List<MatchPlayerOption>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
SELECT DISTINCT pl.id, p.last_name||' '||p.first_name
FROM matches m
JOIN player_contracts pc ON pc.is_active = TRUE AND (pc.club_id = m.home_club_id OR pc.club_id = m.away_club_id)
JOIN players pl ON pl.id = pc.player_id
JOIN persons p ON p.id = pl.person_id
WHERE m.id = @mid
ORDER BY 2";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("mid", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new MatchPlayerOption
                    {
                        PlayerId = r.GetInt32(0),
                        FullName = r.GetString(1)
                    });
            }
            catch { }
            return result;
        }

        public static async Task AddMatchGoalAsync(int matchId, int scorerId, int? assistId, int minute)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
INSERT INTO match_goals (match_id, scorer_id, assist_player_id, minute)
VALUES (@mid, @sid, @aid, @min)";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("mid", matchId);
            cmd.Parameters.AddWithValue("sid", scorerId);
            cmd.Parameters.AddWithValue("aid", (object?)assistId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("min", minute);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task AddMatchCardAsync(int matchId, int playerId, string cardType, int minute)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
INSERT INTO match_cards (match_id, player_id, card_type, minute)
VALUES (@mid, @pid, @ct::card_type, @min)";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("mid", matchId);
            cmd.Parameters.AddWithValue("pid", playerId);
            cmd.Parameters.AddWithValue("ct", cardType);
            cmd.Parameters.AddWithValue("min", minute);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task DeleteMatchGoalAsync(int goalId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("DELETE FROM match_goals WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("id", goalId);
            await cmd.ExecuteNonQueryAsync();
        }

        public static async Task DeleteMatchCardAsync(int cardId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("DELETE FROM match_cards WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("id", cardId);
            await cmd.ExecuteNonQueryAsync();
        }

        public class MatchExtendedStats
        {
            public int HomeShots         { get; set; }
            public int AwayShots         { get; set; }
            public int HomeShotsOnTarget { get; set; }
            public int AwayShotsOnTarget { get; set; }
            public int HomeFouls         { get; set; }
            public int AwayFouls         { get; set; }
            public int HomeCorners       { get; set; }
            public int AwayCorners       { get; set; }
            public int HomeOffsides      { get; set; }
            public int AwayOffsides      { get; set; }
            public int HomePossession    { get; set; }
            public int AwayPossession    { get; set; }
            public int HomeFreeKicks     { get; set; }
            public int AwayFreeKicks     { get; set; }
            public int HomeYellows       { get; set; }
            public int AwayYellows       { get; set; }
            public int HomeReds          { get; set; }
            public int AwayReds          { get; set; }
        }

        public static async Task<MatchExtendedStats> GetMatchExtendedStatsAsync(int matchId)
        {
            var stats = new MatchExtendedStats();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
SELECT COALESCE(home_shots,0), COALESCE(away_shots,0),
       COALESCE(home_shots_on_target,0), COALESCE(away_shots_on_target,0),
       COALESCE(home_fouls,0), COALESCE(away_fouls,0),
       COALESCE(home_corners,0), COALESCE(away_corners,0),
       COALESCE(home_offsides,0), COALESCE(away_offsides,0),
       COALESCE(home_possession,50), COALESCE(away_possession,50),
       COALESCE(home_free_kicks,0), COALESCE(away_free_kicks,0),
       COALESCE(home_yellows,0), COALESCE(away_yellows,0),
       COALESCE(home_reds,0), COALESCE(away_reds,0)
FROM matches WHERE id = @id";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", matchId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    stats.HomeShots         = r.GetInt32(0);
                    stats.AwayShots         = r.GetInt32(1);
                    stats.HomeShotsOnTarget = r.GetInt32(2);
                    stats.AwayShotsOnTarget = r.GetInt32(3);
                    stats.HomeFouls         = r.GetInt32(4);
                    stats.AwayFouls         = r.GetInt32(5);
                    stats.HomeCorners       = r.GetInt32(6);
                    stats.AwayCorners       = r.GetInt32(7);
                    stats.HomeOffsides      = r.GetInt32(8);
                    stats.AwayOffsides      = r.GetInt32(9);
                    stats.HomePossession    = r.GetInt32(10);
                    stats.AwayPossession    = r.GetInt32(11);
                    stats.HomeFreeKicks     = r.GetInt32(12);
                    stats.AwayFreeKicks     = r.GetInt32(13);
                    stats.HomeYellows       = r.GetInt32(14);
                    stats.AwayYellows       = r.GetInt32(15);
                    stats.HomeReds          = r.GetInt32(16);
                    stats.AwayReds          = r.GetInt32(17);
                }
            }
            catch { }
            return stats;
        }

        public static async Task UpdateMatchExtendedStatsAsync(int matchId, MatchExtendedStats s)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
UPDATE matches SET
    home_shots=@hs, away_shots=@as2,
    home_shots_on_target=@hsot, away_shots_on_target=@asot,
    home_fouls=@hf, away_fouls=@af,
    home_corners=@hco, away_corners=@aco,
    home_offsides=@hof, away_offsides=@aof,
    home_possession=@hp, away_possession=@ap,
    home_free_kicks=@hfk, away_free_kicks=@afk,
    home_yellows=@hy, away_yellows=@ay,
    home_reds=@hr, away_reds=@ar
WHERE id=@id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", matchId);
            cmd.Parameters.AddWithValue("hs", s.HomeShots);
            cmd.Parameters.AddWithValue("as2", s.AwayShots);
            cmd.Parameters.AddWithValue("hsot", s.HomeShotsOnTarget);
            cmd.Parameters.AddWithValue("asot", s.AwayShotsOnTarget);
            cmd.Parameters.AddWithValue("hf", s.HomeFouls);
            cmd.Parameters.AddWithValue("af", s.AwayFouls);
            cmd.Parameters.AddWithValue("hco", s.HomeCorners);
            cmd.Parameters.AddWithValue("aco", s.AwayCorners);
            cmd.Parameters.AddWithValue("hof", s.HomeOffsides);
            cmd.Parameters.AddWithValue("aof", s.AwayOffsides);
            cmd.Parameters.AddWithValue("hp", s.HomePossession);
            cmd.Parameters.AddWithValue("ap", s.AwayPossession);
            cmd.Parameters.AddWithValue("hfk", s.HomeFreeKicks);
            cmd.Parameters.AddWithValue("afk", s.AwayFreeKicks);
            cmd.Parameters.AddWithValue("hy", s.HomeYellows);
            cmd.Parameters.AddWithValue("ay", s.AwayYellows);
            cmd.Parameters.AddWithValue("hr", s.HomeReds);
            cmd.Parameters.AddWithValue("ar", s.AwayReds);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
