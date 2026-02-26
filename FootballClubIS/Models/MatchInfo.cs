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

        // Extended stats
        public int HomeShots { get; set; }
        public int AwayShots { get; set; }
        public int HomeShotsOnTarget { get; set; }
        public int AwayShotsOnTarget { get; set; }
        public int HomeFouls { get; set; }
        public int AwayFouls { get; set; }
        public int HomeCorners { get; set; }
        public int AwayCorners { get; set; }
        public int HomeOffsides { get; set; }
        public int AwayOffsides { get; set; }
        public int HomePossession { get; set; }
        public int AwayPossession { get; set; }
        public int HomeFreeKicks { get; set; }
        public int AwayFreeKicks { get; set; }
        public int HomeYellows { get; set; }
        public int AwayYellows { get; set; }
        public int HomeReds { get; set; }
        public int AwayReds { get; set; }

        public bool IsFinished => Status == "finished";

        public string ScoreDisplay => IsFinished && HomeScore.HasValue && AwayScore.HasValue
            ? $"{HomeScore}:{AwayScore}"
            : "-:-";

        public string DateDisplay => MatchDate.ToString("d MMMM yyyy года");
    }
}
