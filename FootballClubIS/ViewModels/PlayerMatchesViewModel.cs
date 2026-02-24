using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels
{
    public class PlayerMatchesViewModel : BaseViewModel
    {
        private ObservableCollection<MatchInfo> _pastMatches     = new();
        private ObservableCollection<MatchInfo> _upcomingMatches = new();
        private MatchInfo? _selectedMatch;
        private bool _isLoading = true;

        public ObservableCollection<MatchInfo> PastMatches
        {
            get => _pastMatches;
            set => SetProperty(ref _pastMatches, value);
        }

        public ObservableCollection<MatchInfo> UpcomingMatches
        {
            get => _upcomingMatches;
            set => SetProperty(ref _upcomingMatches, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public MatchInfo? SelectedMatch
        {
            get => _selectedMatch;
            set
            {
                SetProperty(ref _selectedMatch, value);
                if (value != null)
                {
                    var win = new MatchDetailWindow(value.Id, value.HomeClubId, value.AwayClubId);
                    win.ShowDialog();
                    _selectedMatch = null;
                    OnPropertyChanged(nameof(SelectedMatch));
                }
            }
        }

        public async Task LoadAsync(int playerId)
        {
            IsLoading = true;
            try
            {
                var all = await PlayerDataService.GetPlayerMatchesAsync(playerId);
                PastMatches     = new ObservableCollection<MatchInfo>(all.Where(m => m.IsFinished));
                UpcomingMatches = new ObservableCollection<MatchInfo>(all.Where(m => !m.IsFinished));
            }
            catch { /* silently ignore — empty collections */ }
            finally { IsLoading = false; }
        }
    }
}
