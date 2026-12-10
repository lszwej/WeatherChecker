# WeatherChecker

A .NET 10 web application that returns the current weather and a daily forecast for geographic coordinates. The data comes from the free [Open-Meteo](https://open-meteo.com/) API, and weather condition descriptions are in Polish.

**Live version on Azure:** https://weatherchecker-20261208.azurewebsites.net

## How it works

1. The user enters latitude and longitude in the form. The defaults are 50.03 and 19.56. You can also skip the form and call the API directly.
2. The endpoint validates the coordinates: latitude must be between -90 and 90, and longitude between -180 and 180. Invalid input returns `400` with details in `ValidationProblem` format.
3. `OpenMeteoWeatherService` fetches the data from Open-Meteo. Requests are retried on transient provider errors (`AddStandardResilienceHandler`).
4. The WMO weather code returned by Open-Meteo is mapped to a Polish description, e.g. `73` → "Umiarkowane opady śniegu" (moderate snowfall).
5. The result is returned as JSON, and the form displays it on the page. If Open-Meteo does not respond, the application returns `502 Bad Gateway` in `ProblemDetails` format.

## Interface

### Web page

The root address (`/`) serves the form "Sprawdzanie pogody dla lokalizacji" (check the weather for a location). The **Sprawdź pogodę** (check weather) button fetches the current conditions, and **Wyczyść** (clear) resets the form.

### API

| Method | Path | Parameters | Description |
|---|---|---|---|
| GET | `/weather/current` | `latitude`, `longitude` | Current weather |
| GET | `/weather/forecast` | `latitude`, `longitude`, `days` (1–16, default 7) | Daily forecast |

Example:

```
GET https://weatherchecker-20261208.azurewebsites.net/weather/current?latitude=50.03&longitude=19.56
```

```json
{
  "location": { "latitude": 50.025303, "longitude": 19.565186 },
  "timeZone": "Europe/Warsaw",
  "observedAt": "2026-12-09T21:00:00+01:00",
  "temperatureCelsius": -0.9,
  "apparentTemperatureCelsius": -3.5,
  "relativeHumidityPercent": 95,
  "windSpeedKmh": 1.8,
  "condition": { "code": 73, "description": "Umiarkowane opady śniegu" }
}
```

For each day, the forecast (`/weather/forecast`) returns: the date, minimum and maximum temperature, total precipitation, maximum wind speed and a description of the conditions.

## Project structure

```
WeatherChecker/
├── Configuration/   # Open-Meteo options and DI service registration
├── Endpoints/       # minimal API endpoints (/weather/...)
├── Inter/           # interfaces (IWeatherService)
├── Impl/            # implementations: Open-Meteo client, provider error handling
├── Models/          # domain records and WMO code mapping
└── wwwroot/         # HTML form, CSS and JS
WeatherCheckerTests/ # xUnit tests (unit tests and integration tests with WebApplicationFactory)
```

## Running locally

Requires the .NET 10 SDK.

```powershell
dotnet run --project .\WeatherChecker\WeatherChecker.csproj
```

The application URL is printed to the console and defined in `Properties/launchSettings.json`. In the Development environment, the OpenAPI document is available at `/openapi/v1.json`.

The Open-Meteo API URL is set in `appsettings.json` under `OpenMeteo:BaseUrl`.

## Tests

```powershell
dotnet test
```

## License

The project is released under the license described in the [LICENSE](LICENSE) file.
