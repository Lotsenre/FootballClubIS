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
            "Игроки",
            "Тренеры"
        };

        public async Task LoadAsync()
        {
            IsLoading = true;
            try
            {
                _all = await FinanceService.GetSalaryPaymentsAsync();
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            var filtered = _filterType switch
            {
                "Игроки"  => _all.Where(x => x.Role == "Игрок"),
                "Тренеры" => _all.Where(x => x.Role == "Тренер"),
                _         => _all.AsEnumerable()
            };
            Payments.Clear();
            foreach (var p in filtered) Payments.Add(p);
        }
    }
}
