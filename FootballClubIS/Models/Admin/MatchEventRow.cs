namespace FootballClubIS.Models.Admin
{
    public class MatchEventRow
    {
        public int Id { get; set; }
        public string EventType { get; set; } = "";
        public int Minute { get; set; }
        public string PlayerName { get; set; } = "";
        public string? AssistPlayerName { get; set; }
        public string? Notes { get; set; }
        public string EventTypeDisplay => EventType switch
        {
            "goal"             => "⚽ Гол",
            "yellow_card"      => "🟨 Жёлтая",
            "red_card"         => "🟥 Красная",
            "substitution_in"  => "↑ Вход",
            "substitution_out" => "↓ Выход",
            _                  => EventType
        };
    }
}
