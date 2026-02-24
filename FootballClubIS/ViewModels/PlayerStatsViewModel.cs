using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class PlayerStatsViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private PlayerInfo? _player;

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public PlayerInfo? Player
        {
            get => _player;
            set => SetProperty(ref _player, value);
        }

        public async Task LoadAsync(int playerId)
        {
            IsLoading = true;
            try
            {
                Player = await PlayerDataService.GetPlayerInfoByPlayerIdAsync(playerId);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
