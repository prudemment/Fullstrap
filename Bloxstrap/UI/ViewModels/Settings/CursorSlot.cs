using System.Windows;
using System.Windows.Input;

using Microsoft.Win32;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class CursorSlot : NotifyPropertyChangedViewModel
    {
        private readonly string _target;

        public string Label { get; }

        public CursorSlot(string label, string target)
        {
            Label = label;
            _target = target;
        }

        public string State => File.Exists(CursorMod.TargetPath(_target)) ? Strings.Fullstrap_Cursors_Custom : Strings.Common_Default;

        public ICommand ChooseCommand => new RelayCommand(Choose);

        public ICommand ResetCommand => new RelayCommand(Reset);

        private void Choose()
        {
            var dialog = new OpenFileDialog { Filter = $"{Strings.Fullstrap_Cursors_PngImage}|*.png" };

            if (dialog.ShowDialog() == true)
                Run(() => CursorMod.Install(dialog.FileName, _target));
        }

        private void Reset() => Run(() => CursorMod.Remove(_target));

        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("CursorSlot::Run", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
            }

            OnPropertyChanged(nameof(State));
        }
    }
}
