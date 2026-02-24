using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminMatchesViewModel : BaseViewModel
    {
        private bool           _isLoading = true;
        private AdminMatchItem? _selectedMatch;
        private string         _filterText = "";

        public bool           IsLoading    { get => _isLoading;    set => SetProperty(ref _isLoading,    value); }
        public string         FilterText   { get => _filterText;   set { SetProperty(ref _filterText, value); ApplyFilter(); } }
        public AdminMatchItem? SelectedMatch { get => _selectedMatch; set => SetProperty(ref _selectedMatch, value); }

        public ObservableCollection<AdminMatchItem> Matches         { get; } = new();
        public ObservableCollection<AdminMatchItem> FilteredMatches { get; } = new();

        public ICommand RefreshCommand { get; }

        public AdminMatchesViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadAsync());
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Matches.Clear();
            FilteredMatches.Clear();
            try
            {
                var list = await AdminService.GetMatchesAsync();
                foreach (var m in list) Matches.Add(m);
                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ApplyFilter()
        {
            FilteredMatches.Clear();
            var q = _filterText.Trim().ToLowerInvariant();
            foreach (var m in Matches)
            {
                if (string.IsNullOrEmpty(q)
                    || m.HomeTeam.ToLowerInvariant().Contains(q)
                    || m.AwayTeam.ToLowerInvariant().Contains(q)
                    || (m.Competition ?? "").ToLowerInvariant().Contains(q))
                    FilteredMatches.Add(m);
            }
        }
    }
}
