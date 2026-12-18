using SkiaSharp;

namespace SfocaFoto.Core;

public enum BlurArea { WholePhoto, Zones }

public enum EffectKind { Blur, Pixelate }

/// <summary>
/// Stato della foto in modifica. Si lavora su un'anteprima ridotta (veloce a schermo);
/// al salvataggio lo stesso effetto viene ricalcolato sulla foto a piena risoluzione.
/// </summary>
public sealed class PhotoEditor : IDisposable
{
    public const int PreviewMaxSide = 1600;
    private const int UndoLimit = 30;

    private readonly List<SKBitmap> _undo = new();
    private SKBitmap? _effectPreview;

    public SKBitmap? Full { get; private set; }
    public SKBitmap? Preview { get; private set; }

    /// <summary>Zone dipinte col pennello, alla risoluzione dell'anteprima (Alpha8).</summary>
    public SKBitmap? Mask { get; private set; }

    public BlurArea Area { get; set; } = BlurArea.Zones;
    public EffectKind Effect { get; private set; } = EffectKind.Blur;
    public int Strength { get; private set; } = 35;
    public bool Invert { get; set; }
    public bool HasPhoto => Full is not null;
    public bool CanUndo => _undo.Count > 0;

    public void Load(SKBitmap photo)
    {
        DisposeAll();
        Full = photo;
        var scale = Math.Min(1.0, (double)PreviewMaxSide / Math.Max(photo.Width, photo.Height));
        Preview = scale < 1
            ? Imaging.Resize(photo, (int)Math.Round(photo.Width * scale), (int)Math.Round(photo.Height * scale))
            : photo.Copy();
        Mask = new SKBitmap(new SKImageInfo(Preview.Width, Preview.Height, SKColorType.Alpha8, SKAlphaType.Premul));
        Mask.Erase(SKColors.Transparent);
        RebuildEffect();
    }

    public void SetEffect(EffectKind effect, int strength)
    {
        Effect = effect;
        Strength = Math.Clamp(strength, 1, 100);
        RebuildEffect();
    }

    private void RebuildEffect()
    {
        if (Preview is null || Full is null) return;
        _effectPreview?.Dispose();
        _effectPreview = Effects.Apply(Preview, Effect, Strength, Full.Width, Full.Height);
    }

    /// <summary>Diametro del pennello in pixel dell'anteprima (size 1–100).</summary>
    public float BrushDiameter(int size) =>
        Preview is null ? 10 : Math.Max(4f, size / 100f * Math.Max(Preview.Width, Preview.Height) * 0.25f);

    public void BeginStroke()
    {
        if (Mask is null) return;
        _undo.Add(Mask.Copy());
        if (_undo.Count > UndoLimit)
        {
            _undo[0].Dispose();
            _undo.RemoveAt(0);
        }
    }

    /// <summary>Dipinge (o cancella) punti morbidi sulla maschera, coordinate dell'anteprima.</summary>
    public void Paint(IEnumerable<SKPoint> points, float radius, bool erase)
    {
        if (Mask is null) return;
        using var canvas = new SKCanvas(Mask);
        foreach (var p in points)
        {
            using var shader = SKShader.CreateRadialGradient(p, radius,
                new[] { SKColors.Black, SKColors.Black, SKColors.Transparent },
                new[] { 0f, 0.55f, 1f }, SKShaderTileMode.Clamp);
            using var paint = new SKPaint
            {
                Shader = shader,
                IsAntialias = true,
                BlendMode = erase ? SKBlendMode.DstOut : SKBlendMode.SrcOver,
            };
            canvas.DrawCircle(p, radius, paint);
        }
    }

    public void Undo()
    {
        if (_undo.Count == 0) return;
        Mask?.Dispose();
        Mask = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
    }

    public void ClearZones()
    {
        if (Mask is null) return;
        BeginStroke();
        Mask.Erase(SKColors.Transparent);
    }

    /// <summary>Anteprima del risultato (o della foto originale se <paramref name="original"/>).</summary>
    public SKBitmap? RenderPreview(bool original = false)
    {
        if (Preview is null || _effectPreview is null) return null;
        if (original) return Preview.Copy();
        return Imaging.Compose(Preview, _effectPreview, Area == BlurArea.Zones ? Mask : null, Invert);
    }

    /// <summary>Risultato finale a piena risoluzione.</summary>
    public SKBitmap RenderFull()
    {
        if (Full is null) throw new InvalidOperationException("Nessuna foto aperta.");
        using var effect = Effects.Apply(Full, Effect, Strength, Full.Width, Full.Height);
        return Imaging.Compose(Full, effect, Area == BlurArea.Zones ? Mask : null, Invert);
    }

    public void Save(string path)
    {
        using var result = RenderFull();
        Imaging.Save(result, path);
    }

    private void DisposeAll()
    {
        foreach (var b in _undo) b.Dispose();
        _undo.Clear();
        _effectPreview?.Dispose(); _effectPreview = null;
        Mask?.Dispose(); Mask = null;
        Preview?.Dispose(); Preview = null;
        Full?.Dispose(); Full = null;
    }

    public void Dispose() => DisposeAll();
}
