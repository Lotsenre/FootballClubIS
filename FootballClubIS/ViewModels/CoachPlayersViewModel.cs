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
        // Fine-grained position sort order by position code
        private static readonly Dictionary<string, int> PositionOrder = new(System.StringComparer.OrdinalIgnoreCase)
        {
            ["ВРТ"] = 0,   // Вратарь
            ["ПЗ"]  = 1,   // Правый защитник
            ["ПФЗ"] = 2,   // Правый фланговый защитник
            ["ПЦЗ"] = 3,   // Правый центральный защитник
            ["ЦЗ"]  = 4,   // Центральный защитник
            ["ЛЦЗ"] = 5,   // Левый центральный защитник
            ["ЛЗ"]  = 6,   // Левый защитник
            ["ЛФЗ"] = 7,   // Левый фланговый защитник
            ["ЦОП"] = 8,   // Опорный полузащитник
            ["ЦП"]  = 9,   // Центральный полузащитник
            ["ЦАП"] = 10,  // Центральный атакующий полузащитник
            ["ПП"]  = 11,  // Правый полузащитник
            ["ПАП"] = 12,  // Правый атакующий полузащитник
            ["ПФА"] = 13,  // Правый фланговый атакующий (вингер)
            ["ЦФД"] = 14,  // Центрфорвард
            ["ФРВ"] = 15,  // Форвард
            ["ЛФА"] = 16,  // Левый фланговый атакующий (вингер)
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
                    var key = p.PositionCode ?? "";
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