using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using FootballClubIS.Services;

namespace FootballClubIS.Views
{
    public partial class MatchStatsDialog : Window
    {
        private readonly int _matchId;
        private List<AdminService.MatchPlayerOption> _players = new();

        public MatchStatsDialog(int matchId, string matchTitle)
        {
            InitializeComponent();
            _matchId = matchId;
            Title = $"Статистика: {matchTitle}";
            Loaded += async (_, _) => await LoadDataAsync();
        }

        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            try
            {
                _players = await AdminService.GetMatchPlayersAsync(_matchId);
                GoalScorerCombo.ItemsSource = _players;
                var assistList = new List<AdminService.MatchPlayerOption>
                    { new() { PlayerId = 0, FullName = "(без ассиста)" } };
                assistList.AddRange(_players);
                GoalAssistCombo.ItemsSource = assistList;
                GoalAssistCombo.SelectedIndex = 0;

                CardPlayerCombo.ItemsSource = _players;
                CardTypeCombo.SelectedIndex = 0;

                await RefreshGoalsAsync();
                await RefreshCardsAsync();
                await LoadExtendedStatsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadExtendedStatsAsync()
        {
            var s = await AdminService.GetMatchExtendedStatsAsync(_matchId);
            HomeShotsBox.Text         = s.HomeShots.ToString();
            AwayShotsBox.Text         = s.AwayShots.ToString();
            HomeShotsOnTargetBox.Text = s.HomeShotsOnTarget.ToString();
            AwayShotsOnTargetBox.Text = s.AwayShotsOnTarget.ToString();
            HomeFoulsBox.Text         = s.HomeFouls.ToString();
            AwayFoulsBox.Text         = s.AwayFouls.ToString();
            HomeCornersBox.Text       = s.HomeCorners.ToString();
            AwayCornersBox.Text       = s.AwayCorners.ToString();
            HomeOffsidesBox.Text      = s.HomeOffsides.ToString();
            AwayOffsidesBox.Text      = s.AwayOffsides.ToString();
            HomePossessionBox.Text    = s.HomePossession.ToString();
            AwayPossessionBox.Text    = s.AwayPossession.ToString();
            HomeFreeKicksBox.Text     = s.HomeFreeKicks.ToString();
            AwayFreeKicksBox.Text     = s.AwayFreeKicks.ToString();
            HomeYellowsBox.Text       = s.HomeYellows.ToString();
            AwayYellowsBox.Text       = s.AwayYellows.ToString();
            HomeRedsBox.Text          = s.HomeReds.ToString();
            AwayRedsBox.Text          = s.AwayReds.ToString();
        }

        private async void SaveStats_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var s = new AdminService.MatchExtendedStats
                {
                    HomeShots         = int.Parse(HomeShotsBox.Text.Trim()),
                    AwayShots         = int.Parse(AwayShotsBox.Text.Trim()),
                    HomeShotsOnTarget = int.Parse(HomeShotsOnTargetBox.Text.Trim()),
                    AwayShotsOnTarget = int.Parse(AwayShotsOnTargetBox.Text.Trim()),
                    HomeFouls         = int.Parse(HomeFoulsBox.Text.Trim()),
                    AwayFouls         = int.Parse(AwayFoulsBox.Text.Trim()),
                    HomeCorners       = int.Parse(HomeCornersBox.Text.Trim()),
                    AwayCorners       = int.Parse(AwayCornersBox.Text.Trim()),
                    HomeOffsides      = int.Parse(HomeOffsidesBox.Text.Trim()),
                    AwayOffsides      = int.Parse(AwayOffsidesBox.Text.Trim()),
                    HomePossession    = int.Parse(HomePossessionBox.Text.Trim()),
                    AwayPossession    = int.Parse(AwayPossessionBox.Text.Trim()),
                    HomeFreeKicks     = int.Parse(HomeFreeKicksBox.Text.Trim()),
                    AwayFreeKicks     = int.Parse(AwayFreeKicksBox.Text.Trim()),
                    HomeYellows       = int.Parse(HomeYellowsBox.Text.Trim()),
                    AwayYellows       = int.Parse(AwayYellowsBox.Text.Trim()),
                    HomeReds          = int.Parse(HomeRedsBox.Text.Trim()),
                    AwayReds          = int.Parse(AwayRedsBox.Text.Trim())
                };
                await AdminService.UpdateMatchExtendedStatsAsync(_matchId, s);
                MessageBox.Show("Статистика сохранена.", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (FormatException)
            {
                MessageBox.Show("Все поля должны содержать целые числа.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task RefreshGoalsAsync()
        {
            var goals = await AdminService.GetMatchGoalsAsync(_matchId);
            GoalsList.ItemsSource = goals;
        }

        private async System.Threading.Tasks.Task RefreshCardsAsync()
        {
            var cards = await AdminService.GetMatchCardsAsync(_matchId);
            CardsList.ItemsSource = cards;
        }

        private async void AddGoal_Click(object sender, RoutedEventArgs e)
        {
            var scorer = GoalScorerCombo.SelectedItem as AdminService.MatchPlayerOption;
            if (scorer == null)
            {
                MessageBox.Show("Выберите автора гола.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(GoalMinuteBox.Text.Trim(), out var minute) || minute < 0 || minute > 120)
            {
                MessageBox.Show("Укажите корректную минуту (0–120).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var assist = GoalAssistCombo.SelectedItem as AdminService.MatchPlayerOption;
            int? assistId = assist != null && assist.PlayerId > 0 ? assist.PlayerId : null;

            try
            {
                await AdminService.AddMatchGoalAsync(_matchId, scorer.PlayerId, assistId, minute);
                GoalMinuteBox.Text = "";
                await RefreshGoalsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteGoal_Click(object sender, RoutedEventArgs e)
        {
            var selected = GoalsList.SelectedItem as AdminService.MatchGoalItem;
            if (selected == null) return;
            try
            {
                await AdminService.DeleteMatchGoalAsync(selected.Id);
                await RefreshGoalsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void AddCard_Click(object sender, RoutedEventArgs e)
        {
            var player = CardPlayerCombo.SelectedItem as AdminService.MatchPlayerOption;
            if (player == null)
            {
                MessageBox.Show("Выберите игрока.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(CardMinuteBox.Text.Trim(), out var minute) || minute < 0 || minute > 120)
            {
                MessageBox.Show("Укажите корректную минуту (0–120).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var cardType = (CardTypeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "yellow";

            try
            {
                await AdminService.AddMatchCardAsync(_matchId, player.PlayerId, cardType, minute);
                CardMinuteBox.Text = "";
                await RefreshCardsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteCard_Click(object sender, RoutedEventArgs e)
        {
            var selected = CardsList.SelectedItem as AdminService.MatchCardItem;
            if (selected == null) return;
            try
            {
                await AdminService.DeleteMatchCardAsync(selected.Id);
                await RefreshCardsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
