using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class MatchDetailViewModel : BaseViewModel
    {
        private bool             _isLoading = true;
        private MatchDetailInfo? _match;
        private int              _tabIndex;

        public bool             IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public MatchDetailInfo? Match     { get => _match;     set => SetProperty(ref _match,     value); }
        public int              TabIndex  { get => _tabIndex;  set => SetProperty(ref _tabIndex,  value); }

        public ObservableCollection<MatchEventRow> Goals          { get; } = new();
        public ObservableCollection<MatchEventRow> Cards          { get; } = new();
        public ObservableCollection<MatchEventRow> Substitutions  { get; } = new();
        public ObservableCollection<MatchLineupRow> HomeLineup    { get; } = new();
        public ObservableCollection<MatchLineupRow> AwayLineup    { get; } = new();

        public async Task LoadAsync(int matchId, int homeClubId, int awayClubId)
        {
            IsLoading = true;
            try
            {
                Match = await MatchDetailService.GetMatchInfoAsync(matchId);

                var events = await MatchDetailService.GetEventsAsync(matchId);
                Goals.Clear();
                Cards.Clear();
                Substitutions.Clear();
                foreach (var e in events)
                {
                    if (e.EventType == "goal")                           Goals.Add(e);
                    else if (e.EventType is "yellow_card" or "red_card") Cards.Add(e);
                    else if (e.EventType == "substitution")              Substitutions.Add(e);
                }

                HomeLineup.Clear();
                AwayLineup.Clear();
                var home = await MatchDetailService.GetLineupsAsync(matchId, homeClubId);
                var away = await MatchDetailService.GetLineupsAsync(matchId, awayClubId);
                foreach (var p in home) HomeLineup.Add(p);
                foreach (var p in away) AwayLineup.Add(p);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
