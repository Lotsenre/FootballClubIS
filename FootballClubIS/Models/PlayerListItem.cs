namespace FootballClubIS.Models
{
    public class PlayerListItem
    {
        public int PlayerId { get; set; }
        public int? ShirtNumber { get; set; }
        public string FullName { get; set; } = "";
        public string? PositionCode { get; set; }
        public string? PositionGroup { get; set; }

        public string DisplayText =>
            $"{ShirtNumber?.ToString() ?? "-"} {FullName} {PositionCode}";
    }
}
