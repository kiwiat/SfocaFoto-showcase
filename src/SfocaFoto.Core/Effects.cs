using SkiaSharp;

namespace SfocaFoto.Core;

public static class Effects
{
    /// <summary>
    /// Applica l'effetto a <paramref name="source"/>. La forza è relativa al lato lungo della
    /// foto originale, così anteprima ridotta e foto intera danno lo stesso risultato visivo.
    /// </summary>
    public static SKBitmap Apply(SKBitmap source, EffectKind kind, int strength, int fullWidth, int fullHeight) =>
        kind == EffectKind.Pixelate
            ? Pixelate(source, PixelBlockSize(strength, fullWidth, fullHeight), fullWidth, fullHeight)
            : Blur(source, BlurSigma(strength, Math.Max(source.Width, source.Height)));

    public static float BlurSigma(int strength, int longSide) => Math.Max(0.5f, strength / 100f * longSide * 0.03f);

    public static float PixelBlockSize(int strength, int fullWidth, int fullHeight) =>
        Math.Max(2f, strength / 100f * Math.Max(fullWidth, fullHeight) * 0.05f);

    public static SKBitmap Blur(SKBitmap source, float sigma)
    {
        var result = new SKBitmap(Imaging.Info(source.Width, source.Height));
        using var canvas = new SKCanvas(result);
        // Clamp: i bordi restano pieni invece di sfumare nel trasparente.
        using var filter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { ImageFilter = filter };
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, paint);
        return result;
    }

    public static SKBitmap Pixelate(SKBitmap source, float blockInFullPixels, int fullWidth, int fullHeight)
    {
        // Il numero di blocchi si calcola sulla foto intera: la griglia è identica in anteprima.
        var cols = Math.Max(1, (int)Math.Round(fullWidth / blockInFullPixels));
        var rows = Math.Max(1, (int)Math.Round(fullHeight / blockInFullPixels));
        using var small = Imaging.Resize(source, cols, rows);
        var result = new SKBitmap(Imaging.Info(source.Width, source.Height));
        using var canvas = new SKCanvas(result);
        using var image = SKImage.FromBitmap(small);
        canvas.DrawImage(image, new SKRect(0, 0, source.Width, source.Height),
            new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None), null);
        return result;
    }
}
