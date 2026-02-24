using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FootballClubIS.Models;
using Npgsql;

namespace FootballClubIS.Services
{
    public static class CoachDataService
    {
        public static async Task<CoachInfo?> GetCoachInfoAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            CoachInfo? info = null;

            const string sql = @"
SELECT
    c.id            AS coach_id,
    c.person_id,
    c.user_id,
    c.license,
    per.first_name,
    per.last_name,
    per.middle_name,
    per.birth_date,
    per.place_of_birth,
    per.nationality,
    per.photo_path,
    per.achievements,
    a.contact_person AS agent_name,
    ccc.role::text,
    ccc.join_date,
    ccc.contract_end_date,
    ccc.salary,
    ccc.club_id
FROM coaches c
JOIN persons per ON per.id = c.person_id
LEFT JOIN agents a ON a.id = per.agent_id
LEFT JOIN coach_current_contract ccc ON ccc.coach_id = c.id
WHERE c.user_id = @userId";

            await using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("userId", userId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    info = new CoachInfo
                    {
                        CoachId        = reader.GetInt32(reader.GetOrdinal("coach_id")),
                        PersonId       = reader.GetInt32(reader.GetOrdinal("person_id")),
                        UserId         = userId,
                        License        = reader.IsDBNull(reader.GetOrdinal("license"))       ? null : reader.GetString(reader.GetOrdinal("license")),
                        FirstName      = reader.GetString(reader.GetOrdinal("first_name")),
                        LastName       = reader.GetString(reader.GetOrdinal("last_name")),
                        MiddleName     = reader.IsDBNull(reader.GetOrdinal("middle_name"))   ? null : reader.GetString(reader.GetOrdinal("middle_name")),
                        BirthDate      = reader.IsDBNull(reader.GetOrdinal("birth_date"))    ? null : reader.GetDateTime(reader.GetOrdinal("birth_date")),
                        PlaceOfBirth   = reader.IsDBNull(reader.GetOrdinal("place_of_birth"))? null : reader.GetString(reader.GetOrdinal("place_of_birth")),
                        Nationality    = reader.IsDBNull(reader.GetOrdinal("nationality"))   ? null : reader.GetString(reader.GetOrdinal("nationality")),
                        PhotoPath      = reader.IsDBNull(reader.GetOrdinal("photo_path"))    ? null : reader.GetString(reader.GetOrdinal("photo_path")),
                        Achievements   = reader.IsDBNull(reader.GetOrdinal("achievements"))  ? null : reader.GetString(reader.GetOrdinal("achievements")),
                        AgentName      = reader.IsDBNull(reader.GetOrdinal("agent_name"))    ? null : reader.GetString(reader.GetOrdinal("agent_name")),
                        Role           = reader.IsDBNull(reader.GetOrdinal("role"))          ? null : reader.GetString(reader.GetOrdinal("role")),
                        JoinDate       = reader.IsDBNull(reader.GetOrdinal("join_date"))     ? null : reader.GetDateTime(reader.GetOrdinal("join_date")),
                        ContractEndDate= reader.IsDBNull(reader.GetOrdinal("contract_end_date")) ? null : reader.GetDateTime(reader.GetOrdinal("contract_end_date")),
                        Salary         = reader.IsDBNull(reader.GetOrdinal("salary"))        ? null : reader.GetDecimal(reader.GetOrdinal("salary")),
                        ClubId         = reader.IsDBNull(reader.GetOrdinal("club_id"))       ? null : reader.GetInt32(reader.GetOrdinal("club_id"))
                    };
                }
            }

            if (info == null) return null;

