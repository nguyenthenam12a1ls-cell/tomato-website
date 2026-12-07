namespace Tomato.Application.Interfaces.ExternalServices;

public interface IGeoClient
{
    double? CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2);
    Task<(double Latitude, double Longitude)?> GeocodeAddressAsync(string addressQuery, CancellationToken ct = default);
}
