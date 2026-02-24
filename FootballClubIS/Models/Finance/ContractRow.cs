namespace FootballClubIS.Models.Finance
{
    public class ContractRow
    {
        public int      Id             { get; set; }
        public string   FullName       { get; set; } = string.Empty;
        public string   Role           { get; set; } = string.Empty;
        public DateTime StartDate      { get; set; }
        public DateTime? EndDate       { get; set; }
        public decimal? MonthlySalary  { get; set; }
        public decimal? AgentFee       { get; set; }
        public bool     IsActive       { get; set; }
        public bool     IsPlayer       { get; set; }

        public string StatusDisplay   => IsActive
            ? (EndDate.HasValue && (EndDate.Value - DateTime.Today).TotalDays < 90 ? "Истекает" : "Активен")
            : "Завершён";

        public string SalaryDisplay   => MonthlySalary.HasValue ? $"{MonthlySalary:N0} ₽/мес" : "—";
        public string AgentFeeDisplay => AgentFee.HasValue      ? $"{AgentFee:N0} ₽"           : "—";
        public string EndDateDisplay  => EndDate.HasValue        ? EndDate.Value.ToString("dd.MM.yyyy") : "—";
    }
}
