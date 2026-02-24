using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels.Admin
{
    public class AdminDashboardViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private int _totalUsers;
        private int _blockedAccounts;

        public bool IsLoading          { get => _isLoading;       set => SetProperty(ref _isLoading,       value); }
        public int  TotalUsers         { get => _totalUsers;      set => SetProperty(ref _totalUsers,      value); }
        public int  BlockedAccounts    { get => _blockedAccounts; set => SetProperty(ref _blockedAccounts, value); }
        public ObservableCollection<string> RecentEvents { get; } = new();

        public async Task LoadAsync()
        {
            IsLoading = true;
            try
            {
                var stats = await AdminService.GetSystemStatsAsync();
                TotalUsers      = stats.TotalUsers;
                BlockedAccounts = stats.BlockedAccounts;
                RecentEvents.Clear();
                foreach (var e in stats.RecentEvents) RecentEvents.Add(e);
            }
            catch { }
            finally { IsLoading = false; }
        }
    }
}
