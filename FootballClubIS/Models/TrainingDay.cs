using System;
using System.Collections.Generic;

namespace FootballClubIS.Models
{
    /// <summary>
    /// Represents a single day cell in the training calendar.
    /// </summary>
    public class CalendarDay
    {
        public DateTime Date { get; set; }
        public bool IsCurrentMonth { get; set; }

        public int DayNumber => Date.Day;

        public string WeekdayAbbr => Date.DayOfWeek switch
        {
            DayOfWeek.Monday    => "ПН",
            DayOfWeek.Tuesday   => "ВТ",
            DayOfWeek.Wednesday => "СР",
            DayOfWeek.Thursday  => "ЧТ",
            DayOfWeek.Friday    => "ПТ",
            DayOfWeek.Saturday  => "СБ",
            DayOfWeek.Sunday    => "ВС",
            _                   => ""
        };

        /// <summary>Hex color strings for each training dot on this day.</summary>
        public List<string> TrainingColors { get; set; } = new();
    }

    public class LegendItem
    {
        public string Label { get; set; } = "";
        public string Color { get; set; } = "#000000";
    }
}
