using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminUsersViewModel : BaseViewModel
    {
        private bool           _isLoading = true;
        private AdminUserItem? _selectedUser;
        private bool           _isEditMode;
        private string         _editEmail    = "";
        private string         _editRole     = "player";
        private string         _editPassword = "";

        public bool           IsLoading    { get => _isLoading;    set => SetProperty(ref _isLoading,    value); }
        public AdminUserItem? SelectedUser { get => _selectedUser; set => SetProperty(ref _selectedUser, value); }
        public bool           IsEditMode   { get => _isEditMode;   set => SetProperty(ref _isEditMode,   value); }
        public string         EditEmail    { get => _editEmail;    set => SetProperty(ref _editEmail,    value); }
        public string         EditRole     { get => _editRole;     set => SetProperty(ref _editRole,     value); }
        public string         EditPassword { get => _editPassword; set => SetProperty(ref _editPassword, value); }

        public string[] RoleOptions { get; } = { "player", "coach", "finance", "admin" };
        public ObservableCollection<AdminUserItem> Users { get; } = new();

        public ICommand NewUserCommand    { get; }
        public ICommand SaveUserCommand   { get; }
        public ICommand CancelEditCommand { get; }
        public ICommand ToggleBlockCommand{ get; }
        public ICommand DeleteUserCommand { get; }

        public AdminUsersViewModel()
        {
            NewUserCommand    = new RelayCommand(_ => { EditEmail = ""; EditRole = "player"; EditPassword = ""; IsEditMode = true; });
            CancelEditCommand = new RelayCommand(_ => IsEditMode = false);
            SaveUserCommand   = new RelayCommand(async _ => await SaveAsync(), _ => !string.IsNullOrWhiteSpace(EditEmail) && !string.IsNullOrWhiteSpace(EditPassword));
            ToggleBlockCommand= new RelayCommand(async _ =>
            {
                if (SelectedUser == null) return;
                await AdminService.SetUserActiveAsync(SelectedUser.Id, !SelectedUser.IsActive);
                await LoadAsync();
            }, _ => SelectedUser != null);
            DeleteUserCommand = new RelayCommand(async _ =>
            {
                if (SelectedUser == null) return;
                if (MessageBox.Show($"Деактивировать пользователя {SelectedUser.Email}?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                await AdminService.DeleteUserAsync(SelectedUser.Id);
                await LoadAsync();
            }, _ => SelectedUser != null);
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Users.Clear();
            IsEditMode = false;
            try { var list = await AdminService.GetUsersAsync(); foreach (var u in list) Users.Add(u); }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task SaveAsync()
        {
            try
            {
                var hash = BCrypt.Net.BCrypt.HashPassword(EditPassword, 12);
                await AdminService.CreateUserAsync(EditEmail, EditRole, hash);
                IsEditMode = false;
                await LoadAsync();
            }
            catch { MessageBox.Show("Ошибка при создании пользователя."); }
        }
    }
}
