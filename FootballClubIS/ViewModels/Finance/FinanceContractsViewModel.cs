using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceContractsViewModel : BaseViewModel
    {
        public enum ContractType { Player, Coach }

        private readonly ContractType _type;
        private bool _isLoading = true;
        private FinanceContractItem? _selectedContract;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<FinanceContractItem> Contracts { get; } = new();
        public string Title => _type == ContractType.Player
            ? "Контракты игроков"
            : "Контракты тренеров";

        public FinanceContractItem? SelectedContract
        {
            get => _selectedContract;
            set => SetProperty(ref _selectedContract, value);
        }

        public ICommand ViewContractCommand { get; }
        public ICommand ExportPdfCommand { get; }

        public FinanceContractsViewModel(ContractType type)
        {
            _type = type;
            ViewContractCommand = new RelayCommand(p => ViewContract(p as FinanceContractItem));
            ExportPdfCommand = new RelayCommand(p => ExportPdf(p as FinanceContractItem));
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Contracts.Clear();
            try
            {
                var list = _type == ContractType.Player
                    ? await FinanceService.GetPlayerContractsAsync()
                    : await FinanceService.GetCoachContractsAsync();
                foreach (var c in list) Contracts.Add(c);
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ViewContract(FinanceContractItem? c)
        {
            if (c == null) return;
            MessageBox.Show(
                $"Контракт: {c.FullName}\n" +
                $"Должность: {c.Role}\n" +
                $"Период: {c.PeriodDisplay}\n" +
                $"Зарплата: {c.SalaryDisplay}\n" +
                $"Статус: {c.StatusDisplay}",
                "Просмотр контракта",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportPdf(FinanceContractItem? c)
        {
            if (c == null) return;
            var dlg = new SaveFileDialog
            {
                Filter = "PDF|*.pdf",
                FileName = $"Контракт_{c.FullName.Replace(' ', '_')}.pdf"
            };
            if (dlg.ShowDialog() != true) return;

            QuestPDF.Settings.License = LicenseType.Community;
            var title = _type == ContractType.Player
                ? $"Контракт игрока {c.FullName}"
                : $"Контракт тренера {c.FullName}";
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .Text(title)
                        .SemiBold().FontSize(16);

                    page.Content().Column(col =>
                    {
                        col.Spacing(8);
                        col.Item().Text($"ФИО: {c.FullName}");
                        col.Item().Text($"Должность: {c.Role}");
                        col.Item().Text($"Период: {c.PeriodDisplay}");
                        col.Item().Text($"Зарплата: {c.SalaryDisplay}");
                        col.Item().Text($"Статус: {c.StatusDisplay}");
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
