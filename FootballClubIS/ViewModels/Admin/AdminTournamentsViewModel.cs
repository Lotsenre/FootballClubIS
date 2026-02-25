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
    public class TournamentTypeFilter
    {
        public string? Code { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class AdminTournamentsViewModel : BaseViewModel
    {
        private bool                  _isLoading = true;
        private AdminTournamentItem?  _selected;
        private TournamentTypeFilter? _selectedType;

        public bool                 IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public AdminTournamentItem? Selected  { get => _selected;  set => SetProperty(ref _selected,  value); }

        public TournamentTypeFilter? SelectedType
        {
            get => _selectedType;
            set { SetProperty(ref _selectedType, value); ApplyFilter(); }
        }

        public ObservableCollection<AdminTournamentItem> AllTournaments { get; } = new();
        public ObservableCollection<AdminTournamentItem> Tournaments    { get; } = new();
        public ObservableCollection<TournamentTypeFilter> TypeFilters   { get; } = new();

        public ICommand RefreshCommand       { get; }
        public ICommand EditTournamentCommand { get; }

        public AdminTournamentsViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
            EditTournamentCommand = new RelayCommand(async p => await EditTournamentAsync(p as AdminTournamentItem));

            TypeFilters.Add(new TournamentTypeFilter { Code = null, Name = "Все турниры" });
            TypeFilters.Add(new TournamentTypeFilter { Code = "league", Name = "Лига" });
            TypeFilters.Add(new TournamentTypeFilter { Code = "cup", Name = "Кубок" });
            TypeFilters.Add(new TournamentTypeFilter { Code = "friendly", Name = "Товарищеский" });
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            AllTournaments.Clear();
            Tournaments.Clear();
            try
            {
                _selectedType = TypeFilters[0];
                OnPropertyChanged(nameof(SelectedType));

                var list = await AdminService.GetTournamentsAsync();
                foreach (var t in list) AllTournaments.Add(t);
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            Tournaments.Clear();
            foreach (var t in AllTournaments)
            {
                if (_selectedType?.Code != null && t.Type != _selectedType.Code)
                    continue;
                Tournaments.Add(t);
            }
        }

        private async Task EditTournamentAsync(AdminTournamentItem? item)
        {
            if (item == null) return;
            var dlg = new EditTournamentDialog(item);
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    await AdminService.UpdateTournamentAsync(
                        item.TournamentId, dlg.ResultName, dlg.ResultType);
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
