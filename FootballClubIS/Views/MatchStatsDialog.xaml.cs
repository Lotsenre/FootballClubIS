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
                GoalAssistCombo.ItemsSource = new List<AdminService.MatchPlayerOption>(
                    new[] { new AdminService.MatchPlayerOption { PlayerId = 0, FullName = "(без ассиста)" } })
                    { Capacity = _players.Count + 1 };
                // Rebuild assist list with empty option
                var assistList = new List<AdminService.MatchPlayerOption>
                    { new() { PlayerId = 0, FullName = "(без ассиста)" } };
                assistList.AddRange(_players);
                GoalAssistCombo.ItemsSource = assistList;
                GoalAssistCombo.SelectedIndex = 0;

                CardPlayerCombo.ItemsSource = _players;
                CardTypeCombo.SelectedIndex = 0;

                await RefreshGoalsAsync();
                await RefreshCardsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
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
