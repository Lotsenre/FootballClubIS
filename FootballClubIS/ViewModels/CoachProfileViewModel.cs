using System;
using System.Threading.Tasks;
using FootballClubIS.Models;
using FootballClubIS.Services;

namespace FootballClubIS.ViewModels
{
    public class CoachProfileViewModel : BaseViewModel
    {
        private CoachInfo? _coach;
        private bool _isLoading = true;
        private string _errorMessage = "";

        public CoachInfo? Coach
        {
            get => _coach;
            set => SetProperty(ref _coach, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public async Task LoadAsync(int userId)
        {
            IsLoading = true;
            ErrorMessage = "";
            try
            {
                Coach = await CoachDataService.GetCoachInfoAsync(userId);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка загрузки: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
