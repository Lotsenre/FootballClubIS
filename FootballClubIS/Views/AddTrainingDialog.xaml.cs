using System;
using System.Windows;
using System.Windows.Controls;

namespace FootballClubIS.Views
{
    public partial class AddTrainingDialog : Window
    {
        public DateTime Date     { get; }
        public string   Type     { get; private set; } = "physical";
        public string   TimeOfDay{ get; private set; } = "morning";

        public AddTrainingDialog(DateTime date)
        {
            InitializeComponent();
            Date = date;
            DateLabel.Text = date.ToString("dd MMMM yyyy");
            TypeCombo.SelectedIndex = 0;
            TimeCombo.SelectedIndex = 0;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (TypeCombo.SelectedItem is ComboBoxItem ti)
                Type = ti.Tag?.ToString() ?? "physical";
            if (TimeCombo.SelectedItem is ComboBoxItem di)
                TimeOfDay = di.Tag?.ToString() ?? "morning";
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;
    }
}
