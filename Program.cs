using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement, Path.GetDirectoryName(path)!),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input, string directory)
{
    decimal panelWidth = Dim(input, "panelWidthMm", positive: true);
    decimal panelHeight = Dim(input, "panelHeightMm", positive: true);
    decimal spine = Dim(input, "spineMm");
    decimal closure = Dim(input, "closureFlapMm");
    decimal top = Dim(input, "topFlapMm");
    decimal bottom = Dim(input, "bottomFlapMm");
    decimal bleed = Dim(input, "bleedMm");
    decimal stockWidth = Dim(input, "stockWidthMm", positive: true);
    decimal stockHeight = Dim(input, "stockHeightMm", positive: true);
    decimal stockMargin = input.TryGetProperty("stockEdgeMarginMm", out _) ? Dim(input, "stockEdgeMarginMm") : 0m;
    if (stockMargin * 2 >= Math.Min(stockWidth, stockHeight))
        throw new ArgumentException("Stock margins leave no usable board area.");

    decimal trimWidth = closure + 2m * panelWidth + spine;
    decimal trimHeight = top + panelHeight + bottom;
    decimal artworkWidth = trimWidth + 2m * bleed;
    decimal artworkHeight = trimHeight + 2m * bleed;
    decimal usableWidth = stockWidth - 2m * stockMargin;
    decimal usableHeight = stockHeight - 2m * stockMargin;
    var orientations = new[] { Check("as-cut", artworkWidth, artworkHeight), Check("quarter-turn", artworkHeight, artworkWidth) };
    string[] fitting = orientations.Where(item => item.Fits).Select(item => item.Orientation).ToArray();

    var layers = new List<Layer>();
    decimal bodyY = bleed + top;
    decimal backX = bleed + closure;
    decimal frontX = backX + panelWidth + spine;
    layers.Add(new("back", backX, bodyY, panelWidth, panelHeight));
    layers.Add(new("front", frontX, bodyY, panelWidth, panelHeight));
    if (spine > 0) layers.Add(new("spine", backX + panelWidth, bodyY, spine, panelHeight));
    if (closure > 0) layers.Add(new("closure-flap", bleed, bodyY, closure, panelHeight));
    if (top > 0) layers.Add(new("top-flap", backX, bleed, panelWidth, top));
    if (bottom > 0) layers.Add(new("bottom-flap", backX, bodyY + panelHeight, panelWidth, bottom));
    return new { trimWidthMm = trimWidth, trimHeightMm = trimHeight,
        artworkWidthMm = artworkWidth, artworkHeightMm = artworkHeight,
        usableStockWidthMm = usableWidth, usableStockHeightMm = usableHeight, fits = fitting.Length > 0,
        fittingOrientations = fitting, orientations, layers };

    Fit Check(string name, decimal width, decimal height) =>
        new(name, width <= usableWidth && height <= usableHeight,
            Math.Max(width - usableWidth, 0m), Math.Max(height - usableHeight, 0m));
}

static decimal Dim(JsonElement input, string name, bool positive = false)
{
    decimal value = input.GetProperty(name).GetDecimal();
    if (value < 0 || (positive && value == 0) || value > 100_000m)
        throw new ArgumentException($"{name} must be within the supported millimeter range.");
    return value;
}

sealed record Fit(string Orientation, bool Fits, decimal WidthOverMm, decimal HeightOverMm);
sealed record Layer(string Name, decimal Xmm, decimal Ymm, decimal WidthMm, decimal HeightMm);
