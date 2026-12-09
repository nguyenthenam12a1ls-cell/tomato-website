using System.Globalization;
using System.Text.Json;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.APIClients.Geo;

public sealed class NominatimGeoClient : IGeoClient, IDisposable
{
    private const double EarthRadiusKm = 6371.0;

    private readonly HttpClient _httpClient;

    public NominatimGeoClient()
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        };
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(3)
        };
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("TomatoFoodApp/1.0");
        _httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi");
    }

    public double? CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        if (double.IsNaN(lat1) || double.IsNaN(lon1) || double.IsNaN(lat2) || double.IsNaN(lon2))
        {
            return null;
        }

        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusKm * c, 1, MidpointRounding.AwayFromZero);
    }

    public async Task<(double Latitude, double Longitude)?> GeocodeAddressAsync(string addressQuery, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(addressQuery))
        {
            return null;
        }

        try
        {
            var encoded = Uri.EscapeDataString(addressQuery.Trim());
            var url = $"https://nominatim.openstreetmap.org/search?format=json&limit=1&countrycodes=vn&q={encoded}";

            using var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
            {
                return null;
            }

            var first = doc.RootElement[0];
            if (!first.TryGetProperty("lat", out var latEl) ||
                !first.TryGetProperty("lon", out var lonEl))
            {
                return null;
            }

            if (!double.TryParse(latEl.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(lonEl.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                return null;
            }

            return (lat, lon);
        }
        catch
        {
            return null;
        }
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
