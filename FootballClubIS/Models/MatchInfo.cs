using System;

namespace FootballClubIS.Models
{
    public class MatchInfo
    {
        public int Id         { get; set; }
        public int HomeClubId { get; set; }
        public int AwayClubId { get; set; }
        public string HomeTeam { get; set; } = "";
        public string AwayTeam { get; set; } = "";
        public string? HomeLogo { get; set; }
        public string? AwayLogo { get; set; }
        public DateTime MatchDate { get; set; }
        public string? Competition { get; set; }
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public string Status { get; set; } = "planned";

        public bool IsFinished => Status == "finished";

        public string ScoreDisplay => IsFinished && HomeScore.HasValue && AwayScore.HasValue
            ? $"{HomeScore}:{AwayScore}"
            : "-:-";

        public string DateDisplay => MatchDate.ToString("d MMMM yyyy года");
    }
}
