using System.Windows;
using FootballClubIS.Services;

namespace FootballClubIS.Views
{
    public partial class EditClubDialog : Window
    {
        public string ClubName => NameBox.Text.Trim();
        public string City => CityBox.Text.Trim();
        public string Stadium => StadiumBox.Text.Trim();

        public EditClubDialog(AdminReferenceClub club)
        {
            InitializeComponent();
            NameBox.Text = club.Name;
            CityBox.Text = club.City;
            StadiumBox.Text = club.Stadium;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ClubName))
            {
                MessageBox.Show("Введите название клуба", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
