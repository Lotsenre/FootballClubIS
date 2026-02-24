using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;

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

        public AdminReferenceViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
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
    }
}
