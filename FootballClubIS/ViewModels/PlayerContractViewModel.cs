using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FootballClubIS.ViewModels
{
    public class PlayerContractViewModel : BaseViewModel
    {
        private ObservableCollection<ContractInfo> _contracts = new();
        private bool _isLoading = true;
        private string _playerFullName = "";

        public ObservableCollection<ContractInfo> Contracts
        {
            get => _contracts;
            set => SetProperty(ref _contracts, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string PlayerFullName
        {
            get => _playerFullName;
            set => SetProperty(ref _playerFullName, value);
        }

        public ICommand ViewContractCommand { get; }
        public ICommand ExportPdfCommand { get; }

        public PlayerContractViewModel()
        {
            ViewContractCommand = new RelayCommand(p => ViewContract(p as ContractInfo));
            ExportPdfCommand = new RelayCommand(p => ExportPdf(p as ContractInfo));
        }

        public async Task LoadAsync(int playerId, string playerFullName)
        {
            PlayerFullName = playerFullName;
            IsLoading = true;
            try
            {
                var list = await PlayerDataService.GetPlayerContractsAsync(playerId);
                foreach (var c in list)
                    c.Title = $"Клубный контракт игрока {playerFullName}";
                Contracts = new ObservableCollection<ContractInfo>(list);
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ViewContract(ContractInfo? c)
        {
            if (c == null) return;
            MessageBox.Show(
                $"Контракт: {c.Title}\n" +
                $"Период: {c.StartDate:dd.MM.yyyy} — {(c.EndDate?.ToString("dd.MM.yyyy") ?? "бессрочно")}\n" +
                $"Зарплата: {(c.Salary.HasValue ? $"{c.Salary:N0} ₽/мес" : "—")}\n" +
                $"Статус: {(c.IsActive ? "Активен" : "Завершён")}",
                "Просмотр контракта",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportPdf(ContractInfo? c)
        {
            if (c == null) return;
            var dlg = new SaveFileDialog
            {
                Filter = "PDF|*.pdf",
                FileName = $"Контракт_{PlayerFullName.Replace(' ', '_')}.pdf"
            };
            if (dlg.ShowDialog() != true) return;

            QuestPDF.Settings.License = LicenseType.Community;
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .Text(c.Title)
                        .SemiBold().FontSize(16);

                    page.Content().Column(col =>
                    {
                        col.Spacing(8);
                        col.Item().Text($"Дата начала: {c.StartDate:dd.MM.yyyy}");
                        col.Item().Text($"Дата окончания: {(c.EndDate?.ToString("dd.MM.yyyy") ?? "бессрочно")}");
                        col.Item().Text($"Зарплата: {(c.Salary.HasValue ? $"{c.Salary:N0} ₽/мес" : "—")}");
                        col.Item().Text($"Статус: {(c.IsActive ? "Активен" : "Завершён")}");
                    });

                    page.Footer().AlignRight().Text(x =>
                    {
                        x.Span("Страница ");
                        x.CurrentPageNumber();
                    });
                });
            }).GeneratePdf(dlg.FileName);
        }
    }
}
