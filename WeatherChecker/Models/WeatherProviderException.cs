namespace WeatherChecker.Models;

public sealed class WeatherProviderException(string message, Exception? innerException = null)
    : Exception(message, innerException);
