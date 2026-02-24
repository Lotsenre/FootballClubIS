using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class CoachContractViewModel : BaseViewModel
    {
        private ObservableCollection<ContractInfo> _contracts = new();
        private bool _isLoading = true;
        private string _coachFullName = "";

        public ObservableCollection<ContractInfo> Contracts
        {
            get => _contracts;
            set => SetProperty(ref _contracts, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string CoachFullName
        {
            get => _coachFullName;
            set => SetProperty(ref _coachFullName, value);
        }

        public async Task LoadAsync(int coachId, string coachFullName)
        {
            CoachFullName = coachFullName;
            IsLoading = true;
            try
            {
                var list = await CoachDataService.GetCoachContractsAsync(coachId);
                foreach (var c in list)
                    c.Title = $"Клубный контракт тренера {coachFullName}";
                Contracts = new ObservableCollection<ContractInfo>(list);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
