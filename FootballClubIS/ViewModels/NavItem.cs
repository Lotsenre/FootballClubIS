using System;

namespace FootballClubIS.ViewModels
{
    public class NavItem
    {
        public string Label { get; set; } = "";
        public string Icon  { get; set; } = "\uE700";   // Segoe MDL2 Assets glyph (fallback)
        public string? IconPath { get; set; }            // Path to image file in image/ folder
        public Func<BaseViewModel> Factory { get; set; } = () => throw new InvalidOperationException();
    }
}
