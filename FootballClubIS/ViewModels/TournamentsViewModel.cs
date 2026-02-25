using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class TournamentStandingRow
    {
        public int Position { get; set; }
        public string TeamName { get; set; } = "";
        public string? TeamLogo { get; set; }
        public int Played { get; set; }
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
        public int Points { get; set; }
        public string GoalDiff => (GoalsFor - GoalsAgainst) >= 0 ? $"+{GoalsFor - GoalsAgainst}" : $"{GoalsFor - GoalsAgainst}";
    }

    public class TournamentInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Type { get; set; } = "league";
        public bool IsLeague => Type != "cup";
    }

    public class TournamentsViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private TournamentInfo? _selectedTournament;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<TournamentInfo> Tournaments { get; } = new();
        public ObservableCollection<TournamentStandingRow> Standings { get; } = new();
        public ObservableCollection<Models.MatchInfo> ScheduledMatches { get; } = new();

        public TournamentInfo? SelectedTournament
        {
            get => _selectedTournament;
            set
            {
                SetProperty(ref _selectedTournament, value);
                OnPropertyChanged(nameof(IsLeague));
                if (value != null) _ = LoadStandingsAsync(value.Id);
            }
        }

        public bool IsLeague => SelectedTournament?.IsLeague ?? true;

        public async Task LoadAsync()
        {
            IsLoading = true;
            Tournaments.Clear();
            try
            {
                var list = await TournamentService.GetTournamentsAsync();
                foreach (var t in list) Tournaments.Add(new TournamentInfo { Id = t.TournamentSeasonId, Name = t.Name, Type = t.Type });
                if (Tournaments.Count > 0) SelectedTournament = Tournaments[0];
            }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task LoadStandingsAsync(int tournamentId)
        {
            Standings.Clear();
            ScheduledMatches.Clear();
            try
            {
                var rows = await TournamentService.GetStandingsAsync(tournamentId);
                foreach (var r in rows) Standings.Add(r);

                var matches = await TournamentService.GetTournamentMatchesAsync(tournamentId);
                foreach (var m in matches) ScheduledMatches.Add(m);
            }
            catch { }
        }
    }
}