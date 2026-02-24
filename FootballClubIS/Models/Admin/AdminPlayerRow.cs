namespace FootballClubIS.Models.Admin
{
    public class AdminPlayerRow
    {
        public int PlayerId { get; set; }
        public string FullName { get; set; } = "";
        public string? Nationality { get; set; }
        public int? ShirtNumber { get; set; }
        public string? PositionCode { get; set; }
        public decimal? MarketValue { get; set; }
        public string? PhotoPath { get; set; }
        public string MarketValueDisplay =>
            MarketValue.HasValue ? $"{MarketValue:N0} ₽" : "—";
    }
}
