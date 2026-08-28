using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

public static class OrbitWeather
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("OrbitIntelligence/1.0 (Windows; personal assistant)");
        return c;
    }

    public static bool LooksLikeWeatherQuery(string text)
        => Regex.IsMatch(text ?? "",
            @"\b(weather|temperature|forecast|rain|raining|sunny|cloudy|humidity|wind)\b",
            RegexOptions.IgnoreCase);

    public static async Task<string?> AnswerAsync(string query, CancellationToken ct = default)
    {
        var city = ExtractCity(query) ?? DefaultCity();
        var geo = await GeocodeAsync(city, ct).ConfigureAwait(false);
        if (geo is null) return $"I couldn't find weather for {city}.";

        try
        {
            var g = geo.Value;
            var url =
                $"https://api.open-meteo.com/v1/forecast?latitude={g.Lat}&longitude={g.Lon}" +
                "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m" +
                "&timezone=auto";
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var cur = doc.RootElement.GetProperty("current");
            var temp = cur.GetProperty("temperature_2m").GetDouble();
            var feels = cur.TryGetProperty("apparent_temperature", out var af) ? af.GetDouble() : temp;
            var code = cur.TryGetProperty("weather_code", out var wc) ? wc.GetInt32() : 0;
            var humidity = cur.TryGetProperty("relative_humidity_2m", out var hum) ? hum.GetInt32() : 0;
            var wind = cur.TryGetProperty("wind_speed_10m", out var w) ? w.GetDouble() : 0;

            var label = DescribeCode(code);
            var place = g.Name;
            if (!string.IsNullOrWhiteSpace(g.Country))
                place += ", " + g.Country;

            return $"In {place} it's {label}. {temp:F0} degrees, feels like {feels:F0}. Humidity {humidity}%, wind {wind:F0} km/h.";
        }
        catch
        {
            return null;
        }
    }

    private static string DefaultCity()
    {
        var env = Environment.GetEnvironmentVariable("ORBIT_WEATHER_CITY");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
        var tz = TimeZoneInfo.Local.Id;
        if (tz.Contains("India", StringComparison.OrdinalIgnoreCase)) return "New Delhi";
        if (tz.Contains("London", StringComparison.OrdinalIgnoreCase)) return "London";
        if (tz.Contains("New_York", StringComparison.OrdinalIgnoreCase)) return "New York";
        return "London";
    }

    private static string? ExtractCity(string query)
    {
        var m = Regex.Match(query,
            @"(?:weather|temperature|forecast)\s+(?:in|for|at)\s+(?<c>.+)$",
            RegexOptions.IgnoreCase);
        if (m.Success)
            return m.Groups["c"].Value.Trim().TrimEnd('.', '?', '!');

        m = Regex.Match(query, @"^(?:in|at)\s+(?<c>[a-zA-Z\s]+?)\s+(?:what|how|is)\b", RegexOptions.IgnoreCase);
        if (m.Success)
            return m.Groups["c"].Value.Trim();

        return null;
    }

    private static async Task<GeoPlace?> GeocodeAsync(string name, CancellationToken ct)
    {
        try
        {
            var url = "https://geocoding-api.open-meteo.com/v1/search?name=" +
                      Uri.EscapeDataString(name) + "&count=1&language=en&format=json";
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("results", out var results)
                || results.GetArrayLength() == 0)
                return null;
            var r = results[0];
            return new GeoPlace(
                r.GetProperty("latitude").GetDouble(),
                r.GetProperty("longitude").GetDouble(),
                r.TryGetProperty("name", out var n) ? n.GetString() ?? name : name,
                r.TryGetProperty("country", out var c) ? c.GetString() : null);
        }
        catch
        {
            return null;
        }
    }

    private static string DescribeCode(int code)
    {
        return code switch
        {
            0 => "clear skies",
            1 => "mainly clear",
            2 => "partly cloudy",
            3 => "overcast",
            45 or 48 => "foggy",
            51 or 53 or 55 => "drizzle",
            61 or 63 or 65 => "rainy",
            66 or 67 => "freezing rain",
            71 or 73 or 75 => "snowy",
            77 => "snow grains",
            80 or 81 or 82 => "rain showers",
            85 or 86 => "snow showers",
            95 => "thunderstorms",
            96 or 99 => "thunderstorms with hail",
            _ => "variable conditions"
        };
    }
}

internal readonly record struct GeoPlace(double Lat, double Lon, string Name, string? Country);
