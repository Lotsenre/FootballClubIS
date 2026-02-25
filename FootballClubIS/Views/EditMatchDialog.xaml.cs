using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FootballClubIS.Views
{
    public partial class EditMatchDialog : Window
    {
        public string SelectedStatus { get; private set; } = "";
        public int? HomeScore { get; private set; }
        public int? AwayScore { get; private set; }

        public EditMatchDialog(string header, string currentStatus, int? homeScore, int? awayScore)
        {
            InitializeComponent();
            MatchHeader.Text = header;

            // Select current status in combo
            foreach (ComboBoxItem item in StatusCombo.Items)
            {
                if ((string)item.Tag == currentStatus)
                {
                    StatusCombo.SelectedItem = item;
                    break;
                }
            }
            if (StatusCombo.SelectedItem == null && StatusCombo.Items.Count > 0)
                StatusCombo.SelectedIndex = 0;

            HomeScoreBox.Text = homeScore?.ToString() ?? "";
            AwayScoreBox.Text = awayScore?.ToString() ?? "";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = StatusCombo.SelectedItem as ComboBoxItem;
            SelectedStatus = selectedItem?.Tag?.ToString() ?? "scheduled";

            HomeScore = int.TryParse(HomeScoreBox.Text.Trim(), out var hs) ? hs : null;
            AwayScore = int.TryParse(AwayScoreBox.Text.Trim(), out var aws) ? aws : null;

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
