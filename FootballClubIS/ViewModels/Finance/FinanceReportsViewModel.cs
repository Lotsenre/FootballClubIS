using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.Win32;

namespace FootballClubIS.ViewModels.Finance
{
    public class FinanceReportsViewModel : BaseViewModel
    {
        private bool _isLoading = true;
        private SeasonReport? _selectedReport;

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public ObservableCollection<SeasonReport> Reports { get; } = new();

        public SeasonReport? SelectedReport
        {
            get => _selectedReport;
            set => SetProperty(ref _selectedReport, value);
        }

        public ICommand ExportPdfCommand { get; }

        public FinanceReportsViewModel()
        {
            ExportPdfCommand = new RelayCommand(_ => ExportPdf(), _ => SelectedReport != null);
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            Reports.Clear();
            try
            {
                var list = await FinanceService.GetSeasonReportsAsync();
                foreach (var r in list) Reports.Add(r);
                if (Reports.Count > 0) SelectedReport = Reports[0];
            }
            catch { }
            finally { IsLoading = false; }
        }

        private void ExportPdf()
        {
            if (SelectedReport == null) return;

            var dlg = new SaveFileDialog
            {
                Filter   = "PDF|*.pdf",
                FileName = $"Отчёт_{SelectedReport.SeasonName}.pdf"
            };
            if (dlg.ShowDialog() != true) return;

            QuestPDF.Settings.License = LicenseType.Community;

            var report = SelectedReport;
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header()
                        .Text($"Финансовый отчёт — сезон {report.SeasonName}")
                        .SemiBold().FontSize(16);

                    page.Content().Column(col =>
                    {
                        col.Spacing(10);

                        col.Item().Text("Расходы на зарплаты").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                            t.Cell().Text("Зарплаты игроков");
                            t.Cell().Text(report.PlayerSalariesDisplay);
                            t.Cell().Text("Зарплаты тренеров");
                            t.Cell().Text(report.CoachSalariesDisplay);
                        });

                        col.Item().Text("Трансферы").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                            t.Cell().Text("Приход");
                            t.Cell().Text(report.TransfersInDisplay);
                            t.Cell().Text("Уход");
                            t.Cell().Text(report.TransfersOutDisplay);
                        });

                        col.Item().Text("Спортивные результаты").Bold();
                        col.Item().Text(report.ResultDisplay);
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
