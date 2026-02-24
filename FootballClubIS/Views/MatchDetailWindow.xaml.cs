using System.Windows;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class MatchDetailWindow : Window
    {
        public MatchDetailWindow(int matchId, int homeClubId, int awayClubId)
        {
            InitializeComponent();
            var vm = new MatchDetailViewModel();
            DataContext = vm;
            _ = vm.LoadAsync(matchId, homeClubId, awayClubId);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
