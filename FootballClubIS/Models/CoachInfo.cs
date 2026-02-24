using System;

namespace FootballClubIS.Models
{
    public class CoachInfo
    {
        public int CoachId { get; set; }
        public int PersonId { get; set; }
        public int? UserId { get; set; }
        public string? License { get; set; }
        public int? ClubId { get; set; }

        // Personal
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string? MiddleName { get; set; }
        public string FullName => string.IsNullOrWhiteSpace(MiddleName)
            ? $"{LastName} {FirstName}"
            : $"{LastName} {FirstName} {MiddleName}";

        public DateTime? BirthDate { get; set; }
        public string? PlaceOfBirth { get; set; }
        public string? Nationality { get; set; }
        public string? PhotoPath    { get; set; }
        public string? Achievements { get; set; }
        public string? ClubName     { get; set; }
        public string? ClubLogoPath { get; set; }

        // Agent
        public string? AgentName { get; set; }

        // Contract
        public string? Role { get; set; }
        public DateTime? JoinDate { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? Salary { get; set; }

        // Match stats
        public int MatchesTotal { get; set; }
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }

        // Computed display
        public string AgeDisplay
        {
            get
            {
                if (!BirthDate.HasValue) return "";
                int age = (int)((DateTime.Today - BirthDate.Value).TotalDays / 365.25);
                return $"Род./возраст {BirthDate.Value:dd MMMM yyyy г.} ({age})";
            }
        }

        public string LicenseDisplay => !string.IsNullOrEmpty(License)
            ? $"Тренерская лицензия: {License}" : "";

        public string RoleDisplay => Role switch
        {
            "head_coach"       => "Заведующий ОИТ",
            "assistant"        => "Ассистент тренера",
            "goalkeeper_coach" => "Тренер вратарей",
            "fitness_coach"    => "Тренер по физподготовке",
            _                  => Role ?? ""
        };

        public string AgentDisplay => !string.IsNullOrEmpty(AgentName)
            ? $"Агент: {AgentName}" : "";

        public string JoinDateDisplay => JoinDate.HasValue
            ? $"В команде с: {JoinDate.Value:dd MMMM yyyy} года" : "";

        public string ContractEndDisplay => ContractEndDate.HasValue
            ? $"Контракт до: {ContractEndDate.Value:dd MMMM yyyy} года" : "";

        public double WinPercent => MatchesTotal > 0
            ? Math.Round(Wins * 100.0 / MatchesTotal, 1) : 0;

        public double DrawPercent => MatchesTotal > 0
            ? Math.Round(Draws * 100.0 / MatchesTotal, 1) : 0;

        public double LossPercent => MatchesTotal > 0
            ? Math.Round(Losses * 100.0 / MatchesTotal, 1) : 0;
    }
}
