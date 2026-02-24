using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FootballClubIS.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceTransferValueViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private PlayerValueItem? _selectedPlayer;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<PlayerValueItem> Players { get; } = new();

        public PlayerValueItem? SelectedPlayer
        {
            get => _selectedPlayer;
            set
            {
                SetProperty(ref _selectedPlayer, value);
                UpdateChart();
                OnPropertyChanged(nameof(CurrentValueDisplay));
            }
        }

        public IEnumerable<ISeries> ValueSeries { get; private set; } = Enumerable.Empty<ISeries>();
        public string CurrentValueDisplay => _selectedPlayer?.ValueDisplay ?? "—";

        public async Task LoadAsync(int clubId = 1)
        {
            IsLoading = true;
            Players.Clear();
            try
            {
                var list = await FinanceService.GetAllPlayersWithValuesAsync(clubId);
                foreach (var p in list) Players.Add(p);
                if (Players.Count > 0) SelectedPlayer = Players[0];
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void UpdateChart()
        {
            if (_selectedPlayer == null || _selectedPlayer.History.Count == 0)
            {
                ValueSeries = Enumerable.Empty<ISeries>();
            }
            else
            {
                ValueSeries = new ISeries[]
                {
                    new LineSeries<decimal>
                    {
                        Name   = "Стоимость (€)",
                        Values = _selectedPlayer.History.Select(h => h.Value / 1_000_000m).ToArray(),
                        Stroke = new SolidColorPaint(new SKColor(76, 175, 80)) { StrokeThickness = 2 },
                        Fill   = null,
                        GeometrySize = 5
                    }
                };
            }
            OnPropertyChanged(nameof(ValueSeries));
        }
    }
}
