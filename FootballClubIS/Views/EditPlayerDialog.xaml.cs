using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using FootballClubIS.Services;

namespace FootballClubIS.Views
{
    public partial class EditPlayerDialog : Window
    {
        public string  ResultFirstName   { get; private set; } = "";
        public string  ResultLastName    { get; private set; } = "";
        public string? ResultMiddleName  { get; private set; }
        public DateTime? ResultBirthDate { get; private set; }
        public string? ResultNationality { get; private set; }
        public int?    ResultPositionId  { get; private set; }
        public int?    ResultShirtNumber { get; private set; }
        public decimal? ResultMarketValue { get; private set; }

        public EditPlayerDialog(AdminPlayerItem player, List<PositionItem> positions)
        {
            InitializeComponent();

            PlayerHeader.Text = $"{player.FullName} — {player.Club ?? "без клуба"}";
            LastNameBox.Text = player.LastName;
            FirstNameBox.Text = player.FirstName;
            MiddleNameBox.Text = player.MiddleName ?? "";
            NationalityBox.Text = player.Nationality ?? "";
            ShirtNumberBox.Text = player.ShirtNumber?.ToString() ?? "";
            MarketValueBox.Text = player.MarketValue?.ToString("N0") ?? "";

            if (player.DateOfBirth.HasValue)
                BirthDatePicker.SelectedDate = player.DateOfBirth.Value;

            PositionCombo.ItemsSource = positions;
            if (player.PositionId.HasValue)
                PositionCombo.SelectedItem = positions.FirstOrDefault(p => p.Id == player.PositionId.Value);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var fn = FirstNameBox.Text.Trim();
            var ln = LastNameBox.Text.Trim();
            if (string.IsNullOrEmpty(fn) || string.IsNullOrEmpty(ln))
            {
                MessageBox.Show("Имя и фамилия обязательны.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ResultFirstName = fn;
            ResultLastName = ln;
            ResultMiddleName = string.IsNullOrWhiteSpace(MiddleNameBox.Text) ? null : MiddleNameBox.Text.Trim();
            ResultBirthDate = BirthDatePicker.SelectedDate;
            ResultNationality = string.IsNullOrWhiteSpace(NationalityBox.Text) ? null : NationalityBox.Text.Trim();
            ResultPositionId = (PositionCombo.SelectedItem as PositionItem)?.Id;
            ResultShirtNumber = int.TryParse(ShirtNumberBox.Text.Trim(), out var sn) ? sn : null;

            var mvText = MarketValueBox.Text.Trim().Replace(" ", "").Replace(",", ".");
            ResultMarketValue = decimal.TryParse(mvText, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var mv) ? mv : null;

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
