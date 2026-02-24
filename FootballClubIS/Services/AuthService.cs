using System;
using System.Threading.Tasks;
using FootballClubIS.Models;
using Npgsql;

namespace FootballClubIS.Services
{
    public static class AuthService
    {
        public static async Task<User?> AuthenticateAsync(string email, string password)
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                "SELECT id, email, password_hash, role::text, " +
                "COALESCE(is_active, true) AS is_active, last_login_at, created_at " +
                "FROM users WHERE LOWER(email) = @email", conn);
            cmd.Parameters.AddWithValue("email", email.Trim().ToLower());

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            var user = new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Email = reader.GetString(reader.GetOrdinal("email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
                Role = reader.GetString(reader.GetOrdinal("role")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
                LastLoginAt = reader.IsDBNull(reader.GetOrdinal("last_login_at"))
                    ? null
                    : reader.GetDateTime(reader.GetOrdinal("last_login_at")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
            };

            if (!user.IsActive)
                return null;

            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                return null;

            await reader.CloseAsync();

            // Обновляем last_login_at
            await using var updateCmd = new NpgsqlCommand(
                "UPDATE users SET last_login_at = @now WHERE id = @id", conn);
            updateCmd.Parameters.AddWithValue("now", DateTime.UtcNow);
            updateCmd.Parameters.AddWithValue("id", user.Id);
            await updateCmd.ExecuteNonQueryAsync();

            user.LastLoginAt = DateTime.UtcNow;
            return user;
        }
    }
}
