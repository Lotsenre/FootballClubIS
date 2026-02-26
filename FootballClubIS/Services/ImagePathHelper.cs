using System;
using System.IO;

namespace FootballClubIS.Services
{
    public static class ImagePathHelper
    {
        private static readonly string _imageDir;

        static ImagePathHelper()
        {
            // Ищем папку image/ относительно рабочей директории (корень проекта)
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            // Обычно bin/Debug/net9.0-windows/ — поднимемся на 4 уровня до корня репозитория
            var dir = new DirectoryInfo(baseDir);
            for (int i = 0; i < 6 && dir?.Parent != null; i++)
            {
                var candidate = Path.Combine(dir.FullName, "image");
                if (Directory.Exists(candidate))
                {
                    _imageDir = candidate;
                    return;
                }
                dir = dir.Parent;
            }
            _imageDir = Path.Combine(baseDir, "image");
        }

        /// <summary>
        /// Возвращает путь к директории с изображениями.
        /// </summary>
        public static string? GetImageDir()
        {
            return Directory.Exists(_imageDir) ? _imageDir : null;
        }

        /// <summary>
        /// Конвертирует имя файла из БД в полный путь.
        /// Если файл не найден — возвращает null.
        /// </summary>
        public static string? Resolve(string? dbPath)
        {
            if (string.IsNullOrWhiteSpace(dbPath))
                return null;

            // Берём только имя файла (на случай если в БД остался старый путь вида images/clubs/...)
            var fileName = Path.GetFileName(dbPath);
            var fullPath = Path.Combine(_imageDir, fileName);

            return File.Exists(fullPath) ? fullPath : null;
        }

        /// <summary>
        /// Конвертирует код национальности в путь к файлу флага.
        /// </summary>
        public static string? ResolveFlag(string? nationality)
        {
            if (string.IsNullOrWhiteSpace(nationality))
                return null;

            var mapping = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Россия"]       = "Flag_of_Russia.svg.webp",
                ["США"]          = "1920px-Flag_of_the_United_States_(Pantone).svg.png",
                ["Испания"]      = "Bandera_de_España.svg.png",
                ["Франция"]      = "Flag_of_France.svg.webp",
                ["Италия"]       = "Flag_of_Italy.svg.png",
                ["Гана"]         = "Flag_of_Ghana.svg.png",
                ["Беларусь"]     = "Flag_of_Belarus.svg.png",
                ["Бразилия"]     = "Flag_of_Brazil.svg.png",
                ["Молдова"]      = "Flag_of_Moldova.svg.png",
                ["Коста-Рика"]   = "Flag_of_Costa_Rica.svg.png",
                ["Португалия"]   = "Flag_of_Portugal_(official).svg.png",
                ["Румыния"]      = "Flag_of_Russia.svg.webp", // нет флага Румынии, fallback
                ["Лихтенштейн"] = "Flag_of_Liechtenstein.svg.png",
                ["Польша"]       = "Flag_of_Poland.svg.png",
                ["Австралия"]    = "Flag_of_Australia_(converted).svg.png",
                ["Узбекистан"]   = "Flag_of_Uzbekistan.svg.png",
                ["Сенегал"]      = "Flag_of_Senegal.svg.png",
                ["Хорватия"]     = "Flag_of_Croatia.svg.png",
            };

            if (!mapping.TryGetValue(nationality.Trim(), out var fileName))
                return null;

            var fullPath = Path.Combine(_imageDir, fileName);
            return File.Exists(fullPath) ? fullPath : null;
        }
    }
}
