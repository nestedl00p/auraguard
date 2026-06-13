namespace AuraGuard.Api.Weather;

/// <summary>
/// A ~0.1 degree weather grid cell (~11 km). All users inside the same cell share
/// weather fetches and snapshots, keeping provider API usage flat as users grow.
/// </summary>
public readonly record struct GridCell(double Lat, double Lon)
{
    public static GridCell FromCoordinates(double latitude, double longitude) =>
        new(Math.Round(latitude, 1), Math.Round(longitude, 1));

    public override string ToString() =>
        $"{Lat.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)},{Lon.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}";
}
