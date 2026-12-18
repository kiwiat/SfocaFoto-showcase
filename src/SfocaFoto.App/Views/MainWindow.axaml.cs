using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SfocaFoto.Core;

namespace SfocaFoto.App.Views;

public partial class MainWindow : Window
{
    private readonly PhotoEditor _editor = new();
    private readonly DispatcherTimer _effectTimer;
    private bool _showOriginal;
    private string _name = "foto";
    private string? _folder;

    public MainWindow()
    {
        InitializeComponent();

        _effectTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
        _effectTimer.Tick += (_, _) =>
        {
            _effectTimer.Stop();
            ApplyEffectSettings();
        };

        Photo.BrushDiameter = () => _editor.BrushDiameter((int)SizeSlider.Value);
        Photo.StrokeStarted += () =>
        {
            _editor.BeginStroke();
            UpdateButtons();
        };
        Photo.StrokePainted += (points, radius) =>
        {
            _editor.Paint(points, radius, ToolErase.IsChecked == true);
            Refresh();
        };
        Photo.SizeWheel += step => SizeSlider.Value = Math.Clamp(SizeSlider.Value + step * 3, 2, 100);

        // "Tieni premuto": il Button consuma la pressione, quindi ascoltiamo anche gli eventi già gestiti.
        CompareButton.AddHandler(PointerPressedEvent, (_, _) => SetOriginal(true), RoutingStrategies.Tunnel, true);
        CompareButton.AddHandler(PointerReleasedEvent, (_, _) => SetOriginal(false), RoutingStrategies.Tunnel, true);
        CompareButton.AddHandler(PointerCaptureLostEvent, (_, _) => SetOriginal(false), RoutingStrategies.Bubble, true);

        Stage.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        Stage.AddHandler(DragDrop.DropEvent, OnDrop);

        KeyDown += OnKeyDown;
        _folder = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
    }

    // ---------- apertura ----------

    private async void OnOpen(object? sender, RoutedEventArgs e) => await OpenDialogAsync();

