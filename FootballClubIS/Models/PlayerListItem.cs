namespace FootballClubIS.Models
{
    public class PlayerListItem
    {
        public int     PlayerId      { get; set; }
        public int?    UserId        { get; set; }
        public int?    ShirtNumber   { get; set; }
        public string  FullName      { get; set; } = "";
        public string? PositionCode  { get; set; }
        public string? PositionGroup { get; set; }
        public string? PhotoPath           { get; set; }
        public string? Nationality         { get; set; }
        public string? NationalityFlagPath { get; set; }

        // Status info for lineup selection
        public string? UnavailableReason { get; set; }  // "injured", "suspended", or null
        public bool IsAvailable => string.IsNullOrEmpty(UnavailableReason);
    }
}