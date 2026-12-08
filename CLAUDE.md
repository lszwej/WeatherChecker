# WeatherChecker

ASP.NET Core Web API (.NET 10). Solucja: `WeatherChecker.slnx`, projekt: `WeatherChecker/WeatherChecker.csproj`.
Testy (xUnit): `WeatherCheckerTests/WeatherCheckerTests.csproj`, uruchamiane przez `dotnet test` w katalogu solucji.
Atrapy testowe (stuby, fake'i) implementujące interfejsy trafiają do `WeatherCheckerTests/Impl/`.

## Konwencje

- Kod nowoczesny, produkcyjny i modułowy.
- Samodokumentujące się nazwy zamiast komentarzy.
- Obsługa błędów i przypadków brzegowych (edge case'ów).
- Podejście deklaratywne.
- Przy zmianach pokazywać tylko zmienione fragmenty kodu.

## Struktura folderów

- `WeatherChecker/Inter/` – interfejsy.
- `WeatherChecker/Impl/` – implementacje interfejsów.
- `WeatherChecker/Models/` – modele domenowe i wyjątki.
- `WeatherChecker/Configuration/` – klasy opcji i rejestracja usług w DI.
- `WeatherChecker/Endpoints/` – mapowanie endpointów minimal API.
