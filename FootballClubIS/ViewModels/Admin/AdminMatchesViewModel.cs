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
    public class TournamentFilterItem
    {
        public int? TournamentSeasonId { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class SeasonFilterItem
    {
        public int? SeasonId { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }

    public class AdminMatchesViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private AdminMatchItem? _selectedMatch;
        private TournamentFilterItem? _selectedTournament;
        private SeasonFilterItem? _selectedSeason;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public AdminMatchItem? SelectedMatch { get => _selectedMatch; set => SetProperty(ref _selectedMatch, value); }

        public TournamentFilterItem? SelectedTournament
        {
            get => _selectedTournament;
            set
            {
                SetProperty(ref _selectedTournament, value);
                _ = LoadMatchesAsync();
            }
        }

        public SeasonFilterItem? SelectedSeason
        {
            get => _selectedSeason;
            set
            {
                SetProperty(ref _selectedSeason, value);
                _ = LoadMatchesAsync();
            }
        }

        public ObservableCollection<TournamentFilterItem> TournamentFilters { get; } = new();
        public ObservableCollection<SeasonFilterItem> SeasonFilters { get; } = new();
        public ObservableCollection<AdminMatchItem> Matches { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand EditMatchCommand { get; }
        public ICommand MatchStatsCommand { get; }

        public AdminMatchesViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
            EditMatchCommand = new RelayCommand(async p => await EditMatchAsync(p as AdminMatchItem));
            MatchStatsCommand = new RelayCommand(p => OpenMatchStats(p as AdminMatchItem));
        }

        private void OpenMatchStats(AdminMatchItem? match)
        {
            if (match == null) return;
            var title = $"{match.HomeTeam} vs {match.AwayTeam} ({match.DateDisplay})";
            var dlg = new MatchStatsDialog(match.Id, title);
            dlg.ShowDialog();
        }

        private async Task EditMatchAsync(AdminMatchItem? match)
        {
            if (match == null) return;
            var header = $"{match.HomeTeam} vs {match.AwayTeam} ({match.DateDisplay})";
            var dlg = new EditMatchDialog(header, match.Status, match.HomeScore, match.AwayScore);
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    await AdminService.UpdateMatchAsync(match.Id, dlg.SelectedStatus, dlg.HomeScore, dlg.AwayScore);
                    await LoadMatchesAsync();
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            TournamentFilters.Clear();
            SeasonFilters.Clear();
            Matches.Clear();
            try
            {
                // Load seasons
                SeasonFilters.Add(new SeasonFilterItem { SeasonId = null, Name = "Все сезоны" });
                var seasons = await AdminService.GetSeasonsAsync();
                foreach (var s in seasons)
                    SeasonFilters.Add(new SeasonFilterItem { SeasonId = s.Id, Name = s.Name });

                // Default to latest season (first in list after "Все")
                _selectedSeason = SeasonFilters.Count > 1 ? SeasonFilters[1] : SeasonFilters[0];
                OnPropertyChanged(nameof(SelectedSeason));

                // Load tournaments
                TournamentFilters.Add(new TournamentFilterItem { TournamentSeasonId = null, Name = "Все турниры" });
                var tournaments = await AdminService.GetTournamentsAsync();
                foreach (var t in tournaments)
                    TournamentFilters.Add(new TournamentFilterItem { TournamentSeasonId = t.Id, Name = $"{t.Name} ({t.Season})" });

                _selectedTournament = TournamentFilters[0];
                OnPropertyChanged(nameof(SelectedTournament));

                await LoadMatchesAsync();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task LoadMatchesAsync()
        {
            Matches.Clear();
            try
            {
                var list = await AdminService.GetMatchesAsync(
                    _selectedTournament?.TournamentSeasonId,
                    _selectedSeason?.SeasonId);
                foreach (var m in list) Matches.Add(m);
            }
            catch { }
        }
    }
}
