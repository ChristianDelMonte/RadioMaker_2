using Avalonia.Controls;
using Avalonia.Interactivity;
using RadioMaker.UI.Configuration;
using RadioMaker.UI.ViewModels;

namespace RadioMaker.UI.Controls;

public partial class TopInfoPanel : UserControl
{
    public TopInfoPanel()
    {
        InitializeComponent();
    }

    private void OnVuLayoutClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: VuMeterOrientation orientation } ||
            DataContext is not MainWindowViewModel vm ||
            vm.VuSettings.PanelOrientation == orientation) return;

        vm.VuSettings.Orientation = orientation;
        VuMeterSettingsStore.Save(vm.VuSettings);
    }
}
