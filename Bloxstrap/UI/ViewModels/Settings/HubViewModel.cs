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

        // available to get (blue circle)
        public bool IsObtainable { get; init; }

        // price paid in Strakens per month
        public bool IsTokenPrice { get; init; }

        public Visibility TokenPriceVisibility => IsTokenPrice ? Visibility.Visible : Visibility.Collapsed;

        public string Icon => $"pack://application:,,,/Resources/Cards/{Name}.png";

        public Visibility InstalledVisibility => IsInstalled ? Visibility.Visible : Visibility.Collapsed;

        public Visibility UnavailableVisibility => IsInstalled || IsObtainable ? Visibility.Collapsed : Visibility.Visible;

        public Visibility ObtainableVisibility => IsObtainable && !IsInstalled ? Visibility.Visible : Visibility.Collapsed;

        public double ArtOpacity => IsInstalled || IsObtainable ? 1 : 0.4;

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
                    Description = Strings.Fullstrap_Hub_Fullstrap_Description,
                    Price = Strings.Fullstrap_Hub_Price_Free,
                    IsInstalled = true
                },
                new(StarChanged)
                {
                    Name = "Bladstrap",
                    Description = Strings.Fullstrap_Hub_Bladstrap_Description,
                    Price = "120",
                    IsTokenPrice = true
                },
                new(StarChanged)
                {
                    Name = "Traderstrap",
                    Description = Strings.Fullstrap_Hub_Traderstrap_Description,
                    Price = "10",
                    IsTokenPrice = true
                },
                new(StarChanged)
                {
                    Name = "Designstrap",
                    Description = Strings.Fullstrap_Hub_Designstrap_Description,
                    Price = "160",
                    IsTokenPrice = true
                },
                new(StarChanged)
                {
                    Name = "Korblestrap",
                    Price = Strings.Fullstrap_Hub_Price_Robux
                },
                new(StarChanged)
                {
                    Name = "Promostrap",
                    Description = Strings.Fullstrap_Hub_Promostrap_Description,
                    Price = Strings.Fullstrap_Hub_Price_Free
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
