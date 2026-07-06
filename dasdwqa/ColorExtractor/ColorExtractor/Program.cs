using ColorExtractor;

if (args.Length == 0)
{
    Console.WriteLine("Usage: dotnet run <path-to-image>");
    return;
}

var imagePath = args[0];

if (!File.Exists(imagePath))
{
    Console.WriteLine($"File not found: {imagePath}");
    return;
}

var (primary, secondary) = ColorExtractorService.ExtractContrastingColors(imagePath);

Console.WriteLine($"Primary color:   {primary.ToHex()} (R={primary.R}, G={primary.G}, B={primary.B})");
Console.WriteLine($"Secondary color: {secondary.ToHex()} (R={secondary.R}, G={secondary.G}, B={secondary.B})");
