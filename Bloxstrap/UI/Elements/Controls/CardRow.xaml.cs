using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Bloxstrap.UI.Elements.Controls
{
    /// <summary>
    /// A horizontal row of cards with arrows to scroll to the next/previous cards.
    /// </summary>
    public partial class CardRow : UserControl
    {
        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(CardRow),
                new PropertyMetadata(null, (d, e) => ((CardRow)d).Items.ItemsSource = (IEnumerable?)e.NewValue));

        public static readonly DependencyProperty ItemTemplateProperty =
            DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(CardRow),
                new PropertyMetadata(null, (d, e) => ((CardRow)d).Items.ItemTemplate = (DataTemplate?)e.NewValue));

        public IEnumerable? ItemsSource
        {
            get => (IEnumerable?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public DataTemplate? ItemTemplate
        {
            get => (DataTemplate?)GetValue(ItemTemplateProperty);
            set => SetValue(ItemTemplateProperty, value);
        }

        public CardRow()
        {
            InitializeComponent();
        }

        private void Scroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            LeftButton.Visibility = Scroller.HorizontalOffset > 1 ? Visibility.Visible : Visibility.Collapsed;
            RightButton.Visibility = Scroller.HorizontalOffset + Scroller.ViewportWidth < Scroller.ExtentWidth - 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Left_Click(object sender, RoutedEventArgs e) =>
            Scroller.ScrollToHorizontalOffset(Math.Max(0, Scroller.HorizontalOffset - Scroller.ViewportWidth * 0.8));

        private void Right_Click(object sender, RoutedEventArgs e) =>
            Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset + Scroller.ViewportWidth * 0.8);

        // the row must not swallow the mouse wheel: pass it to the page so it keeps scrolling vertically
        private void Scroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            var args = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = sender
            };

            (Parent as UIElement)?.RaiseEvent(args);
        }
    }
}
