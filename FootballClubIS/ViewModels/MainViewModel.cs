using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;

namespace FootballClubIS.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private BaseViewModel? _currentPage;
        private NavItem?       _selectedNavItem;
        private bool           _isSidebarExpanded = true;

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

        public bool IsSidebarExpanded
        {
            get => _isSidebarExpanded;
            set
            {
                SetProperty(ref _isSidebarExpanded, value);
                OnPropertyChanged(nameof(SidebarWidth));
                OnPropertyChanged(nameof(NavLabelVisibility));
            }
        }

        public double SidebarWidth    => _isSidebarExpanded ? 160 : 52;
        public System.Windows.Visibility NavLabelVisibility =>
            _isSidebarExpanded
                ? System.Windows.Visibility.Visible
                : System.Windows.Visibility.Collapsed;

        // Sort buttons in header are only relevant for CoachPlayersViewModel
        public bool ShowSortButtons => CurrentPage is CoachPlayersViewModel;

        public ICommand SortByPositionCommand  { get; }
        public ICommand SortByNameCommand      { get; }
        public ICommand ExitCommand            { get; }
        public ICommand ToggleSidebarCommand   { get; }
        public ICommand CloseCommand           { get; }
        public ICommand MinimizeCommand        { get; }
        public ICommand MaximizeCommand        { get; }

        public string? ExitIconPath => Services.ImagePathHelper.Resolve("exit-negate.png");

        /// <summary>Raised when the user requests logout — MainWindow subscribes and performs the navigation.</summary>
        public event Action? LogoutRequested;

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

            ExitCommand          = new RelayCommand(_ => LogoutRequested?.Invoke());
            ToggleSidebarCommand = new RelayCommand(_ => IsSidebarExpanded = !IsSidebarExpanded);

            CloseCommand    = new RelayCommand(_ => System.Windows.Application.Current.MainWindow?.Close());
            MinimizeCommand = new RelayCommand(_ =>
            {
                if (System.Windows.Application.Current.MainWindow != null)
                    System.Windows.Application.Current.MainWindow.WindowState = System.Windows.WindowState.Minimized;
            });
            MaximizeCommand = new RelayCommand(_ =>
            {
                var win = System.Windows.Application.Current.MainWindow;
                if (win == null) return;
                win.WindowState = win.WindowState == System.Windows.WindowState.Maximized
                    ? System.Windows.WindowState.Normal
                    : System.Windows.WindowState.Maximized;
            });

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
                case TournamentsViewModel tvm:
                    await tvm.LoadAsync();
                    break;
                case Finance.FinanceDashboardViewModel fdvm:
                    await fdvm.LoadAsync();
                    break;
                case Finance.FinanceContractsViewModel fcvm:
                    await fcvm.LoadAsync();
                    break;
                case Finance.FinanceSalaryViewModel fsvm:
                    await fsvm.LoadAsync();
                    break;
                case Finance.FinanceTransferValueViewModel ftvvm:
                    await ftvvm.LoadAsync();
                    break;
                case Finance.FinanceReportsViewModel frvvm:
                    await frvvm.LoadAsync();
                    break;
                case Admin.AdminDashboardViewModel advm:
                    await advm.LoadAsync();
                    break;
                case Admin.AdminUsersViewModel auvvm:
                    await auvvm.LoadAsync();
                    break;
                case Admin.AdminMatchesViewModel amvvm:
                    await amvvm.LoadAsync();
                    break;
                case Admin.AdminTournamentsViewModel atvvm:
                    await atvvm.LoadAsync();
                    break;
                case Admin.AdminPlayersViewModel apvvm:
                    await apvvm.LoadAsync();
                    break;
                case Admin.AdminReferenceViewModel arvvm:
                    await arvvm.LoadAsync();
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
                new() { Label = "Профиль",    IconPath = ResolveIcon("free-icon-user-17847714-negate.png"),   Factory = () => new PlayerProfileViewModel()   },
                new() { Label = "Тренировки", IconPath = ResolveIcon("crossfit-negate.png"),                  Factory = () => new PlayerTrainingsViewModel() },
                new() { Label = "Матчи",      IconPath = ResolveIcon("football-negate.png"),                  Factory = () => new PlayerMatchesViewModel()   },
                new() { Label = "Турниры",    IconPath = ResolveIcon("trophy-negate.png"),                    Factory = () => new TournamentsViewModel()     },
                new() { Label = "Контракт",   IconPath = ResolveIcon("contract-negate.png"),                  Factory = () => new PlayerContractViewModel()  }
            },
            "coach" => new List<NavItem>
            {
                new() { Label = "Профиль",    IconPath = ResolveIcon("free-icon-user-17847714-negate.png"),   Factory = () => new CoachProfileViewModel()   },
                new() { Label = "Тренировки", IconPath = ResolveIcon("crossfit-negate.png"),                  Factory = () => new CoachTrainingsViewModel() },
                new() { Label = "Матчи",      IconPath = ResolveIcon("football-negate.png"),                  Factory = () => new CoachMatchesViewModel()   },
                new() { Label = "Игроки",     IconPath = ResolveIcon("icons8-тактика-100-negate.png"),        Factory = () => new CoachPlayersViewModel()   },
                new() { Label = "Турниры",    IconPath = ResolveIcon("trophy-negate.png"),                    Factory = () => new TournamentsViewModel()    },
                new() { Label = "Контракт",   IconPath = ResolveIcon("contract-negate.png"),                  Factory = () => new CoachContractViewModel()  }
            },
            "finance" => new List<NavItem>
            {
                new() { Label = "Бюджет",         IconPath = ResolveIcon("icons8-панель-управления-100-negate.png"),          Factory = () => new Finance.FinanceDashboardViewModel()   },
                new() { Label = "Контракты игр.",  IconPath = ResolveIcon("contract-negate.png"),                              Factory = () => new Finance.FinanceContractsViewModel(Finance.FinanceContractsViewModel.ContractType.Player) },
                new() { Label = "Контракты тр.",   IconPath = ResolveIcon("contract-negate.png"),                              Factory = () => new Finance.FinanceContractsViewModel(Finance.FinanceContractsViewModel.ContractType.Coach)  },
                new() { Label = "Зарплаты",        IconPath = ResolveIcon("salary_12302384-negate.png"),                       Factory = () => new Finance.FinanceSalaryViewModel()      },
                new() { Label = "Стоимость",       IconPath = ResolveIcon("transaction_11981507-negate.png"),                  Factory = () => new Finance.FinanceTransferValueViewModel()},
                new() { Label = "Отчёты",          IconPath = ResolveIcon("icons8-бизнес-отчет-50-negate.png"),                Factory = () => new Finance.FinanceReportsViewModel()     }
            },
            "admin" => new List<NavItem>
            {
                new() { Label = "Обзор системы",  IconPath = ResolveIcon("icons8-панель-управления-100-negate.png"),          Factory = () => new Admin.AdminDashboardViewModel()   },
                new() { Label = "Пользователи",   IconPath = ResolveIcon("icons8-руководство-пользователя-100-negate.png"),   Factory = () => new Admin.AdminUsersViewModel()       },
                new() { Label = "Матчи",          IconPath = ResolveIcon("football-negate.png"),                              Factory = () => new Admin.AdminMatchesViewModel()     },
                new() { Label = "Турниры",        IconPath = ResolveIcon("trophy-negate.png"),                                Factory = () => new Admin.AdminTournamentsViewModel() },
                new() { Label = "Игроки",         IconPath = ResolveIcon("icons8-тактика-100-negate.png"),                    Factory = () => new Admin.AdminPlayersViewModel()     },
                new() { Label = "Справочники",    IconPath = ResolveIcon("icons8-управление-коммерческим-развитием-90-negate.png"), Factory = () => new Admin.AdminReferenceViewModel()   }
            },
            _ => new List<NavItem>
            {
                new() { Label = "Профиль", IconPath = ResolveIcon("free-icon-user-17847714-negate.png"), Factory = () => new PlayerProfileViewModel() }
            }
        };

        private static string? ResolveIcon(string fileName)
        {
            return Services.ImagePathHelper.Resolve(fileName);
        }
    }
}
