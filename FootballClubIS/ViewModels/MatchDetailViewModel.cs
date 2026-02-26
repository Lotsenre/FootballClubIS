using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class MatchStatRow
    {
        public string Label     { get; set; } = "";
        public int    HomeValue { get; set; }
        public int    AwayValue { get; set; }
        public bool   IsPercent { get; set; }

        public string HomeDisplay => IsPercent ? $"{HomeValue}%" : HomeValue.ToString();
        public string AwayDisplay => IsPercent ? $"{AwayValue}%" : AwayValue.ToString();

        public double HomeBarWidth => HomeValue + AwayValue > 0
            ? (double)HomeValue / (HomeValue + AwayValue) * 100 : 50;
        public double AwayBarWidth => 100 - HomeBarWidth;

        public System.Windows.GridLength HomeBarStar =>
            new(HomeBarWidth, System.Windows.GridUnitType.Star);
        public System.Windows.GridLength AwayBarStar =>
            new(AwayBarWidth, System.Windows.GridUnitType.Star);
    }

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
        public ObservableCollection<MatchStatRow> Stats           { get; } = new();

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

                PopulateStats();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void PopulateStats()
        {
            Stats.Clear();
            if (Match == null) return;
            Stats.Add(new MatchStatRow { Label = "Удары по воротам",   HomeValue = Match.HomeShots,         AwayValue = Match.AwayShots });
            Stats.Add(new MatchStatRow { Label = "Удары в створ",      HomeValue = Match.HomeShotsOnTarget, AwayValue = Match.AwayShotsOnTarget });
            Stats.Add(new MatchStatRow { Label = "Фолы",               HomeValue = Match.HomeFouls,         AwayValue = Match.AwayFouls });
            Stats.Add(new MatchStatRow { Label = "Угловые",            HomeValue = Match.HomeCorners,       AwayValue = Match.AwayCorners });
            Stats.Add(new MatchStatRow { Label = "Оффсайды",           HomeValue = Match.HomeOffsides,      AwayValue = Match.AwayOffsides });
            Stats.Add(new MatchStatRow { Label = "Владение мячом",     HomeValue = Match.HomePossession,    AwayValue = Match.AwayPossession, IsPercent = true });
            Stats.Add(new MatchStatRow { Label = "Штрафные удары",     HomeValue = Match.HomeFreeKicks,     AwayValue = Match.AwayFreeKicks });
            Stats.Add(new MatchStatRow { Label = "Предупреждения",     HomeValue = Match.HomeYellows,       AwayValue = Match.AwayYellows });
            Stats.Add(new MatchStatRow { Label = "Удаления",           HomeValue = Match.HomeReds,          AwayValue = Match.AwayReds });
        }
    }
}
