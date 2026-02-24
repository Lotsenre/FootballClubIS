using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels
{
    public class CoachPlayersViewModel : BaseViewModel
    {
        // Position group sort order
        private static readonly Dictionary<string, int> PositionOrder = new(System.StringComparer.OrdinalIgnoreCase)
        {
            ["goalkeeper"]    = 0,
            ["вр"]            = 0,
            ["right_back"]    = 1,
            ["пз"]            = 1,
            ["center_back"]   = 2,
            ["цз"]            = 2,
            ["left_back"]     = 3,
            ["лз"]            = 3,
            ["defensive_mid"] = 4,
            ["цоп"]           = 4,
            ["central_mid"]   = 5,
            ["цп"]            = 5,
            ["right_mid"]     = 6,
            ["пп"]            = 6,
            ["left_mid"]      = 7,
            ["лп"]            = 7,
            ["att_mid"]       = 8,
            ["пфа"]           = 8,
            ["center_fwd"]    = 9,
            ["цфд"]           = 9,
            ["right_wing"]    = 10,
            ["фрв"]           = 10,
            ["left_wing"]     = 11,
            ["лфа"]           = 11,
        };

        private List<PlayerListItem> _allPlayers = new();
        private ObservableCollection<PlayerListItem> _players = new();
        private bool _isLoading = true;
        private bool _sortByPosition = true;
        private PlayerListItem? _selectedPlayer;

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

        public PlayerListItem? SelectedPlayer
        {
            get => _selectedPlayer;
            set
            {
                SetProperty(ref _selectedPlayer, value);
                if (value != null)
                {
                    var win = new PlayerStatsWindow(value.PlayerId);
                    win.ShowDialog();
                    _selectedPlayer = null;
                    OnPropertyChanged(nameof(SelectedPlayer));
                }
            }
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
            IEnumerable<PlayerListItem> sorted;
            if (_sortByPosition)
            {
                sorted = _allPlayers.OrderBy(p =>
                {
                    var key = p.PositionGroup?.ToLowerInvariant() ?? "";
                    return PositionOrder.TryGetValue(key, out var order) ? order : 99;
                }).ThenBy(p => p.FullName);
            }
            else
            {
                sorted = _allPlayers.OrderBy(p => p.FullName);
            }
            Players = new ObservableCollection<PlayerListItem>(sorted);
        }
    }
}