using System.Windows;
using System.Windows.Input;
using FootballClubIS.Models;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(User user)
        {
            InitializeComponent();
            Application.Current.MainWindow = this;
            var vm = new MainViewModel(user);
            DataContext = vm;
            vm.LogoutRequested += OnLogoutRequested;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void OnLogoutRequested()
        {
            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }
    }
}
