import { fetchJson } from "./api-client.js";

const currentWeatherEndpoint = "/weather/current";

const formatValue = (value, unit) => (value ?? null) === null ? "brak danych" : `${value} ${unit}`;

const formatObservedAt = (isoDate) => new Date(isoDate).toLocaleString("pl-PL", {
    dateStyle: "medium",
    timeStyle: "short",
});

const renderDefinitionList = (entries) => {
    const list = document.createElement("dl");
    entries.forEach(([term, description]) => {
        const termElement = document.createElement("dt");
        const descriptionElement = document.createElement("dd");
        termElement.textContent = term;
        descriptionElement.textContent = description;
        list.append(termElement, descriptionElement);
    });
    return list;
};

const renderWeather = (weather) => renderDefinitionList([
    ["Warunki", weather.condition.description],
    ["Temperatura", formatValue(weather.temperatureCelsius, "°C")],
    ["Odczuwalna", formatValue(weather.apparentTemperatureCelsius, "°C")],
    ["Wilgotność", formatValue(weather.relativeHumidityPercent, "%")],
    ["Wiatr", formatValue(weather.windSpeedKmh, "km/h")],
    ["Strefa czasowa", weather.timeZone],
    ["Pomiar", formatObservedAt(weather.observedAt)],
]);

const renderFailure = (message) => {
    const paragraph = document.createElement("p");
    paragraph.textContent = message;
    return paragraph;
};

export const createWeatherLookup = ({ onLoadingChange }) => {
    const resultSection = document.getElementById("result");
    let pendingRequest = null;

    const showResult = (content, { isFailure = false } = {}) => {
        resultSection.replaceChildren(content);
        resultSection.classList.toggle("failure", isFailure);
        resultSection.hidden = false;
        resultSection.scrollIntoView({ block: "nearest" });
    };

    const reset = () => {
        pendingRequest?.abort();
        pendingRequest = null;
        onLoadingChange(false);
        resultSection.replaceChildren();
        resultSection.classList.remove("failure");
        resultSection.hidden = true;
    };

    const show = async ({ latitude, longitude }) => {
        pendingRequest?.abort();
        const request = new AbortController();
        pendingRequest = request;
        onLoadingChange(true);

        try {
            showResult(renderWeather(
                await fetchJson(currentWeatherEndpoint, { latitude, longitude }, request.signal)));
        } catch (error) {
            if (error.name !== "AbortError") showResult(renderFailure(error.message), { isFailure: true });
        } finally {
            if (pendingRequest === request) {
                pendingRequest = null;
                onLoadingChange(false);
            }
        }
    };

    return { show, reset };
};
