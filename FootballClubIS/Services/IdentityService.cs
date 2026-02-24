using System.Threading.Tasks;
using Npgsql;

namespace FootballClubIS.Services
{
    /// <summary>Resolves user_id → player_id / coach_id / club_id.</summary>
    public static class IdentityService
    {
        public static async Task<int> GetPlayerIdAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT id FROM players WHERE user_id = @uid", conn);
            cmd.Parameters.AddWithValue("uid", userId);
            var result = await cmd.ExecuteScalarAsync();
            return result is int i ? i : result is long l ? (int)l : 0;
        }

        public static async Task<int> GetCoachIdAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT id FROM coaches WHERE user_id = @uid", conn);
            cmd.Parameters.AddWithValue("uid", userId);
            var result = await cmd.ExecuteScalarAsync();
            return result is int i ? i : result is long l ? (int)l : 0;
        }

        public static async Task<int> GetCoachClubIdAsync(int userId)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"SELECT cc.club_id FROM coaches c
                  JOIN coach_contracts cc ON cc.coach_id = c.id AND cc.is_active = TRUE
                  WHERE c.user_id = @uid", conn);
            cmd.Parameters.AddWithValue("uid", userId);
            var result = await cmd.ExecuteScalarAsync();
            return result is int i ? i : result is long l ? (int)l : 0;
        }
    }
}
