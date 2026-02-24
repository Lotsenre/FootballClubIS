namespace FootballClubIS.Models.Admin
{
    public class AdminUserRow
    {
        public int Id { get; set; }
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public string RoleDisplay => Role switch
        {
            "player"  => "Игрок",
            "coach"   => "Тренер",
            "finance" => "Финансист",
            "admin"   => "Администратор",
            _         => Role
        };
        public string StatusDisplay => IsActive ? "Активен" : "Заблокирован";
        public string LastLoginDisplay => LastLoginAt.HasValue
            ? LastLoginAt.Value.ToString("dd.MM.yyyy HH:mm")
            : "Никогда";
    }
}
