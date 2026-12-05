using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class BootstrapperCard : NotifyPropertyChangedViewModel
    {
        private readonly Action _starChanged;

        public string Name { get; init; } = "";

        public string Title => Name.ToUpperInvariant();

        public string Initial => Name.Substring(0, 1);

        public string Description { get; init; } = "";

        public string Price { get; init; } = "";

        public bool IsInstalled { get; init; }

        public bool CanInstall { get; init; }

        public bool CanBuy { get; init; }

        public Visibility LogoVisibility => IsInstalled ? Visibility.Visible : Visibility.Collapsed;

        public Visibility MonogramVisibility => IsInstalled ? Visibility.Collapsed : Visibility.Visible;

        public Visibility InstalledVisibility => IsInstalled ? Visibility.Visible : Visibility.Collapsed;

        public Visibility InstallVisibility => CanInstall ? Visibility.Visible : Visibility.Collapsed;

        public Visibility BuyVisibility => CanBuy ? Visibility.Visible : Visibility.Collapsed;

        public BootstrapperCard(Action starChanged) => _starChanged = starChanged;

        public bool IsStarred
        {
            get => App.State.Prop.StarredBootstrappers.Contains(Name);
            set
            {
                if (value == IsStarred)
                    return;

                if (value)
                    App.State.Prop.StarredBootstrappers.Add(Name);
                else
                    App.State.Prop.StarredBootstrappers.Remove(Name);

                OnPropertyChanged(nameof(IsStarred));
                _starChanged();
            }
        }
    }

    public class HubViewModel : NotifyPropertyChangedViewModel
    {
        private readonly List<BootstrapperCard> _all;

        public ObservableCollection<BootstrapperCard> Bootstrappers { get; }

        public HubViewModel()
        {
            _all = new List<BootstrapperCard>
            {
                new(StarChanged)
                {
                    Name = "Fullstrap",
                    Description = "Le bootstraper avec tout ce dont tu as besoin, et encore plus.",
                    Price = "Gratuit",
                    IsInstalled = true
                },
                new(StarChanged)
                {
                    Name = "Bladstrap",
                    Description = "Le bootstraper de qualité dédié à blade ball.",
                    Price = "50 Robux / mois ou 450 Robux à vie · 1 mois d'essai gratuit",
                    CanInstall = true,
                    CanBuy = true
                },
                new(StarChanged)
                {
                    Name = "Traderstrap",
                    Description = "Le bootstraper dédié aux traders pros et débutants.",
                    Price = "Gratuit",
                    CanInstall = true
                },
                new(StarChanged)
                {
                    Name = "Designstrap",
                    Description = "Le bootstraper dédié aux créateurs Roblox.",
                    Price = "20 Robux / mois ou 300 Robux à vie",
                    CanBuy = true
                },
                new(StarChanged)
                {
                    Name = "Korblestrap",
                    Price = "30 Robux à vie",
                    CanBuy = true
                },
            };

            Bootstrappers = new(Sorted());
        }

        private IEnumerable<BootstrapperCard> Sorted() => _all.OrderByDescending(x => x.IsStarred).ToList();

        private void StarChanged()
        {
            App.State.Save();

            int index = 0;

            foreach (var card in Sorted())
                Bootstrappers.Move(Bootstrappers.IndexOf(card), index++);
        }

        public IReadOnlyList<string> StartupChoices { get; } = new List<string> { "Fullstrap" };

        public string StartupBootstrapper
        {
            get => App.Settings.Prop.StartupBootstrapper;
            set => App.Settings.Prop.StartupBootstrapper = value;
        }
    }
}
