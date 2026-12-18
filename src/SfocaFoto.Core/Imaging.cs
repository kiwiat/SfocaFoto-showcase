using SkiaSharp;

namespace SfocaFoto.Core;

public static class Imaging
{
    public static readonly string[] OpenExtensions = [".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif"];

    public static SKImageInfo Info(int width, int height) =>
        new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

    /// <summary>Apre una foto e la raddrizza secondo l'orientamento EXIF (foto del telefono).</summary>
    public static SKBitmap Load(string path)
    {
        using var codec = SKCodec.Create(path)
                          ?? throw new InvalidDataException("Formato non riconosciuto. Usa JPG, PNG, WEBP, BMP o GIF.");
        var info = Info(codec.Info.Width, codec.Info.Height);
        var decoded = new SKBitmap(info);
        var res = codec.GetPixels(info, decoded.GetPixels());
        if (res is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            decoded.Dispose();
            throw new InvalidDataException($"Impossibile leggere l'immagine ({res}).");
        }
        return ApplyOrigin(decoded, codec.EncodedOrigin);
    }

    public static SKBitmap ApplyOrigin(SKBitmap src, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft) return src;
        float w = src.Width, h = src.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        // x' = a*x + b*y + c ; y' = d*x + e*y + f
        var m = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        var dst = new SKBitmap(Info(swap ? src.Height : src.Width, swap ? src.Width : src.Height));
        using (var canvas = new SKCanvas(dst))
        {
            canvas.SetMatrix(m);
            canvas.DrawBitmap(src, 0, 0);
        }
        src.Dispose();
        return dst;
    }

    public static SKBitmap Resize(SKBitmap src, int width, int height)
    {
        var dst = new SKBitmap(Info(width, height));
        using var canvas = new SKCanvas(dst);
        using var image = SKImage.FromBitmap(src);
        canvas.DrawImage(image, new SKRect(0, 0, width, height),
            new SKSamplingOptions(SKCubicResampler.Mitchell), null);
        return dst;
    }

    /// <summary>Originale + effetto; con una maschera l'effetto appare solo dove si è dipinto (o al contrario).</summary>
    public static SKBitmap Compose(SKBitmap original, SKBitmap effect, SKBitmap? mask, bool invert)
    {
        var result = new SKBitmap(Info(original.Width, original.Height));
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(original, 0, 0);
        if (mask is null)
        {
            canvas.DrawBitmap(effect, 0, 0);
            return result;
        }
        canvas.SaveLayer();
        canvas.DrawBitmap(effect, 0, 0);
        using var maskImage = SKImage.FromBitmap(mask);
        using var paint = new SKPaint { BlendMode = invert ? SKBlendMode.DstOut : SKBlendMode.DstIn };
        canvas.DrawImage(maskImage, new SKRect(0, 0, original.Width, original.Height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);
        canvas.Restore();
        return result;
    }

    /// <summary>Salva in base all'estensione: .jpg/.jpeg, .png, .webp.</summary>
    public static void Save(SKBitmap bitmap, string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var (format, quality) = ext switch
        {
            ".png" => (SKEncodedImageFormat.Png, 100),
            ".webp" => (SKEncodedImageFormat.Webp, 95),
            ".jpg" or ".jpeg" => (SKEncodedImageFormat.Jpeg, 95),
            _ => throw new ArgumentException("Scegli un nome che finisce con .jpg, .png o .webp."),
        };
        using var flattened = format == SKEncodedImageFormat.Jpeg ? OnWhite(bitmap) : null;
        using var image = SKImage.FromBitmap(flattened ?? bitmap);
        using var data = image.Encode(format, quality)
                         ?? throw new IOException("Codifica dell'immagine non riuscita.");
        using var file = File.Create(path);
        data.SaveTo(file);
    }

    private static SKBitmap OnWhite(SKBitmap src)
    {
        var dst = new SKBitmap(Info(src.Width, src.Height));
        using var canvas = new SKCanvas(dst);
        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(src, 0, 0);
        return dst;
    }
}
