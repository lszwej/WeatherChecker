import { currentLocale, describeCondition, onLanguageChange, setErrorText, translate } from "./i18n.js";
import { fetchJson } from "./api-client.js";

const currentWeatherEndpoint = "/weather/current";

const formatValue = (value, unit) => (value ?? null) === null ? translate("weather.noData") : `${value} ${unit}`;

const formatObservedAt = (isoDate) => new Date(isoDate).toLocaleString(currentLocale(), {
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
    [translate("weather.condition"), describeCondition(weather.condition)],
    [translate("weather.temperature"), formatValue(weather.temperatureCelsius, "°C")],
    [translate("weather.apparentTemperature"), formatValue(weather.apparentTemperatureCelsius, "°C")],
    [translate("weather.humidity"), formatValue(weather.relativeHumidityPercent, "%")],
    [translate("weather.wind"), formatValue(weather.windSpeedKmh, "km/h")],
    [translate("weather.timeZone"), weather.timeZone],
    [translate("weather.observedAt"), formatObservedAt(weather.observedAt)],
]);

const renderFailure = (error) => {
    const paragraph = document.createElement("p");
    setErrorText(paragraph, error);
    return paragraph;
};

export const createWeatherLookup = ({ onLoadingChange }) => {
    const resultSection = document.getElementById("result");
    let pendingRequest = null;
    let displayedWeather = null;

    const showResult = (content, { isFailure = false, revealResult }) => {
        resultSection.replaceChildren(content);
        resultSection.classList.toggle("failure", isFailure);
        resultSection.hidden = false;
        if (revealResult) resultSection.scrollIntoView({ block: "nearest" });
    };

    const showWeather = (weather, revealResult) => {
        displayedWeather = weather;
        showResult(renderWeather(weather), { revealResult });
    };

    const showFailure = (error, revealResult) => {
        displayedWeather = null;
        showResult(renderFailure(error), { isFailure: true, revealResult });
    };

    const reset = () => {
        pendingRequest?.abort();
        pendingRequest = null;
        displayedWeather = null;
        onLoadingChange(false);
        resultSection.replaceChildren();
        resultSection.classList.remove("failure");
        resultSection.hidden = true;
    };

    const show = async ({ latitude, longitude }, { revealResult = true } = {}) => {
        pendingRequest?.abort();
        const request = new AbortController();
        pendingRequest = request;
        onLoadingChange(true);

        try {
            showWeather(await fetchJson(currentWeatherEndpoint, { latitude, longitude }, request.signal), revealResult);
        } catch (error) {
            if (error.name !== "AbortError") showFailure(error, revealResult);
        } finally {
            if (pendingRequest === request) {
                pendingRequest = null;
                onLoadingChange(false);
            }
        }
    };

    onLanguageChange(() => {
        if (displayedWeather) resultSection.replaceChildren(renderWeather(displayedWeather));
    });

    return { show, reset };
};