            // Match stats (matches involving coach's club)
            if (info.ClubId.HasValue)
            {
                const string matchSql = @"
SELECT
    COUNT(*) AS total,
    SUM(CASE WHEN (m.home_club_id = @cid AND m.home_score > m.away_score)
              OR  (m.away_club_id = @cid AND m.away_score > m.home_score) THEN 1 ELSE 0 END) AS wins,
    SUM(CASE WHEN m.home_score = m.away_score THEN 1 ELSE 0 END) AS draws,
    SUM(CASE WHEN (m.home_club_id = @cid AND m.home_score < m.away_score)
              OR  (m.away_club_id = @cid AND m.away_score < m.home_score) THEN 1 ELSE 0 END) AS losses
FROM matches m
WHERE (m.home_club_id = @cid OR m.away_club_id = @cid)
  AND m.status = 'finished'";

                await using var cmd = new NpgsqlCommand(matchSql, conn);
                cmd.Parameters.AddWithValue("cid", info.ClubId.Value);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    info.MatchesTotal = r.IsDBNull(0) ? 0 : Convert.ToInt32(r.GetValue(0));
                    info.Wins         = r.IsDBNull(1) ? 0 : Convert.ToInt32(r.GetValue(1));
                    info.Draws        = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2));
                    info.Losses       = r.IsDBNull(3) ? 0 : Convert.ToInt32(r.GetValue(3));
                }
            }

            return info;
        }

        public static async Task<List<MatchInfo>> GetCoachMatchesAsync(int clubId)
        {
            var result = new List<MatchInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT
    m.id,
    ch.name AS home_team, ch.logo_path AS home_logo,
    ca.name AS away_team, ca.logo_path AS away_logo,
    m.match_date, m.status::text, m.home_score, m.away_score
FROM matches m
JOIN clubs ch ON ch.id = m.home_club_id
JOIN clubs ca ON ca.id = m.away_club_id
WHERE m.home_club_id = @cid OR m.away_club_id = @cid
ORDER BY m.match_date DESC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("cid", clubId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new MatchInfo
                {
                    Id        = reader.GetInt32(0),
                    HomeTeam  = reader.GetString(1),
                    HomeLogo  = reader.IsDBNull(2) ? null : reader.GetString(2),
                    AwayTeam  = reader.GetString(3),
                    AwayLogo  = reader.IsDBNull(4) ? null : reader.GetString(4),
                    MatchDate = reader.GetDateTime(5),
                    Status    = reader.GetString(6),
                    HomeScore = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    AwayScore = reader.IsDBNull(8) ? null : reader.GetInt32(8)
                });
            }
            return result;
        }

        public static async Task<List<(DateTime Date, string TypeColor, string TimeColor)>>
            GetCoachTrainingDotsAsync(int coachId, int year, int month)
        {
            var result = new List<(DateTime, string, string)>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT training_date, type::text, time_of_day::text
FROM trainings
WHERE coach_id = @cid
  AND EXTRACT(YEAR  FROM training_date) = @year
  AND EXTRACT(MONTH FROM training_date) = @month
ORDER BY training_date";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("cid",   coachId);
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

        public static async Task<List<PlayerListItem>> GetClubPlayersAsync(int clubId)
        {
            var result = new List<PlayerListItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT
    pl.id,
    pc.shirt_number,
    per.last_name, per.first_name, per.middle_name,
    pos.code AS position_code,
    pos.position_group::text AS position_group
FROM player_contracts pc
JOIN players pl  ON pl.id  = pc.player_id
JOIN persons per ON per.id = pl.person_id
JOIN positions pos ON pos.id = pc.main_position_id
WHERE pc.club_id = @cid AND pc.is_active = TRUE
ORDER BY pos.position_group, per.last_name";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("cid", clubId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var ln = r.GetString(2);
                var fn = r.GetString(3);
                var mn = r.IsDBNull(4) ? null : r.GetString(4);
                var fullName = string.IsNullOrEmpty(mn) ? $"{ln} {fn}" : $"{ln} {fn} {mn}";
                result.Add(new PlayerListItem
                {
                    PlayerId      = r.GetInt32(0),
                    ShirtNumber   = r.IsDBNull(1) ? null : r.GetInt32(1),
                    FullName      = fullName,
                    PositionCode  = r.IsDBNull(5) ? null : r.GetString(5),
                    PositionGroup = r.IsDBNull(6) ? null : r.GetString(6)
                });
            }
            return result;
        }

        public static async Task<List<ContractInfo>> GetCoachContractsAsync(int coachId)
        {
            var result = new List<ContractInfo>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT cc.id, cc.join_date, cc.contract_end_date, cc.salary, cc.is_active, cc.role::text,
       cl.name AS club_name
FROM coach_contracts cc
JOIN clubs cl ON cl.id = cc.club_id
WHERE cc.coach_id = @cid
ORDER BY cc.join_date DESC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("cid", coachId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                result.Add(new ContractInfo
                {
                    Id        = r.GetInt32(0),
                    StartDate = r.GetDateTime(1),
                    EndDate   = r.IsDBNull(2) ? null : r.GetDateTime(2),
                    Salary    = r.IsDBNull(3) ? null : r.GetDecimal(3),
                    IsActive  = r.GetBoolean(4),
                    Title     = "Клубный контракт тренера"
                });
            }
            return result;
        }
    }
}
