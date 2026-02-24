using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class PlayerContractViewModel : BaseViewModel
    {
        private ObservableCollection<ContractInfo> _contracts = new();
        private bool _isLoading = true;
        private string _playerFullName = "";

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

        public string PlayerFullName
        {
            get => _playerFullName;
            set => SetProperty(ref _playerFullName, value);
        }

        public async Task LoadAsync(int playerId, string playerFullName)
        {
            PlayerFullName = playerFullName;
            IsLoading = true;
            try
            {
                var list = await PlayerDataService.GetPlayerContractsAsync(playerId);
                foreach (var c in list)
                    c.Title = $"Клубный контракт игрока {playerFullName}";
                Contracts = new ObservableCollection<ContractInfo>(list);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
