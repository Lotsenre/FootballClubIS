using System;

namespace FootballClubIS.ViewModels
{
    public class NavItem
    {
        public string Label { get; set; } = "";
        public string Icon  { get; set; } = "\uE700";   // Segoe MDL2 Assets glyph
        public Func<BaseViewModel> Factory { get; set; } = () => throw new InvalidOperationException();
    }
}
