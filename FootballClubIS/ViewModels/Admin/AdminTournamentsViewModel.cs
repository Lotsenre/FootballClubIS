using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminTournamentsViewModel : BaseViewModel
    {
        private bool                  _isLoading = true;
        private AdminTournamentItem?  _selected;

        public bool                 IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public AdminTournamentItem? Selected  { get => _selected;  set => SetProperty(ref _selected,  value); }

        public ObservableCollection<AdminTournamentItem> Tournaments { get; } = new();

        public ICommand RefreshCommand { get; }

        public AdminTournamentsViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Tournaments.Clear();
            try
            {
                var list = await AdminService.GetTournamentsAsync();
                foreach (var t in list) Tournaments.Add(t);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
