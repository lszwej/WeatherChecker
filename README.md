# WeatherChecker

A .NET 10 web application that returns the current weather and a daily forecast for a place name or geographic coordinates. The data comes from the free [Open-Meteo](https://open-meteo.com/) API, and the web page is available in Polish and English.

**Live version on Azure:** https://weatherchecker-20261208.azurewebsites.net

## How it works

1. On the main page the user searches for a place by name and picks one of the matches, which fetches the weather, or clicks a button to use the device's location instead. On the coordinates page the user enters latitude and longitude or picks one of the example Polish cities. The browser remembers recently used places, so they do not have to be entered again. You can also skip the pages and call the API directly.
2. The endpoint validates the coordinates: latitude must be between -90 and 90, and longitude between -180 and 180. Invalid input returns `400` with details in `ValidationProblem` format.
3. `OpenMeteoWeatherService` fetches the data from Open-Meteo. Place names are resolved by `OpenMeteoLocationSearchService`, which uses the separate Open-Meteo geocoding API, because the forecast API accepts only coordinates. Requests are retried on transient provider errors (`AddStandardResilienceHandler`).
4. The WMO weather code returned by Open-Meteo is mapped to a Polish description, e.g. `73` → "Umiarkowane opady śniegu" (moderate snowfall).
5. The result is returned as JSON, and the form displays it on the page. If Open-Meteo does not respond, the application returns `502 Bad Gateway` in `ProblemDetails` format.

## Interface

### Web page

The site has two pages, linked by the navigation at the top:

| Address | Page | Description |
|---|---|---|
| `/` | Lokalizacja (location) | **Szukaj** (search) lists up to 10 matching places with region, country and coordinates, so that places sharing a name can be told apart. Picking one fetches its current weather. **Użyj mojej lokalizacji** (use my location) fetches the weather for the device's location. |
| `/coordinates.html` | Współrzędne (coordinates) | The user enters latitude and longitude or picks an example city, and **Sprawdź pogodę** (check weather) fetches the current conditions. **Użyj mojej lokalizacji** fills in the coordinates of the device's location and fetches its weather. |

The device's location is read only after that button is clicked, by the browser's Geolocation API, which needs the user's consent and HTTPS (or `localhost`). The page rounds the coordinates to two decimal places (about 1 km) before sending them anywhere. The city and country are read from the same rounded coordinates by the free [BigDataCloud](https://www.bigdatacloud.com/docs/api/free-reverse-geocode-to-city-api) API, called directly from the browser as its terms require; if it does not respond, the page shows only the coordinates and the weather. If access is refused or the location cannot be determined, the page says so and the location can still be entered manually. Typing or searching cancels a detection in progress.

On both pages **Wyczyść** (clear) empties the fields and removes the result.

Each page remembers the last five entries in its own **Historia** (history) list: the location page keeps places found by name or read from the device, and the coordinates page keeps coordinates that were checked or read from the device. Picking an entry fetches its weather, and opening the page does so for the most recent one, without reading the device's location again. The **×** button removes a single entry, and **Wyczyść historię** (clear history) empties that page's list. The entries do not expire. They are kept only in the browser's `localStorage`, without any weather data, so the conditions shown are always freshly fetched. Names stay in the language they were found in.

The flag button next to the theme toggle switches the page between Polish (default) and English. The choice is remembered in the browser. The API itself always returns weather condition descriptions in Polish; the page translates them from the WMO code.

### API

| Method | Path | Parameters | Description |
|---|---|---|---|
| GET | `/weather/current` | `latitude`, `longitude` | Current weather |
| GET | `/weather/forecast` | `latitude`, `longitude`, `days` (1–16, default 7) | Daily forecast |
| GET | `/locations` | `name` (2–100 characters), `language` (`pl` or `en`, default `pl`) | Places matching the name, described in the given language; an empty array if there are none |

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

Example place search, `GET /locations?name=Zakopane` (first match):

```json
[
  {
    "name": "Zakopane",
    "region": "Województwo małopolskie",
    "country": "Polska",
    "coordinates": { "latitude": 49.29899, "longitude": 19.94885 }
  }
]
```

For each day, the forecast (`/weather/forecast`) returns: the date, minimum and maximum temperature, total precipitation, maximum wind speed and a description of the conditions.

## Project structure

```
WeatherChecker/
├── Configuration/   # Open-Meteo options, DI service registration and Serilog log paths
├── Endpoints/       # minimal API endpoints (/weather/..., /locations)
├── Inter/           # interfaces (IWeatherService, ILocationSearchService)
├── Impl/            # implementations: Open-Meteo clients, provider error handling
├── Models/          # domain records and WMO code mapping
└── wwwroot/         # HTML pages, CSS and JS
WeatherCheckerTests/ # xUnit tests (unit tests and integration tests with WebApplicationFactory)
install/
├── azure/           # PowerShell scripts that create and update the Azure deployment
└── windows/         # scripts that install and uninstall the Windows service
```

## Logging

The application logs with [Serilog](https://serilog.net/), configured in `appsettings.json` under `Serilog:WriteTo`. Everything goes to the console, including one line per HTTP request. Three log files roll daily, keep 31 files and are limited to 10 MB each:

| File | Contents |
|---|---|
| `Logs\Information\weatherchecker-YYYYMMDD.log` | Only the entries "Current weather lookup performed" and "Daily forecast lookup performed", without coordinates or results |
| `Logs\Warning\weatherchecker-YYYYMMDD.log` | Only warnings, e.g. a failed request to Open-Meteo and framework warnings |
| `Logs\Error\weatherchecker-YYYYMMDD.log` | Errors and fatal errors: provider failures returned as 502, unhandled exceptions, startup crashes |

Relative paths are resolved against the application directory (`AppContext.BaseDirectory`). On Azure the app runs in the `Azure` environment, and `appsettings.Azure.json` moves the files to `/home/LogFiles/WeatherChecker/...`, because the application directory may be read-only.

## Running locally

Requires the .NET 10 SDK.

```powershell
dotnet run --project .\WeatherChecker\WeatherChecker.csproj
```

The application URL is printed to the console and defined in `Properties/launchSettings.json`. In the Development environment, the OpenAPI document is available at `/openapi/v1.json`.

HTTP requests are redirected to HTTPS: `http://localhost:5116` leads to `https://localhost:7050`. If the browser does not trust the local certificate, run `dotnet dev-certs https --trust` once. There is no HTTP-only launch profile, which matches the HTTPS Only setting on Azure. Outside Development, HTTPS responses also carry the `Strict-Transport-Security` header (HSTS).

The Open-Meteo API URLs are set in `appsettings.json`: `OpenMeteo:BaseUrl` for the forecast and `OpenMeteo:GeocodingBaseUrl` for the place search.

## Tests

```powershell
dotnet test
```

## Windows service

The application can run in the background as a Windows service. Installing it requires the .NET 10 SDK. Run the scripts from the repository root in a command prompt opened as administrator.

```bat
install\windows\install-service.cmd [install_directory]
```

The install script does the following:

1. Stops and removes the previous installation of the service, if there is one.
2. Publishes the application in the Release configuration to `%ProgramFiles%\WeatherChecker` or to the given directory.
3. Creates a self-signed `CN=WeatherChecker` certificate in the `LocalMachine\My` store, or uses an existing one, and adds it to the trusted certificates in `LocalMachine\Root`.
4. Registers the **WeatherChecker** service with delayed automatic start and restart on failure, then starts it.

The application is then available at **https://localhost:5002**, over HTTPS only. Logs are written to `Logs` in the install directory. To update the application after changing the code, run the install script again.

```bat
install\windows\uninstall-service.cmd
```

The uninstall script removes only the service. The application files, logs and certificate remain on the computer.

## Deploying to Azure

The `install\azure` folder contains PowerShell scripts that deploy the application to Azure App Service (Linux, .NET 10). Run them from the repository root in Windows PowerShell 5.1 or PowerShell 7.

### Prerequisites

- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli-windows): `winget install --id Microsoft.AzureCLI`
- .NET 10 SDK
- `tar.exe`, which ships with Windows 10 1803 and later. The scripts use it to build the ZIP package because PowerShell's `Compress-Archive` writes `\` in paths, which Azure (Kudu) rejects.

### Signing in

You do not need to run `az login` yourself. Both scripts check first whether the Azure CLI already holds a valid sign-in. If there is none, or if it has expired, or if Azure requires MFA again (error `AADSTS50076`), the script runs `az login` and opens a browser window where you complete the sign-in. It reuses the tenant you signed in to last, so MFA is requested for the right directory. To pick a tenant explicitly, pass `-TenantId <tenant-id>` to either script.

If script execution is blocked, allow it for the current session only:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
```

### First deployment (creating the application)

```powershell
.\install\azure\New-WeatherCheckerAzure.ps1 -AppName weatherchecker-<unique-suffix>
```

The script creates the resource group, the App Service plan and the web app, enforces HTTPS, then builds the application and deploys it. It is safe to run again: resources that already exist are reused. The app name becomes part of the `<app-name>.azurewebsites.net` address. It must be globally unique and use only lowercase letters, digits and hyphens (2–60 characters).

| Parameter | Default | Description |
|---|---|---|
| `-AppName` | `weatherchecker-20261208` | Web app name |
| `-ResourceGroup` | `rg-weatherchecker` | Resource group |
| `-Location` | `swedencentral` | Azure region. Some regions do not accept new free (F1) plans; if that happens, try another one. |
| `-PlanName` | `plan-weatherchecker` | App Service plan |
| `-Sku` | `F1` | Plan pricing tier (`F1` is free) |
| `-TenantId` | last used tenant | Microsoft Entra tenant to sign in to |

### Updating the application

After changing the code, deploy the current working tree to the existing app:

```powershell
.\install\azure\Update-WeatherCheckerAzure.ps1
```

For an app with a different name, resource group or tenant, pass `-AppName`, `-ResourceGroup` or `-TenantId`. After signing in, the script runs `dotnet publish` in Release mode and packs the output with `tar.exe`. If the app is stopped, the script starts it. It sets the app settings `ASPNETCORE_ENVIRONMENT=Azure` and `TZ=Europe/Warsaw`, then deploys the package with `az webapp deploy` and checks that `/weather/current` responds. On the free F1 tier, the first request after a deployment can take a minute. After a deployment, refresh the page with Ctrl+F5 so the browser does not serve cached JS and CSS.

## License

The project is released under the license described in the [LICENSE](LICENSE) file.
