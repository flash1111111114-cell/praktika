using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ColorExtractor;

public record ColorResult(byte R, byte G, byte B)
{
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";
}

public static class ColorExtractorService
{
    public static (ColorResult Primary, ColorResult Secondary) ExtractContrastingColors(string imagePath, int bucketSize = 24)
    {
        using var image = Image.Load<Rgba32>(imagePath);
        image.Mutate(ctx => ctx.Resize(new ResizeOptions
        {
            Size = new Size(150, 150),
            Mode = ResizeMode.Max
        }));

        var histogram = new Dictionary<(byte, byte, byte), int>();

        image.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    var pixel = row[x];
                    if (pixel.A < 128)
                    {
                        continue;
                    }

                    var key = Bucketize(pixel.R, pixel.G, pixel.B, bucketSize);
                    histogram[key] = histogram.GetValueOrDefault(key) + 1;
                }
            }
        });

        if (histogram.Count == 0)
        {
            throw new InvalidOperationException("Image has no visible pixels");
        }

        var sorted = histogram.OrderByDescending(kv => kv.Value).ToList();
        var primaryEntry = sorted[0];
        var primary = new ColorResult(primaryEntry.Key.Item1, primaryEntry.Key.Item2, primaryEntry.Key.Item3);

        var secondaryEntry = sorted
            .Skip(1)
            .OrderByDescending(kv => ContrastScore(primary, kv.Key) * Math.Log(kv.Value + 1))
            .FirstOrDefault();

        var secondary = secondaryEntry.Key == default
            ? primary
            : new ColorResult(secondaryEntry.Key.Item1, secondaryEntry.Key.Item2, secondaryEntry.Key.Item3);

        return (primary, secondary);
    }

    private static (byte, byte, byte) Bucketize(byte r, byte g, byte b, int bucketSize)
    {
        byte Reduce(byte value) => (byte)(value / bucketSize * bucketSize);
        return (Reduce(r), Reduce(g), Reduce(b));
    }

    private static double ContrastScore(ColorResult a, (byte, byte, byte) b)
    {
        double luminanceA = RelativeLuminance(a.R, a.G, a.B);
        double luminanceB = RelativeLuminance(b.Item1, b.Item2, b.Item3);

        double lighter = Math.Max(luminanceA, luminanceB);
        double darker = Math.Min(luminanceA, luminanceB);

        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double RelativeLuminance(byte r, byte g, byte b)
    {
        double Linearize(byte channel)
        {
            double c = channel / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(r) + 0.7152 * Linearize(g) + 0.0722 * Linearize(b);
    }
}
