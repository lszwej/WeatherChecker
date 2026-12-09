# WeatherChecker

Aplikacja internetowa w .NET 10, która podaje aktualną pogodę i prognozę dzienną dla współrzędnych geograficznych. Dane pochodzą z darmowego API [Open-Meteo](https://open-meteo.com/), a opisy warunków pogodowych są po polsku.

**Wersja działająca w Azure:** https://weatherchecker-20261208.azurewebsites.net

## Jak działa

1. Użytkownik wpisuje w formularzu szerokość i długość geograficzną. Domyślnie są to 50.03 i 19.56. Formularz można też pominąć i wywołać API bezpośrednio.
2. Endpoint sprawdza współrzędne: szerokość musi mieścić się w zakresie od -90 do 90, a długość od -180 do 180. Przy błędnych danych zwraca `400` ze szczegółami w formacie `ValidationProblem`.
3. `OpenMeteoWeatherService` pobiera dane z Open-Meteo. Przy chwilowych błędach dostawcy zapytanie jest ponawiane (`AddStandardResilienceHandler`).
4. Kod pogody WMO zwrócony przez Open-Meteo jest zamieniany na polski opis, np. `73` → „Umiarkowane opady śniegu”.
5. Wynik wraca jako JSON, a formularz wyświetla go na stronie. Jeśli Open-Meteo nie odpowiada, aplikacja zwraca `502 Bad Gateway` w formacie `ProblemDetails`.

## Interfejs

### Strona WWW

Pod adresem głównym (`/`) jest formularz „Sprawdzanie pogody dla lokalizacji”. Przycisk **Sprawdź pogodę** pobiera aktualne warunki, a **Wyczyść** czyści formularz.

### API

| Metoda | Ścieżka | Parametry | Opis |
|---|---|---|---|
| GET | `/weather/current` | `latitude`, `longitude` | Aktualna pogoda |
| GET | `/weather/forecast` | `latitude`, `longitude`, `days` (1–16, domyślnie 7) | Prognoza dzienna |

Przykład:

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

Prognoza (`/weather/forecast`) zwraca dla każdego dnia: datę, temperaturę minimalną i maksymalną, sumę opadów, maksymalną prędkość wiatru i opis warunków.

## Struktura projektu

```
WeatherChecker/
├── Configuration/   # opcje Open-Meteo i rejestracja usług w DI
├── Endpoints/       # endpointy minimal API (/weather/...)
├── Inter/           # interfejsy (IWeatherService)
├── Impl/            # implementacje: klient Open-Meteo, obsługa błędów dostawcy
├── Models/          # rekordy domenowe i mapowanie kodów WMO
└── wwwroot/         # formularz HTML, CSS i JS
WeatherCheckerTests/ # testy xUnit (jednostkowe i integracyjne z WebApplicationFactory)
```

## Uruchomienie lokalne

Wymagany jest .NET 10 SDK.

```powershell
dotnet run --project .\WeatherChecker\WeatherChecker.csproj
```

Adres aplikacji jest wypisywany w konsoli i zdefiniowany w `Properties/launchSettings.json`. W środowisku Development opis OpenAPI jest dostępny pod `/openapi/v1.json`.

Adres API Open-Meteo jest ustawiony w `appsettings.json` w sekcji `OpenMeteo:BaseUrl`.

## Testy

```powershell
dotnet test
```

## Licencja

Projekt jest udostępniony na licencji opisanej w pliku [LICENSE](LICENSE).
