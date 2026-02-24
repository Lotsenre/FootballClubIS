using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceSalaryViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private string _filterType = "Все";
        private List<SalaryPaymentItem> _all = new();

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<SalaryPaymentItem> Payments { get; } = new();

        public string FilterType
        {
            get => _filterType;
            set { SetProperty(ref _filterType, value); ApplyFilter(); }
        }

        public string[] FilterTypes { get; } =
        {
            "Все",
            "Оклад",
            "Бонус",
            "Выплачено",
            "Ожидается"
        };

        public async Task LoadAsync(int clubId = 1)
        {
            IsLoading = true;
            try
            {
                _all = await FinanceService.GetSalaryPaymentsAsync(clubId);
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            var filtered = _filterType switch
            {
                "Оклад"       => _all.Where(x => x.PaymentType == "salary"),
                "Бонус"       => _all.Where(x => x.PaymentType == "bonus"),
                "Выплачено"  => _all.Where(x => x.IsPaid),
                "Ожидается"  => _all.Where(x => !x.IsPaid),
                _                                       => _all.AsEnumerable()
            };
            Payments.Clear();
            foreach (var p in filtered) Payments.Add(p);
        }
    }
}
