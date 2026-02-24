using System;

namespace FootballClubIS.ViewModels
{
    public class NavItem
    {
        public string Label { get; set; } = "";
        public Func<BaseViewModel> Factory { get; set; } = () => throw new InvalidOperationException();
    }
}
