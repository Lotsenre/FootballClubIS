using System;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isLoading;
        private bool _isDarkTheme;

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                SetProperty(ref _isLoading, value);
                OnPropertyChanged(nameof(LoginButtonText));
            }
        }

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (SetProperty(ref _isDarkTheme, value))
                    ApplyTheme();
            }
        }

        public string LoginButtonText => IsLoading ? "Вход..." : "Войти";

        public ICommand LoginCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand CloseCommand { get; }
        public ICommand MinimizeCommand { get; }

        // Событие успешного входа
        public event Action<User>? LoginSucceeded;

        public LoginViewModel()
        {
            LoginCommand = new RelayCommand(async _ => await LoginAsync(), _ => !IsLoading);
            ToggleThemeCommand = new RelayCommand(_ => IsDarkTheme = !IsDarkTheme);
            CloseCommand = new RelayCommand(_ => Application.Current.Shutdown());
            MinimizeCommand = new RelayCommand(_ =>
            {
                if (Application.Current.MainWindow != null)
                    Application.Current.MainWindow.WindowState = WindowState.Minimized;
            });
        }

        private async System.Threading.Tasks.Task LoginAsync()
        {
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage = "Введите email";
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Введите пароль";
                return;
            }

            IsLoading = true;

            try
            {
                var user = await AuthService.AuthenticateAsync(Email, Password);

                if (user == null)
                {
                    ErrorMessage = "Неверный email, пароль или аккаунт заблокирован";
                    return;
                }

                LoginSucceeded?.Invoke(user);
            }
            catch (Exception ex)
            {
                ErrorMessage = "Ошибка подключения к базе данных";
                System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplyTheme()
        {
            var app = Application.Current;
            var themeDictionary = app.Resources.MergedDictionaries[0];

            var newTheme = new ResourceDictionary
            {
                Source = new Uri(
                    IsDarkTheme
                        ? "pack://application:,,,/Themes/DarkTheme.xaml"
                        : "pack://application:,,,/Themes/LightTheme.xaml")
            };

            app.Resources.MergedDictionaries[0] = newTheme;
        }
    }
}
