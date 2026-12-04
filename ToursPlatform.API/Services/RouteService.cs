using System.Globalization;

namespace ToursPlatform.Services;

public sealed record EstimacionRuta(double DistanciaKm, int DuracionMinutos, string GoogleMapsUrl, string WazeUrl);

/// <summary>Cálculo aproximado de distancia/tiempo (Haversine) y enlaces directos a Google Maps y Waze.</summary>
public sealed class RouteService
{
    public EstimacionRuta Estimar(decimal origenLat, decimal origenLng, decimal destinoLat, decimal destinoLng)
    {
        var kmLineal = HaversineKm((double)origenLat, (double)origenLng, (double)destinoLat, (double)destinoLng);
        var kmVial = Math.Round(kmLineal * 1.30, 1);
        var minutos = Math.Max(5, (int)Math.Round(kmVial / 55.0 * 60.0));
        var (gmaps, waze) = EnlacesMapa(destinoLat, destinoLng);
        return new EstimacionRuta(kmVial, minutos, gmaps, waze);
    }

    public static (string GoogleMapsUrl, string WazeUrl) EnlacesMapa(decimal lat, decimal lng)
    {
        var la = lat.ToString(CultureInfo.InvariantCulture);
        var lo = lng.ToString(CultureInfo.InvariantCulture);
        return (
            $"https://www.google.com/maps/dir/?api=1&destination={la},{lo}",
            $"https://waze.com/ul?ll={la},{lo}&navigate=yes"
        );
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * R * Math.Asin(Math.Sqrt(a));
    }
}
