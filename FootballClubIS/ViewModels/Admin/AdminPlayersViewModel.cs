using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels.Admin
{
    public class PositionFilterItem
    {
        public string? Code { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class AgeFilterItem
    {
        public int? MinAge { get; set; }
        public int? MaxAge { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class SortOption
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class AdminPlayersViewModel : BaseViewModel
    {
        private bool             _isLoading = true;
        private AdminPlayerItem? _selected;
        private string           _filterText = "";
        private PositionFilterItem? _selectedPosition;
        private AgeFilterItem?      _selectedAge;
        private SortOption?         _selectedSort;
        private List<PositionItem>  _positions = new();

        private static readonly Dictionary<string, int> PositionOrder = new(StringComparer.OrdinalIgnoreCase)
        {
            ["goalkeeper"] = 0, ["defender"] = 1, ["midfielder"] = 2, ["forward"] = 3,
        };

        public bool             IsLoading  { get => _isLoading;  set => SetProperty(ref _isLoading,  value); }
        public AdminPlayerItem? Selected   { get => _selected;   set => SetProperty(ref _selected,   value); }
        public string           FilterText { get => _filterText; set { SetProperty(ref _filterText, value); ApplyFilter(); } }

        public PositionFilterItem? SelectedPosition
        {
            get => _selectedPosition;
            set { SetProperty(ref _selectedPosition, value); ApplyFilter(); }
        }

        public AgeFilterItem? SelectedAge
        {
            get => _selectedAge;
            set { SetProperty(ref _selectedAge, value); ApplyFilter(); }
        }

        public SortOption? SelectedSort
        {
            get => _selectedSort;
            set { SetProperty(ref _selectedSort, value); ApplyFilter(); }
        }

        public ObservableCollection<AdminPlayerItem> Players         { get; } = new();
        public ObservableCollection<AdminPlayerItem> FilteredPlayers { get; } = new();
        public ObservableCollection<PositionFilterItem> PositionFilters { get; } = new();
        public ObservableCollection<AgeFilterItem> AgeFilters { get; } = new();
        public ObservableCollection<SortOption> SortOptions { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand EditPlayerCommand { get; }

        public AdminPlayersViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
            EditPlayerCommand = new RelayCommand(async p => await EditPlayerAsync(p as AdminPlayerItem));

            SortOptions.Add(new SortOption { Code = "name", Name = "По имени" });
            SortOptions.Add(new SortOption { Code = "position", Name = "По амплуа" });

            PositionFilters.Add(new PositionFilterItem { Code = null, Name = "Все позиции" });
            PositionFilters.Add(new PositionFilterItem { Code = "goalkeeper", Name = "Вратари" });
            PositionFilters.Add(new PositionFilterItem { Code = "defender", Name = "Защитники" });
            PositionFilters.Add(new PositionFilterItem { Code = "midfielder", Name = "Полузащитники" });
            PositionFilters.Add(new PositionFilterItem { Code = "forward", Name = "Нападающие" });

            AgeFilters.Add(new AgeFilterItem { MinAge = null, MaxAge = null, Name = "Все возрасты" });
            AgeFilters.Add(new AgeFilterItem { MinAge = null, MaxAge = 21, Name = "До 21" });
            AgeFilters.Add(new AgeFilterItem { MinAge = 21, MaxAge = 25, Name = "21–25" });
            AgeFilters.Add(new AgeFilterItem { MinAge = 25, MaxAge = 30, Name = "25–30" });
            AgeFilters.Add(new AgeFilterItem { MinAge = 30, MaxAge = null, Name = "30+" });
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Players.Clear();
            FilteredPlayers.Clear();
            try
            {
                _selectedPosition = PositionFilters[0];
                _selectedAge = AgeFilters[0];
                _selectedSort = SortOptions[0];
                OnPropertyChanged(nameof(SelectedPosition));
                OnPropertyChanged(nameof(SelectedAge));
                OnPropertyChanged(nameof(SelectedSort));

                _positions = await AdminService.GetPositionsAsync();
                var list = await AdminService.GetPlayersAsync();
                foreach (var p in list) Players.Add(p);
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            FilteredPlayers.Clear();
            var q = _filterText.Trim().ToLowerInvariant();
            var filtered = new List<AdminPlayerItem>();
            foreach (var p in Players)
            {
                if (!string.IsNullOrEmpty(q)
                    && !p.FullName.ToLowerInvariant().Contains(q)
                    && !(p.Club ?? "").ToLowerInvariant().Contains(q)
                    && !(p.Nationality ?? "").ToLowerInvariant().Contains(q))
                    continue;

                // Position filter
                if (_selectedPosition?.Code != null && p.PositionGroup != _selectedPosition.Code)
                    continue;

                // Age filter
                if (_selectedAge != null && p.DateOfBirth.HasValue)
                {
                    int age = (int)((DateTime.Today - p.DateOfBirth.Value).TotalDays / 365.25);
                    if (_selectedAge.MinAge.HasValue && age < _selectedAge.MinAge.Value)
                        continue;
                    if (_selectedAge.MaxAge.HasValue && age >= _selectedAge.MaxAge.Value)
                        continue;
                }

                filtered.Add(p);
            }

            // Sort
            if (_selectedSort?.Code == "position")
            {
                filtered.Sort((a, b) =>
                {
                    var oa = PositionOrder.GetValueOrDefault(a.PositionGroup ?? "", 99);
                    var ob = PositionOrder.GetValueOrDefault(b.PositionGroup ?? "", 99);
                    var cmp = oa.CompareTo(ob);
                    return cmp != 0 ? cmp : string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase);
                });
            }

            foreach (var p in filtered)
                FilteredPlayers.Add(p);
        }

        private async Task EditPlayerAsync(AdminPlayerItem? player)
        {
            if (player == null) return;
            var dlg = new EditPlayerDialog(player, _positions);
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    await AdminService.UpdatePlayerAsync(
                        player.PlayerId, player.PersonId,
                        dlg.ResultFirstName, dlg.ResultLastName, dlg.ResultMiddleName,
                        dlg.ResultBirthDate, dlg.ResultNationality,
                        dlg.ResultPositionId, dlg.ResultShirtNumber, dlg.ResultMarketValue,
                        dlg.ResultPhotoPath);
                    await LoadAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
