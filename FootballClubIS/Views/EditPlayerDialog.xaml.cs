using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using FootballClubIS.Services;
using Microsoft.Win32;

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
        public string? ResultPhotoPath   { get; private set; }

        private string? _selectedPhotoSourcePath;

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

            // Load existing photo
            LoadPlayerPhoto(player.FullName);

            // Load flag for current nationality
            UpdateFlagPreview(player.Nationality);
        }

        private void LoadPlayerPhoto(string fullName)
        {
            // Try to find photo by player name in image directory
            var photoPath = ImagePathHelper.Resolve($"{fullName}.png");
            if (photoPath == null)
                photoPath = ImagePathHelper.Resolve($"{fullName}.jpg");
            if (photoPath != null)
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(photoPath, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    PhotoPreview.Source = bmp;
                }
                catch { }
            }
        }

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.webp|Все файлы|*.*",
                Title = "Выберите фото игрока"
            };
            if (dlg.ShowDialog() == true)
            {
                _selectedPhotoSourcePath = dlg.FileName;
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(dlg.FileName, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    PhotoPreview.Source = bmp;
                }
                catch { }
            }
        }

        private void NationalityBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateFlagPreview(NationalityBox.Text.Trim());
        }

        private void UpdateFlagPreview(string? nationality)
        {
            var flagPath = ImagePathHelper.ResolveFlag(nationality);
            if (flagPath != null)
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(flagPath, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    FlagPreview.Source = bmp;
                    FlagPreview.Visibility = Visibility.Visible;
                }
                catch { FlagPreview.Visibility = Visibility.Collapsed; }
            }
            else
            {
                FlagPreview.Visibility = Visibility.Collapsed;
            }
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

            // Handle photo copy
            if (_selectedPhotoSourcePath != null)
            {
                try
                {
                    var fullName = $"{ln} {fn}";
                    if (!string.IsNullOrEmpty(ResultMiddleName))
                        fullName = $"{ln}_{fn}";
                    var ext = Path.GetExtension(_selectedPhotoSourcePath);
                    var destName = $"{fullName}{ext}";
                    var imageDir = ImagePathHelper.GetImageDir();
                    if (imageDir != null)
                    {
                        var destPath = Path.Combine(imageDir, destName);
                        File.Copy(_selectedPhotoSourcePath, destPath, overwrite: true);
                        ResultPhotoPath = destName;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось скопировать фото: {ex.Message}", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
