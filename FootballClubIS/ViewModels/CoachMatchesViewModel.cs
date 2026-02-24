using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels
{
    public class CoachMatchesViewModel : BaseViewModel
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
                    if (value.IsFinished)
                    {
                        var detail = new MatchDetailWindow(value.Id, value.HomeClubId, value.AwayClubId);
                        detail.ShowDialog();
                    }
                    else
                    {
                        var lineup = new MatchLineupWindow(value, _clubId);
                        lineup.ShowDialog();
                    }
                    _selectedMatch = null;
                    OnPropertyChanged(nameof(SelectedMatch));
                }
            }
        }

        private int _clubId;

        public async Task LoadAsync(int clubId)
        {
            _clubId = clubId;
            IsLoading = true;
            try
            {
                var all = await CoachDataService.GetCoachMatchesAsync(clubId);
                PastMatches     = new ObservableCollection<MatchInfo>(all.Where(m => m.IsFinished));
                UpcomingMatches = new ObservableCollection<MatchInfo>(all.Where(m => !m.IsFinished));
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
