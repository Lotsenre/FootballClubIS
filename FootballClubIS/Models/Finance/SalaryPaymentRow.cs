namespace FootballClubIS.Models.Finance
{
    public class SalaryPaymentRow
    {
        public int     Id          { get; set; }
        public string  PersonName  { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public decimal Amount      { get; set; }
        public string  PaymentType { get; set; } = string.Empty;
        public bool    IsPaid      { get; set; }
        public string? Notes       { get; set; }

        public string AmountDisplay => $"{Amount:N0} ₽";
        public string DateDisplay   => PaymentDate.ToString("dd.MM.yyyy");
        public string StatusDisplay => IsPaid ? "Выплачено" : "Ожидается";
        public string TypeDisplay   => PaymentType == "salary" ? "Оклад"
                                     : PaymentType == "bonus"  ? "Бонус"
                                     : PaymentType;
    }
}
