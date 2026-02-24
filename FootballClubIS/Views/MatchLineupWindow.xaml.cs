using System.Windows;
using FootballClubIS.Models;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class MatchLineupWindow : Window
    {
        private readonly MatchLineupViewModel _vm;

        public MatchLineupWindow(MatchInfo match, int clubId)
        {
            InitializeComponent();
            _vm = new MatchLineupViewModel();
            DataContext = _vm;
            var title = $"{match.HomeTeam} vs {match.AwayTeam} — {match.MatchDate:dd.MM.yyyy}";
            _ = _vm.LoadAsync(match.Id, clubId, title);
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            // SaveCommand handles the actual save, just close after
            await System.Threading.Tasks.Task.Delay(300);
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;
    }
}
