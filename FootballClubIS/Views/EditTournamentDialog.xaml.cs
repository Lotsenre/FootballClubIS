using System.Linq;
using System.Windows;
using System.Windows.Controls;
using FootballClubIS.Services;

namespace FootballClubIS.Views
{
    public partial class EditTournamentDialog : Window
    {
        public string ResultName { get; private set; } = "";
        public string ResultType { get; private set; } = "";

        public EditTournamentDialog(AdminTournamentItem item)
        {
            InitializeComponent();
            TournamentHeader.Text = $"{item.Name} — {item.Season}";
            NameBox.Text = item.Name;

            // Select current type
            foreach (ComboBoxItem ci in TypeCombo.Items)
            {
                if ((string)ci.Tag == item.Type)
                {
                    TypeCombo.SelectedItem = ci;
                    break;
                }
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var name = NameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Название турнира обязательно.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ResultName = name;
            ResultType = (TypeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "league";
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
