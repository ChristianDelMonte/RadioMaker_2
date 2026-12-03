using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using RadioMaker.Core.Engine;
using RadioMaker.UI.Localization;

namespace RadioMaker.UI.Views;

public partial class Vst3ParametersWindow : Window
{
    private readonly Dictionary<int, Action<double>> _updateRows = new();
    private Vst3PreviewEffect? _effect;
    private bool _editorOpened;
    private bool _live;
    private readonly DispatcherTimer _editorTimer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(OperatingSystem.IsLinux() ? 16 : 100)
    };

    internal Vst3EffectState? SavedState { get; private set; }

    public Vst3ParametersWindow()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            var descriptor = Vst3PreviewEffect.NativeEditorHandleDescriptor;
            NativeEditorButton.IsVisible = descriptor is not null && TryGetPlatformHandle()?.HandleDescriptor == descriptor;
            if (_live && NativeEditorButton.IsVisible)
                Dispatcher.UIThread.Post(() => { if (IsVisible) OnOpenEditorClick(null, new RoutedEventArgs()); });
        };
        Activated += (_, _) => RefreshParameterRows();
        Closing += (_, _) =>
        {
            CloseNativeEditor();
            if (_live && _effect is { } effect)
            {
                try { SavedState = effect.CaptureState(flushEdits: false); }
                catch (Exception) { }
            }
        };
        _editorTimer.Tick += (_, _) =>
        {
            if (_effect?.PumpEditor() == true) return;
            CloseNativeEditor();
            if (_live) Close();
            else RefreshParameterRows();
        };
    }

    internal void LoadEffect(Vst3PreviewEffect effect, bool live = false)
    {
        _effect = effect;
        _live = live;
        if (live)
        {
            CancelButton.IsVisible = false;
            SaveButton.Content = LocalizationService.GetString("Loc.Vst3Air.CloseEditor");
        }
        Title = effect.DisplayName + " · " + LocalizationService.GetString("Loc.Vst3Air.Parameters");
        PluginName.Text = effect.DisplayName;
        var parameters = effect.GetParameters();
        if (parameters.Count == 0)
            ParameterRows.Children.Add(new TextBlock
            {
                Text = LocalizationService.GetString("Loc.Vst3Air.NoParameters"),
                TextWrapping = TextWrapping.Wrap
            });

        foreach (var parameter in parameters)
            ParameterRows.Children.Add(CreateParameterRow(effect, parameter));
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        if (_live) { Close(); return; }
        if (_effect is not { } effect) return;
        try
        {
            CloseNativeEditor();
            SavedState = effect.CaptureState();
            Close();
        }
        catch (EntryPointNotFoundException)
        {
            ShowEditorStatus("Loc.Vst3Air.UpdateBridge");
        }
        catch (Exception)
        {
            ShowEditorStatus("Loc.Vst3Air.EditSaveFailed");
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close();

    private Control CreateParameterRow(Vst3PreviewEffect effect, Vst3PreviewParameter parameter)
    {
        var title = new TextBlock { Text = parameter.Title, TextTrimming = TextTrimming.CharacterEllipsis };
        var value = new TextBlock { Text = FormatValue(effect, parameter.Index, parameter.Value) };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(value, 1);
        header.Children.Add(title);
        header.Children.Add(value);

        var interval = parameter.StepCount > 0 ? 1.0 / parameter.StepCount : 0.01;
        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 1,
            Value = parameter.Value,
            IsSnapToTickEnabled = parameter.StepCount > 0,
            TickFrequency = interval,
            SmallChange = interval
        };

        var current = parameter.Value;
        _updateRows[parameter.Index] = newValue =>
        {
            current = newValue;
            slider.Value = current;
            value.Text = FormatValue(effect, parameter.Index, current);
        };

        slider.PropertyChanged += (_, change) =>
        {
            if (change.Property != RangeBase.ValueProperty || current == slider.Value) return;
            if (effect.TrySetParameter(parameter.Index, slider.Value))
            {
                current = slider.Value;
                value.Text = FormatValue(effect, parameter.Index, current);
            }
            else
            {
                slider.Value = current;
            }
        };

        var row = new StackPanel { Spacing = 3 };
        row.Children.Add(header);
        row.Children.Add(slider);
        return row;
    }

    private void OnOpenEditorClick(object? sender, RoutedEventArgs e)
    {
        if (_effect is not { } effect || TryGetPlatformHandle() is not { } owner)
            return;

        var expectedHandle = Vst3PreviewEffect.NativeEditorHandleDescriptor;
        if (owner.HandleDescriptor != expectedHandle)
        {
            ShowEditorStatus("Loc.Vst3Air.EditorUnavailable");
            return;
        }

        try
        {
            _editorOpened = effect.TryOpenEditor(owner.Handle);
            EditorStatus.IsVisible = !_editorOpened;
            if (_editorOpened)
                _editorTimer.Start();
            else if (!_editorOpened)
                ShowEditorStatus("Loc.Vst3Air.EditorUnavailable");
        }
        catch (EntryPointNotFoundException)
        {
            ShowEditorStatus("Loc.Vst3Air.UpdateBridge");
        }
    }

    private void CloseNativeEditor()
    {
        _editorTimer.Stop();
        if (!_editorOpened) return;

        _editorOpened = false;
        _effect?.CloseEditor();
    }

    private void RefreshParameterRows()
    {
        if (_effect is null) return;

        foreach (var parameter in _effect.GetParameters())
            if (_updateRows.TryGetValue(parameter.Index, out var update))
                update(parameter.Value);
    }

    private void ShowEditorStatus(string key)
    {
        EditorStatus.Text = LocalizationService.GetString(key);
        EditorStatus.IsVisible = true;
    }

    private static string FormatValue(Vst3PreviewEffect effect, int index, double value)
        => effect.FormatParameter(index, value) is { Length: > 0 } formatted ? formatted : $"{value:P0}";
}
