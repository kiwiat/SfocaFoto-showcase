using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace SfocaFoto.App.Controls;

/// <summary>
/// Mostra l'anteprima adattata alla finestra e trasforma il trascinamento del mouse
/// in punti del pennello (coordinate dell'anteprima).
/// </summary>
public sealed class PhotoView : Control
{
    private WriteableBitmap? _bitmap;
    private Rect _target;
    private Point? _cursor;
    private SKPoint? _last;
    private bool _painting;

    /// <summary>Se vero il mouse dipinge e viene mostrato il cerchio del pennello.</summary>
    public bool BrushEnabled { get; set; }

    /// <summary>Diametro del pennello in pixel dell'anteprima.</summary>
    public Func<float> BrushDiameter { get; set; } = () => 20;

    public event Action? StrokeStarted;
    public event Action<IReadOnlyList<SKPoint>, float>? StrokePainted;

    public PhotoView()
    {
        ClipToBounds = true;
        Focusable = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
    }

    public void Show(SKBitmap? image)
    {
        if (image is null)
        {
            _bitmap?.Dispose();
            _bitmap = null;
            InvalidateVisual();
            return;
        }

        if (_bitmap is null || _bitmap.PixelSize.Width != image.Width || _bitmap.PixelSize.Height != image.Height)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(new PixelSize(image.Width, image.Height), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Premul);
        }

        using (var fb = _bitmap.Lock())
        {
            unsafe
            {
                var src = (byte*)image.GetPixels();
                var dst = (byte*)fb.Address;
                var rowBytes = Math.Min(image.RowBytes, fb.RowBytes);
                for (var y = 0; y < image.Height; y++)
                    Buffer.MemoryCopy(src + (long)y * image.RowBytes, dst + (long)y * fb.RowBytes, fb.RowBytes, rowBytes);
            }
        }
        image.Dispose();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_bitmap is null) return;
        var iw = _bitmap.PixelSize.Width;
        var ih = _bitmap.PixelSize.Height;
        var scale = Math.Min((Bounds.Width - 24) / iw, (Bounds.Height - 24) / ih);
        if (scale <= 0) return;
        var w = iw * scale;
        var h = ih * scale;
        _target = new Rect((Bounds.Width - w) / 2, (Bounds.Height - h) / 2, w, h);
        context.DrawImage(_bitmap, new Rect(0, 0, iw, ih), _target);

        if (BrushEnabled && _cursor is { } c)
        {
            var r = BrushDiameter() * scale / 2;
            context.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), 3), c, r, r);
            context.DrawEllipse(null, new Pen(Brushes.White, 1.5), c, r, r);
        }
    }

    private SKPoint ToImage(Point p)
    {
        var s = _bitmap!.PixelSize.Width / _target.Width;
        return new SKPoint((float)((p.X - _target.X) * s), (float)((p.Y - _target.Y) * s));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!BrushEnabled || _bitmap is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Pointer.Capture(this);
        _painting = true;
        _last = null;
        StrokeStarted?.Invoke();
        StrokeTo(ToImage(e.GetPosition(this)));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _cursor = e.GetPosition(this);
        if (_painting && _bitmap is not null)
        {
            foreach (var pt in e.GetIntermediatePoints(this))
                StrokeTo(ToImage(pt.Position));
        }
        else if (BrushEnabled)
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _painting = false;
        _last = null;
        e.Pointer.Capture(null);
    }

    /// <summary>Rotellina sopra la foto con il pennello attivo: +1 / -1.</summary>
    public event Action<int>? SizeWheel;

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (!BrushEnabled || e.Delta.Y == 0) return;
        SizeWheel?.Invoke(e.Delta.Y > 0 ? 1 : -1);
        e.Handled = true;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _cursor = null;
        InvalidateVisual();
    }

    private void StrokeTo(SKPoint p)
    {
        var d = BrushDiameter();
        var points = new List<SKPoint>();
        if (_last is { } last)
        {
            var dx = p.X - last.X;
            var dy = p.Y - last.Y;
            var n = Math.Max(1, (int)(MathF.Sqrt(dx * dx + dy * dy) / Math.Max(1f, d / 6)));
            for (var i = 1; i <= n; i++) points.Add(new SKPoint(last.X + dx * i / n, last.Y + dy * i / n));
        }
        else
        {
            points.Add(p);
        }
        _last = p;
        StrokePainted?.Invoke(points, d / 2);
    }
}
