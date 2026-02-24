using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceDashboardViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private BudgetSummary _budget = new();

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public BudgetSummary Budget { get => _budget; set => SetProperty(ref _budget, value); }

        public IEnumerable<ISeries> FlowSeries { get; private set; } = Enumerable.Empty<ISeries>();

        public string BalanceDisplay => $"{Budget.TotalBalance:N0} ₽";
        public string PayrollDisplay => $"{Budget.PayrollMonthly:N0} ₽/мес";
        public string TransferDisplay => $"€ {Budget.TransferBudget / 1_000_000:F1}M";

        public async Task LoadAsync(int clubId = 1)
        {
            IsLoading = true;
            try
            {
                Budget = await FinanceService.GetBudgetSummaryAsync(clubId);

                var income  = new LineSeries<decimal>
                {
                    Name   = "Доходы",
                    Values = Budget.MonthlyFlow.Select(x => x.Income).ToArray(),
                    Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(76, 175, 80)),
                    Fill   = null,
                    GeometrySize = 4
                };
                var expense = new LineSeries<decimal>
                {
                    Name   = "Расходы",
                    Values = Budget.MonthlyFlow.Select(x => x.Expense).ToArray(),
                    Stroke = new LiveChartsCore.SkiaSharpView.Painting.SolidColorPaint(new SkiaSharp.SKColor(244, 67, 54)),
                    Fill   = null,
                    GeometrySize = 4
                };
                FlowSeries = new ISeries[] { income, expense };
                OnPropertyChanged(nameof(FlowSeries));
                OnPropertyChanged(nameof(BalanceDisplay));
                OnPropertyChanged(nameof(PayrollDisplay));
                OnPropertyChanged(nameof(TransferDisplay));
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
