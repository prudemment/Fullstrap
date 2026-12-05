using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        public event EventHandler? OpenFlagEditorEvent;

        public ICommand OpenFastFlagEditorCommand => new RelayCommand(() => OpenFlagEditorEvent?.Invoke(this, EventArgs.Empty));

        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }
    }
}
