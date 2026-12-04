namespace Cloudland.APM.ShareObjects.Common;

public static class GeoCoordinateValidator
{
    public static bool IsValidCoordinate(double latitude, double longitude)
        => latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180 && (latitude != 0 || longitude != 0);

    public static bool IsInKhuzestanBounds(double latitude, double longitude)
        => latitude is >= 29.5 and <= 33.2 && longitude is >= 47.5 and <= 50.8;
}
