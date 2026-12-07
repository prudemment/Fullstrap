using System.Windows;

using Wpf.Ui.Mvvm.Contracts;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class FastFlagsPage
    {
        private bool _loading;

        public FastFlagsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            var viewModel = new FastFlagsViewModel();
            viewModel.OpenFlagEditorEvent += OpenFlagEditor;
            DataContext = viewModel;

            Reload();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e) => FlagDraft.TryCommit(out _);

        private void Reload()
        {
            _loading = true;
            Editor.Text = FlagDraft.Current();
            Status.Text = "";
            _loading = false;
        }

        private void Editor_TextChanged(object? sender, EventArgs e)
        {
            if (_loading)
                return;

            FlagDraft.Text = Editor.Text;
            Status.Text = "";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!FlagDraft.TryCommit(out string error))
            {
                Status.Text = error;
                return;
            }

            App.FastFlags.Save();
            App.Settings.Save();

            Reload();
            Status.Text = Strings.Fullstrap_Flags_Saved;
        }

        private void OpenFlagEditor(object? sender, EventArgs e)
        {
            if (!FlagDraft.TryCommit(out string error))
            {
                Status.Text = error;
                return;
            }

            if (Window.GetWindow(this) is INavigationWindow window)
                window.Navigate(typeof(FastFlagEditorPage));
        }
    }
}
