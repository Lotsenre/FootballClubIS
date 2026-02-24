using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class CoachMatchesViewModel : BaseViewModel
    {
        private ObservableCollection<MatchInfo> _pastMatches    = new();
        private ObservableCollection<MatchInfo> _upcomingMatches = new();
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

        public async Task LoadAsync(int clubId)
        {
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
