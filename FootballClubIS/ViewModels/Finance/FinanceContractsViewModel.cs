using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceContractsViewModel : BaseViewModel
    {
        public enum ContractType { Player, Coach }

        private readonly ContractType _type;
        private bool _isLoading = true;
        private FinanceContractItem? _selectedContract;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<FinanceContractItem> Contracts { get; } = new();
        public string Title => _type == ContractType.Player
            ? "Контракты игроков"
            : "Контракты тренеров";

        public FinanceContractItem? SelectedContract
        {
            get => _selectedContract;
            set => SetProperty(ref _selectedContract, value);
        }

        public FinanceContractsViewModel(ContractType type) { _type = type; }

        public async Task LoadAsync(int clubId = 1)
        {
            IsLoading = true;
            Contracts.Clear();
            try
            {
                var list = _type == ContractType.Player
                    ? await FinanceService.GetPlayerContractsAsync(clubId)
                    : await FinanceService.GetCoachContractsAsync(clubId);
                foreach (var c in list) Contracts.Add(c);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