    private async Task OpenDialogAsync()
    {
        var options = new FilePickerOpenOptions
        {
            Title = "Apri foto",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Immagini") { Patterns = Imaging.OpenExtensions.Select(x => "*" + x).ToArray() },
            ],
        };
        if (!string.IsNullOrEmpty(_folder))
            options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(_folder);
        var files = await StorageProvider.OpenFilePickerAsync(options);
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path) OpenPath(path);
    }

    public void OpenPath(string path)
    {
        try
        {
            var bitmap = Imaging.Load(path);
            _editor.Load(bitmap);
            _editor.SetEffect(FxPixel.IsChecked == true ? EffectKind.Pixelate : EffectKind.Blur, (int)StrengthSlider.Value);
        }
        catch (Exception ex)
        {
            Status($"Non riesco ad aprire «{Path.GetFileName(path)}»: {ex.Message}");
            return;
        }

        _name = Path.GetFileNameWithoutExtension(path);
        _folder = Path.GetDirectoryName(path);
        EmptyText.IsVisible = false;
        BrushToggle.IsEnabled = true;
        BrushToggle.IsChecked = true; // pronto a sfocare subito
        Refresh();
        UpdateButtons();
        Status($"{Path.GetFileName(path)} · {_editor.Full!.Width}×{_editor.Full.Height} px");
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        var file = e.DataTransfer.TryGetFiles()?.FirstOrDefault();
        if (file?.TryGetLocalPath() is { } path) OpenPath(path);
    }

    // ---------- comandi ----------

    private void OnBrushToggled(object? sender, RoutedEventArgs e)
    {
        var on = BrushToggle.IsChecked == true;
        Photo.BrushEnabled = on;
        Photo.Cursor = on ? new Cursor(StandardCursorType.None) : Cursor.Default;
        BrushToggle.Content = on ? "Sfocatura attiva (B per fermare)" : "Attiva sfocatura";
        Photo.InvalidateVisual();
    }

    private void OnSizeChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (SizeLabel is null) return;
        SizeLabel.Text = $"Grandezza cerchio: {(int)e.NewValue}";
        Photo?.InvalidateVisual();
    }

    private void OnStrengthChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (StrengthLabel is null) return;
        StrengthLabel.Text = $"Intensità sfocatura: {(int)e.NewValue}";
        _effectTimer?.Start();
    }

    private void OnEffectChanged(object? sender, RoutedEventArgs e) => _effectTimer?.Start();

    private void ApplyEffectSettings()
    {
        if (!_editor.HasPhoto) return;
        _editor.SetEffect(FxPixel.IsChecked == true ? EffectKind.Pixelate : EffectKind.Blur, (int)StrengthSlider.Value);
        Refresh();
    }

    private void OnWholeChanged(object? sender, RoutedEventArgs e)
    {
        _editor.Area = WholeCheck.IsChecked == true ? BlurArea.WholePhoto : BlurArea.Zones;
        Refresh();
    }

    private void OnInvertChanged(object? sender, RoutedEventArgs e)
    {
        _editor.Invert = InvertCheck.IsChecked == true;
        Refresh();
    }

    private void OnUndo(object? sender, RoutedEventArgs e)
    {
        _editor.Undo();
        Refresh();
        UpdateButtons();
    }

    private void OnClear(object? sender, RoutedEventArgs e)
    {
        _editor.ClearZones();
        Refresh();
        UpdateButtons();
    }

    private void SetOriginal(bool on)
    {
        if (_showOriginal == on) return;
        _showOriginal = on;
        Refresh();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        switch (e.Key)
        {
            case Key.O when ctrl: _ = OpenDialogAsync(); break;
            case Key.S when ctrl: OnSave(null, new RoutedEventArgs()); break;
            case Key.Z when ctrl: OnUndo(null, new RoutedEventArgs()); break;
            case Key.B when BrushToggle.IsEnabled: BrushToggle.IsChecked = BrushToggle.IsChecked != true; break;
            case Key.OemOpenBrackets: SizeSlider.Value = Math.Max(2, SizeSlider.Value - 3); break;
            case Key.OemCloseBrackets: SizeSlider.Value = Math.Min(100, SizeSlider.Value + 3); break;
            default: return;
        }
        e.Handled = true;
    }

    // ---------- salvataggio ----------

    private async void OnSave(object? sender, RoutedEventArgs e)
    {
        if (!_editor.HasPhoto) return;
        var options = new FilePickerSaveOptions
        {
            Title = "Salva foto",
            SuggestedFileName = $"{_name}-sfocata.jpg",
            DefaultExtension = "jpg",
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType("JPEG") { Patterns = ["*.jpg", "*.jpeg"] },
                new FilePickerFileType("PNG") { Patterns = ["*.png"] },
                new FilePickerFileType("WEBP") { Patterns = ["*.webp"] },
            ],
        };
        if (!string.IsNullOrEmpty(_folder))
            options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(_folder);
        var file = await StorageProvider.SaveFilePickerAsync(options);
        if (file?.TryGetLocalPath() is not { } path) return;
        if (string.IsNullOrEmpty(Path.GetExtension(path))) path += ".jpg";

        Status("Salvataggio in corso…");
        SaveButton.IsEnabled = false;
        try
        {
            await Task.Run(() => _editor.Save(path));
            Status($"Salvata: {path}");
        }
        catch (Exception ex)
        {
            Status($"Salvataggio non riuscito: {ex.Message}");
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    // ---------- utilità ----------

    private void Refresh() => Photo.Show(_editor.RenderPreview(_showOriginal));

    private void UpdateButtons()
    {
        var has = _editor.HasPhoto;
        SaveButton.IsEnabled = has;
        CompareButton.IsEnabled = has;
        ClearButton.IsEnabled = has;
        UndoButton.IsEnabled = _editor.CanUndo;
    }

    private void Status(string text) => StatusText.Text = text;

    protected override void OnClosed(EventArgs e)
    {
        _editor.Dispose();
        base.OnClosed(e);
    }
}
