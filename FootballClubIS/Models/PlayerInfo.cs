using System;
using System.Collections.Generic;

namespace FootballClubIS.Models
{
    public class PlayerInfo
    {
        public int PlayerId { get; set; }
        public int PersonId { get; set; }
        public int? UserId { get; set; }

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
        public string? PhotoPath { get; set; }
        public string? Achievements { get; set; }

        // Flag
        public string? NationalityFlagPath { get; set; }

        // Agent
        public string? AgentName { get; set; }

        // Physical
        public int? HeightCm { get; set; }
        public string? DominantFoot { get; set; }

        // Club
        public string? ClubName     { get; set; }
        public string? ClubLogoPath { get; set; }

        // Contract (from player_current_contract view)
        public int? ShirtNumber { get; set; }
        public string? MainPosition { get; set; }       // position code
        public string? SecondaryPosition { get; set; }  // position code
        public DateTime? JoinDate { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? Salary { get; set; }

        // Market value (latest from player_market_values)
        public decimal? MarketValue { get; set; }
        public List<(DateTime Date, decimal Value)> MarketValueHistory { get; set; } = new();

        // Stats (aggregated from season_player_summary)
        public int MatchesPlayed { get; set; }
        public int Goals { get; set; }
        public int Assists { get; set; }
        public int YellowCards { get; set; }
        public int RedCards { get; set; }
        public int Starts { get; set; }
        public double TotalMinutes { get; set; }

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

        public string HeightDisplay => HeightCm.HasValue
            ? $"Рост: {HeightCm.Value / 100.0:0.00} м"
            : "";

        public string DominantFootDisplay => DominantFoot switch
        {
            "left"  => "Ударная нога: Левая",
            "right" => "Ударная нога: Правая",
            "both"  => "Ударная нога: Обе",
            _       => ""
        };

        public string MarketValueDisplay => MarketValue.HasValue
            ? $"{MarketValue.Value / 1_000_000m:N2} млн €"
            : "Н/Д";

        public string JoinDateDisplay => JoinDate.HasValue
            ? $"В команде с: {JoinDate.Value:dd MMMM yyyy} года"
            : "";

        public string ContractEndDisplay => ContractEndDate.HasValue
            ? $"Контракт до: {ContractEndDate.Value:dd MMMM yyyy} года"
            : "";

        public double StartPercentage => MatchesPlayed > 0
            ? Math.Round(Starts * 100.0 / MatchesPlayed, 1) : 0;

        public double AvgMinutesPercent => MatchesPlayed > 0
            ? Math.Min(100, Math.Round(TotalMinutes / MatchesPlayed / 90.0 * 100, 1)) : 0;

        public double AssistRatePercent => MatchesPlayed > 0
            ? Math.Min(100, Math.Round(Assists * 100.0 / MatchesPlayed, 1)) : 0;
    }
}
