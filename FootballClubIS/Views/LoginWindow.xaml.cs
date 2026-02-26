using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FootballClubIS.ViewModels;

namespace FootballClubIS.Views
{
    public partial class LoginWindow : Window
    {
        private bool _isPasswordVisible;
        private bool _isSyncingPassword;

        public LoginWindow()
        {
            InitializeComponent();

            var vm = (LoginViewModel)DataContext;
            vm.LoginSucceeded += OnLoginSucceeded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            EmailBox.Focus();
            EmailBox.CaretIndex = 0;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncingPassword) return;

            if (DataContext is LoginViewModel vm)
            {
                _isSyncingPassword = true;
                vm.Password = PasswordBox.Password;
                PasswordTextBox.Text = PasswordBox.Password;
                _isSyncingPassword = false;

                UpdatePasswordBoxPlaceholder();
            }
        }

        private void PasswordTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncingPassword) return;

            if (DataContext is LoginViewModel vm)
            {
                _isSyncingPassword = true;
                vm.Password = PasswordTextBox.Text;
                PasswordBox.Password = PasswordTextBox.Text;
                _isSyncingPassword = false;

                UpdatePasswordBoxPlaceholder();
            }
        }

        private void TogglePasswordVisibility_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                PasswordBox.Visibility = Visibility.Collapsed;
                PasswordTextBox.Visibility = Visibility.Visible;
                PasswordTextBox.Focus();
                PasswordTextBox.CaretIndex = PasswordTextBox.Text.Length;
            }
            else
            {
                PasswordTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                PasswordBox.Focus();
            }
        }

        private void UpdatePasswordBoxPlaceholder()
        {
            // Находим PlaceholderText внутри шаблона PasswordBox
            var placeholder = PasswordBox.Template?.FindName("PlaceholderText", PasswordBox)
                as System.Windows.Controls.TextBlock;
            if (placeholder != null)
            {
                placeholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void OnLoginSucceeded(Models.User user)
        {
            var mainWindow = new MainWindow(user);
            mainWindow.Show();
            this.Close();
        }
    }
}
