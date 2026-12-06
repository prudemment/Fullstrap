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

                public string Description { get; init; } = "";

        public string Price { get; init; } = "";

        public bool IsInstalled { get; init; }

        public string Icon => $"pack://application:,,,/Resources/Cards/{Name}.png";

        public Visibility InstalledVisibility => IsInstalled ? Visibility.Visible : Visibility.Collapsed;

        public Visibility UnavailableVisibility => IsInstalled ? Visibility.Collapsed : Visibility.Visible;

        public double ArtOpacity => IsInstalled ? 1 : 0.4;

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
                    Description = "Le bootstrapper avec tout ce dont tu as besoin, et encore plus.",
                    Price = "Gratuit",
                    IsInstalled = true
                },
                new(StarChanged)
                {
                    Name = "Bladstrap",
                    Description = "L'extension de qualité dédiée à blade ball.",
                    Price = "Gratuit 1 mois"
                },
                new(StarChanged)
                {
                    Name = "Traderstrap",
                    Description = "L'extension dédiée aux traders pros et débutants.",
                    Price = "Gratuit"
                },
                new(StarChanged)
                {
                    Name = "Designstrap",
                    Description = "L'extension dédiée aux créateurs Roblox.",
                    Price = "Achat via robux"
                },
                new(StarChanged)
                {
                    Name = "Korblestrap",
                    Price = "Achat via robux"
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
    }
}
