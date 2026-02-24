using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FootballClubIS.ViewModels
{
    public class PlayerProfileViewModel : BaseViewModel
    {
        private PlayerInfo? _player;
        private ISeries[] _marketValueSeries = Array.Empty<ISeries>();
        private bool _isLoading = true;
        private string _errorMessage = "";

        public PlayerInfo? Player
        {
            get => _player;
            set => SetProperty(ref _player, value);
        }

        public ISeries[] MarketValueSeries
        {
            get => _marketValueSeries;
            set => SetProperty(ref _marketValueSeries, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public async Task LoadAsync(int userId)
        {
            IsLoading = true;
            ErrorMessage = "";
            try
            {
                Player = await PlayerDataService.GetPlayerInfoAsync(userId);
                if (Player != null)
                    BuildChart(Player.MarketValueHistory);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка загрузки: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void BuildChart(List<(DateTime Date, decimal Value)> history)
        {
            if (history.Count == 0)
            {
                MarketValueSeries = Array.Empty<ISeries>();
                return;
            }

            var values = new List<double>();
            foreach (var (_, v) in history)
                values.Add((double)(v / 1_000_000m));

            MarketValueSeries = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values             = values,
                    Fill               = null,
                    GeometrySize       = 6,
                    Stroke             = new SolidColorPaint(SKColors.LightGreen, 2),
                    GeometryStroke     = new SolidColorPaint(SKColors.LightGreen, 2),
                    GeometryFill       = new SolidColorPaint(SKColors.White),
                    LineSmoothness     = 0.5
                }
            };
        }
    }
}
