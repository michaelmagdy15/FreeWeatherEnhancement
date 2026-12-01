using System;
using System.Globalization;

namespace SkyWeave.Core.Services;

public enum SatelliteLayerProvider
{
    Auto = 0,
    NasaGibsViirs = 1,
    NasaGibsGoesEast = 2,
    NasaGibsGoesWest = 3,
    EumetsatMeteosatIr = 4
}

/// <summary>
/// Builds verified keyless global satellite cloud &amp; IR overlay tile URLs for the radar map canvas
/// (NASA GIBS VIIRS/GOES + EUMETSAT View WMS Meteosat IR 10.8um). Map overlay only (NFR-C1).
/// </summary>
public static class SatelliteTileService
{
    private const double EarthOriginShiftMeters = 20037508.342789244;

    public static SatelliteLayerProvider ResolveProvider(SatelliteLayerProvider requested, double longitudeDegrees)
    {
        if (requested != SatelliteLayerProvider.Auto)
            return requested;

        if (longitudeDegrees >= -30.0 && longitudeDegrees <= 65.0)
            return SatelliteLayerProvider.EumetsatMeteosatIr;

        if (longitudeDegrees >= -105.0 && longitudeDegrees < -30.0)
            return SatelliteLayerProvider.NasaGibsGoesEast;

        if (longitudeDegrees >= -170.0 && longitudeDegrees < -105.0)
            return SatelliteLayerProvider.NasaGibsGoesWest;

        return SatelliteLayerProvider.NasaGibsViirs;
    }

    public static string GetDisplayLabel(SatelliteLayerProvider provider) => provider switch
    {
        SatelliteLayerProvider.EumetsatMeteosatIr => "EUMETSAT Meteosat IR 10.8µm",
        SatelliteLayerProvider.NasaGibsGoesEast => "NOAA GOES-East Clean IR",
        SatelliteLayerProvider.NasaGibsGoesWest => "NOAA GOES-West Clean IR",
        SatelliteLayerProvider.NasaGibsViirs => "NASA GIBS VIIRS True Color",
        _ => "Auto Regional Satellite"
    };

    public static string BuildTileUrl(
        SatelliteLayerProvider provider,
        int z,
        int x,
        int y,
        DateTime? utcDate = null)
    {
        int clampedZ = Math.Clamp(z, 1, 9);
        int maxTiles = 1 << clampedZ;
        int wrappedX = ((x % maxTiles) + maxTiles) % maxTiles;
        int clampedY = Math.Clamp(y, 0, maxTiles - 1);
        var dateStr = (utcDate ?? DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return provider switch
        {
            SatelliteLayerProvider.EumetsatMeteosatIr => BuildEumetsatWmsTileUrl(clampedZ, wrappedX, clampedY),
            SatelliteLayerProvider.NasaGibsGoesEast =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/GOES-East_ABI_Band13_Clean_Infrared/default/{dateStr}/GoogleMapsCompatible_Level9/{clampedZ}/{clampedY}/{wrappedX}.png",
            SatelliteLayerProvider.NasaGibsGoesWest =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/GOES-West_ABI_Band13_Clean_Infrared/default/{dateStr}/GoogleMapsCompatible_Level9/{clampedZ}/{clampedY}/{wrappedX}.png",
            _ =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/VIIRS_SNPP_CorrectedReflectance_TrueColor/default/{dateStr}/GoogleMapsCompatible_Level9/{clampedZ}/{clampedY}/{wrappedX}.jpg"
        };
    }

    public static string GetTemplateUrlForWebMap(SatelliteLayerProvider resolvedProvider, DateTime? utcDate = null)
    {
        var dateStr = (utcDate ?? DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return resolvedProvider switch
        {
            SatelliteLayerProvider.EumetsatMeteosatIr =>
                "https://view.eumetsat.int/geoserver/wms?service=WMS&request=GetMap&version=1.3.0&layers=msg_fes:ir108&styles=&format=image/png&transparent=true&crs=EPSG:3857&width=256&height=256&bbox={bbox-epsg-3857}",
            SatelliteLayerProvider.NasaGibsGoesEast =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/GOES-East_ABI_Band13_Clean_Infrared/default/{dateStr}/GoogleMapsCompatible_Level9/{{z}}/{{y}}/{{x}}.png",
            SatelliteLayerProvider.NasaGibsGoesWest =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/GOES-West_ABI_Band13_Clean_Infrared/default/{dateStr}/GoogleMapsCompatible_Level9/{{z}}/{{y}}/{{x}}.png",
            _ =>
                $"https://gibs.earthdata.nasa.gov/wmts/epsg3857/best/VIIRS_SNPP_CorrectedReflectance_TrueColor/default/{dateStr}/GoogleMapsCompatible_Level9/{{z}}/{{y}}/{{x}}.jpg"
        };
    }

    private static string BuildEumetsatWmsTileUrl(int z, int x, int y)
    {
        double resolution = (2.0 * EarthOriginShiftMeters) / (1 << z);
        double minX = -EarthOriginShiftMeters + x * resolution;
        double maxX = minX + resolution;
        double maxY = EarthOriginShiftMeters - y * resolution;
        double minY = maxY - resolution;

        return string.Format(
            CultureInfo.InvariantCulture,
            "https://view.eumetsat.int/geoserver/wms?service=WMS&request=GetMap&version=1.3.0&layers=msg_fes:ir108&styles=&format=image/png&transparent=true&crs=EPSG:3857&width=256&height=256&bbox={0:F2},{1:F2},{2:F2},{3:F2}",
            minX, minY, maxX, maxY);
    }
}
