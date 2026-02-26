using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;
using FootballClubIS.Views;

namespace FootballClubIS.ViewModels
{
    public class CoachTrainingsViewModel : BaseViewModel
    {
        private int _coachId;
        private int _currentYear;
        private int _currentMonth;
        private ObservableCollection<CalendarDay> _calendarDays = new();
        private bool _isLoading;

        public ObservableCollection<CalendarDay> CalendarDays
        {
            get => _calendarDays;
            set => SetProperty(ref _calendarDays, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string MonthYearDisplay =>
            new DateTime(_currentYear, _currentMonth, 1).ToString("MMMM, yyyy");

        public List<LegendItem> Legend { get; } = new()
        {
            new() { Label = "Силовая",           Color = "#8B0000" },
            new() { Label = "Тактическая",        Color = "#FF8C00" },
            new() { Label = "Техническая",        Color = "#808080" },
            new() { Label = "Предматчевая",       Color = "#1A1A1A" },
            new() { Label = "Восстановительная",  Color = "#2E7D32" },
            new() { Label = "Вечерняя",           Color = "#6A0DAD" },
            new() { Label = "Обеденная",          Color = "#00CED1" },
            new() { Label = "Утренняя",           Color = "#FFD700" }
        };

        public ICommand PrevMonthCommand { get; }
        public ICommand NextMonthCommand { get; }
        public ICommand DayClickCommand  { get; }

        public CoachTrainingsViewModel()
        {
            var now = DateTime.Today;
            _currentYear  = now.Year;
            _currentMonth = now.Month;
            PrevMonthCommand = new RelayCommand(async _ => await ChangeMonthAsync(-1));
            NextMonthCommand = new RelayCommand(async _ => await ChangeMonthAsync(+1));
            DayClickCommand  = new RelayCommand(async p => await OnDayClickAsync(p));
        }

        private async Task OnDayClickAsync(object? parameter)
        {
            if (parameter is not DateTime date) return;
            if (date.Month != _currentMonth) return;

            if (date.Date < DateTime.Today)
            {
                System.Windows.MessageBox.Show(
                    "Нельзя добавить тренировку на прошедшую дату.",
                    "Ошибка", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            var dlg = new AddTrainingDialog(date);
            if (dlg.ShowDialog() == true)
            {
                await CoachDataService.AddTrainingAsync(_coachId, dlg.Date, dlg.Type, dlg.TimeOfDay);
                await RefreshAsync();
            }
        }

        public async Task LoadAsync(int coachId)
        {
            _coachId = coachId;
            await RefreshAsync();
        }

        private async Task ChangeMonthAsync(int delta)
        {
            var d = new DateTime(_currentYear, _currentMonth, 1).AddMonths(delta);
            _currentYear  = d.Year;
            _currentMonth = d.Month;
            OnPropertyChanged(nameof(MonthYearDisplay));
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            IsLoading = true;
            try
            {
                var dots = await CoachDataService.GetCoachTrainingDotsAsync(
                    _coachId, _currentYear, _currentMonth);
                var matches = await CoachDataService.GetCoachMatchScheduleAsync(
                    _coachId, _currentYear, _currentMonth);
                BuildCalendar(dots, matches);
            }
            finally { IsLoading = false; }
        }

        private void BuildCalendar(
            List<(DateTime Date, string TypeColor, string TimeColor)> dots,
            List<(DateTime Date, string? OpponentLogoPath)> matches)
        {
            var days = new ObservableCollection<CalendarDay>();
            var firstDay = new DateTime(_currentYear, _currentMonth, 1);
            int dow = (int)firstDay.DayOfWeek;
            int pad = dow == 0 ? 6 : dow - 1;

            for (int i = 0; i < pad; i++)
                days.Add(new CalendarDay { Date = firstDay.AddDays(-(pad - i)), IsCurrentMonth = false });

            int daysInMonth = DateTime.DaysInMonth(_currentYear, _currentMonth);
            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(_currentYear, _currentMonth, day);
                var cell = new CalendarDay { Date = date, IsCurrentMonth = true };
                foreach (var (d, tc, toc) in dots)
                {
                    if (d.Date == date.Date)
                    {
                        cell.TrainingColors.Add(tc);
                        cell.TrainingColors.Add(toc);
                    }
                }
                foreach (var (md, logo) in matches)
                {
                    if (md.Date == date.Date)
                        cell.MatchLogoPath = logo;
                }
                days.Add(cell);
            }

            while (days.Count % 7 != 0)
            {
                var d = firstDay.AddDays(daysInMonth + (days.Count - daysInMonth - pad));
                days.Add(new CalendarDay { Date = d, IsCurrentMonth = false });
            }

            CalendarDays = days;
        }
    }
}
