using System.Windows;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class PlayerStatsWindow : Window
    {
        public PlayerStatsWindow(int playerId)
        {
            InitializeComponent();
            var vm = new PlayerStatsViewModel();
            DataContext = vm;
            _ = vm.LoadAsync(playerId);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
