namespace FootballClubIS.Models.Admin
{
    public class AdminMatchRow
    {
        public int Id { get; set; }
        public string HomeTeam { get; set; } = "";
        public string AwayTeam { get; set; } = "";
        public DateTime MatchDate { get; set; }
        public string? CompetitionName { get; set; }
        public string Status { get; set; } = "planned";
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public string ScoreDisplay =>
            (Status == "finished" && HomeScore.HasValue)
                ? $"{HomeScore}:{AwayScore}"
                : "-:-";
        public string DateDisplay => MatchDate.ToString("dd.MM.yyyy HH:mm");
        public string StatusDisplay => Status switch
        {
            "planned"     => "Запланирован",
            "in_progress" => "В процессе",
            "finished"    => "Завершён",
            "cancelled"   => "Отменён",
            _             => Status
        };
    }
}
