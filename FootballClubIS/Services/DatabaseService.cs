using Npgsql;

namespace FootballClubIS.Services
{
    public static class DatabaseService
    {
        private const string ConnectionString =
            "Host=localhost;Port=5433;Database=football_club;Username=postgres;Password=mel";

        public static NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(ConnectionString);
        }
    }
}
