using System.Windows;
using FootballClubIS.Models;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(User user)
        {
            InitializeComponent();
            DataContext = new MainViewModel(user);
        }
    }
}
