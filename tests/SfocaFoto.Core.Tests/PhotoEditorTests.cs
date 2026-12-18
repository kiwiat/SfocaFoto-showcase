using SfocaFoto.Core;
using SkiaSharp;

namespace SfocaFoto.Core.Tests;

public class PhotoEditorTests
{
    /// <summary>Strisce verticali rosse e blu: la sfocatura le mescola, l'originale no.</summary>
    private static SKBitmap Stripes(int w, int h)
    {
        var bmp = new SKBitmap(Imaging.Info(w, h));
        using var c = new SKCanvas(bmp);
        c.Clear(SKColors.Red);
        using var blue = new SKPaint { Color = SKColors.Blue };
        for (var x = 0; x < w; x += 20) c.DrawRect(x, 0, 10, h, blue);
        return bmp;
    }

    private static bool IsPure(SKColor c) => c == SKColors.Red || c == SKColors.Blue;

    [Fact]
    public void Paint_blurs_only_where_the_brush_passed()
    {
        using var editor = new PhotoEditor();
        editor.Load(Stripes(400, 300));
        editor.BeginStroke();
        editor.Paint([new SKPoint(100, 150)], 40, erase: false);

        using var result = editor.RenderFull();
        Assert.False(IsPure(result.GetPixel(103, 150)));   // dentro il cerchio: sfocato
        Assert.True(IsPure(result.GetPixel(323, 150)));    // lontano: intatto
    }

    [Fact]
    public void Invert_blurs_everything_except_the_painted_zone()
    {
        using var editor = new PhotoEditor { Invert = true };
        editor.Load(Stripes(400, 300));
        editor.Paint([new SKPoint(100, 150)], 40, erase: false);

        using var result = editor.RenderFull();
        Assert.True(IsPure(result.GetPixel(103, 150)));
        Assert.False(IsPure(result.GetPixel(323, 150)));
    }

    [Fact]
    public void Undo_restores_the_photo_before_the_stroke()
    {
        using var editor = new PhotoEditor();
        editor.Load(Stripes(400, 300));
        editor.BeginStroke();
        editor.Paint([new SKPoint(100, 150)], 40, erase: false);
        editor.Undo();

        using var result = editor.RenderFull();
        Assert.True(IsPure(result.GetPixel(103, 150)));
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void Large_photo_keeps_full_resolution_when_saved()
    {
        using var editor = new PhotoEditor { Area = BlurArea.WholePhoto };
        editor.Load(Stripes(4000, 3000));
        Assert.Equal(PhotoEditor.PreviewMaxSide, Math.Max(editor.Preview!.Width, editor.Preview.Height));

        var path = Path.Combine(Path.GetTempPath(), $"sfoca-{Guid.NewGuid():N}.jpg");
        try
        {
            editor.Save(path);
            using var saved = SKBitmap.Decode(path);
            Assert.Equal(4000, saved.Width);
            Assert.Equal(3000, saved.Height);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Exif_rotation_swaps_width_and_height()
    {
        using var rotated = Imaging.ApplyOrigin(Stripes(40, 20), SKEncodedOrigin.RightTop);
        Assert.Equal(20, rotated.Width);
        Assert.Equal(40, rotated.Height);
    }
}
