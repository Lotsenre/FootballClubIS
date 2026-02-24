using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class CoachPlayersViewModel : BaseViewModel
    {
        private System.Collections.Generic.List<PlayerListItem> _allPlayers = new();
        private ObservableCollection<PlayerListItem> _players = new();
        private bool _isLoading = true;
        private bool _sortByPosition = true;

        public ObservableCollection<PlayerListItem> Players
        {
            get => _players;
            set => SetProperty(ref _players, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand SortByPositionCommand { get; }
        public ICommand SortByNameCommand     { get; }

        public CoachPlayersViewModel()
        {
            SortByPositionCommand = new RelayCommand(_ => SortBy(true));
            SortByNameCommand     = new RelayCommand(_ => SortBy(false));
        }

        public async Task LoadAsync(int clubId)
        {
            IsLoading = true;
            try
            {
                _allPlayers = await CoachDataService.GetClubPlayersAsync(clubId);
                ApplySort();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void SortBy(bool byPosition)
        {
            _sortByPosition = byPosition;
            ApplySort();
        }

        private void ApplySort()
        {
            var sorted = _sortByPosition
                ? _allPlayers.OrderBy(p => p.PositionGroup).ThenBy(p => p.FullName).ToList()
                : _allPlayers.OrderBy(p => p.FullName).ToList();
            Players = new ObservableCollection<PlayerListItem>(sorted);
        }
    }
}
