using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminReferenceViewModel : BaseViewModel
    {
        private bool                _isLoading = true;
        private AdminReferenceClub? _selectedClub;

        public bool               IsLoading    { get => _isLoading;    set => SetProperty(ref _isLoading,    value); }
        public AdminReferenceClub? SelectedClub { get => _selectedClub; set => SetProperty(ref _selectedClub, value); }

        public ObservableCollection<AdminReferenceClub> Clubs { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand EditClubCommand { get; }

        public AdminReferenceViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
            EditClubCommand = new RelayCommand(async p => await EditClubAsync(p as AdminReferenceClub));
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Clubs.Clear();
            try
            {
                var list = await AdminService.GetClubsAsync();
                foreach (var c in list) Clubs.Add(c);
            }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task EditClubAsync(AdminReferenceClub? club)
        {
            if (club == null) return;
            var dlg = new EditClubDialog(club);
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    await AdminService.UpdateClubAsync(club.Id, dlg.ClubName, dlg.City, dlg.Stadium);
                    await LoadAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
