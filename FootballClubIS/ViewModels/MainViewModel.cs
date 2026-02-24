using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;

namespace FootballClubIS.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private BaseViewModel? _currentPage;
        private NavItem?       _selectedNavItem;

        public User CurrentUser { get; }

        public List<NavItem> NavItems { get; }

        public BaseViewModel? CurrentPage
        {
            get => _currentPage;
            set
            {
                SetProperty(ref _currentPage, value);
                OnPropertyChanged(nameof(ShowSortButtons));
            }
        }

        public NavItem? SelectedNavItem
        {
            get => _selectedNavItem;
            set
            {
                if (SetProperty(ref _selectedNavItem, value) && value != null)
                    _ = NavigateToAsync(value);
            }
        }

        // Sort buttons in header are only relevant for CoachPlayersViewModel
        public bool ShowSortButtons => CurrentPage is CoachPlayersViewModel;

        public ICommand SortByPositionCommand { get; }
        public ICommand SortByNameCommand     { get; }
        public ICommand ExitCommand           { get; }

        public MainViewModel(User user)
        {
            CurrentUser = user;
            NavItems    = BuildNavItems(user.Role);

            SortByPositionCommand = new RelayCommand(_ =>
            {
                if (CurrentPage is CoachPlayersViewModel vm)
                    vm.SortByPositionCommand.Execute(null);
            });
            SortByNameCommand = new RelayCommand(_ =>
            {
                if (CurrentPage is CoachPlayersViewModel vm)
                    vm.SortByNameCommand.Execute(null);
            });
            ExitCommand = new RelayCommand(_ => Application.Current.Shutdown());

            // Navigate to first item
            if (NavItems.Count > 0)
                _ = NavigateToAsync(NavItems[0]);
        }

        private async Task NavigateToAsync(NavItem item)
        {
            var vm = item.Factory();
            CurrentPage = vm;
            await LoadPageAsync(vm);
        }

        private async Task LoadPageAsync(BaseViewModel vm)
        {
            switch (vm)
            {
                case PlayerProfileViewModel ppvm:
                    await ppvm.LoadAsync(CurrentUser.Id);
                    break;
                case PlayerTrainingsViewModel ptvm:
                    {
                        var pid = await GetPlayerIdAsync();
                        if (pid > 0) await ptvm.LoadAsync(pid);
                    }
                    break;
                case PlayerMatchesViewModel pmvm:
                    {
                        var pid = await GetPlayerIdAsync();
                        if (pid > 0) await pmvm.LoadAsync(pid);
                    }
                    break;
                case PlayerContractViewModel pcvm:
                    {
                        var pid = await GetPlayerIdAsync();
                        if (pid > 0) await pcvm.LoadAsync(pid, CurrentUser.Email);
                    }
                    break;
                case CoachProfileViewModel cpvm:
                    await cpvm.LoadAsync(CurrentUser.Id);
                    break;
                case CoachTrainingsViewModel ctvm:
                    {
                        var cid = await GetCoachIdAsync();
                        if (cid > 0) await ctvm.LoadAsync(cid);
                    }
                    break;
                case CoachMatchesViewModel cmvm:
                    {
                        var clubId = await GetCoachClubIdAsync();
                        if (clubId > 0) await cmvm.LoadAsync(clubId);
                    }
                    break;
                case CoachPlayersViewModel cplvm:
                    {
                        var clubId = await GetCoachClubIdAsync();
                        if (clubId > 0) await cplvm.LoadAsync(clubId);
                    }
                    break;
                case CoachContractViewModel cctvm:
                    {
                        var cid = await GetCoachIdAsync();
                        if (cid > 0) await cctvm.LoadAsync(cid, CurrentUser.Email);
                    }
                    break;
            }
        }

        // ---- Lazy-loaded identity data ----
        private int _playerId;
        private int _coachId;
        private int _coachClubId;

        private async Task<int> GetPlayerIdAsync()
        {
            if (_playerId > 0) return _playerId;
            _playerId = await Services.IdentityService.GetPlayerIdAsync(CurrentUser.Id);
            return _playerId;
        }

        private async Task<int> GetCoachIdAsync()
        {
            if (_coachId > 0) return _coachId;
            _coachId = await Services.IdentityService.GetCoachIdAsync(CurrentUser.Id);
            return _coachId;
        }

        private async Task<int> GetCoachClubIdAsync()
        {
            if (_coachClubId > 0) return _coachClubId;
            _coachClubId = await Services.IdentityService.GetCoachClubIdAsync(CurrentUser.Id);
            return _coachClubId;
        }

        private List<NavItem> BuildNavItems(string role) => role switch
        {
            "player" => new List<NavItem>
            {
                new() { Label = "Профиль",    Factory = () => new PlayerProfileViewModel()   },
                new() { Label = "Тренировки", Factory = () => new PlayerTrainingsViewModel() },
                new() { Label = "Матчи",      Factory = () => new PlayerMatchesViewModel()   },
                new() { Label = "Контракт",   Factory = () => new PlayerContractViewModel()  }
            },
            "coach" => new List<NavItem>
            {
                new() { Label = "Профиль",    Factory = () => new CoachProfileViewModel()   },
                new() { Label = "Тренировки", Factory = () => new CoachTrainingsViewModel() },
                new() { Label = "Матчи",      Factory = () => new CoachMatchesViewModel()   },
                new() { Label = "Игроки",     Factory = () => new CoachPlayersViewModel()   },
                new() { Label = "Контракт",   Factory = () => new CoachContractViewModel()  }
            },
            _ => new List<NavItem>
            {
                new() { Label = "Профиль",    Factory = () => new PlayerProfileViewModel() }
            }
        };
    }
}
