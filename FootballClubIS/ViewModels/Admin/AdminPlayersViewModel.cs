using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminPlayersViewModel : BaseViewModel
    {
        private bool             _isLoading = true;
        private AdminPlayerItem? _selected;
        private string           _filterText = "";

        public bool             IsLoading  { get => _isLoading;  set => SetProperty(ref _isLoading,  value); }
        public AdminPlayerItem? Selected   { get => _selected;   set => SetProperty(ref _selected,   value); }
        public string           FilterText { get => _filterText; set { SetProperty(ref _filterText, value); ApplyFilter(); } }

        public ObservableCollection<AdminPlayerItem> Players         { get; } = new();
        public ObservableCollection<AdminPlayerItem> FilteredPlayers { get; } = new();

        public ICommand RefreshCommand { get; }

        public AdminPlayersViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Players.Clear();
            FilteredPlayers.Clear();
            try
            {
                var list = await AdminService.GetPlayersAsync();
                foreach (var p in list) Players.Add(p);
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            FilteredPlayers.Clear();
            var q = _filterText.Trim().ToLowerInvariant();
            foreach (var p in Players)
            {
                if (string.IsNullOrEmpty(q)
                    || p.FullName.ToLowerInvariant().Contains(q)
                    || (p.Club ?? "").ToLowerInvariant().Contains(q)
                    || (p.Nationality ?? "").ToLowerInvariant().Contains(q))
                    FilteredPlayers.Add(p);
            }
        }
    }
}
