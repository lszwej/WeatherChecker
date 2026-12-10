const currentWeatherEndpoint = "/weather/current";
const clearedCoordinates = Object.freeze({ latitude: "0.0", longitude: "0.0" });

const form = document.getElementById("weather-form");
const submitButton = document.getElementById("submit-button");
const clearButton = document.getElementById("clear-button");
const cityExamplesList = form.querySelector(".city-examples");
const resultSection = document.getElementById("result");
const coordinateInputs = [form.elements.latitude, form.elements.longitude];

let pendingRequest = null;

const validationMessageFor = (input) => {
    const { validity, min, max } = input;
    if (validity.valueMissing) return "Pole jest wymagane.";
    if (validity.badInput) return "Wpisz poprawną liczbę.";
    if (validity.rangeUnderflow || validity.rangeOverflow) return `Wartość musi być w zakresie od ${min} do ${max}.`;
    return "";
};

const showFieldError = (input) => {
    const message = validationMessageFor(input);
    document.getElementById(`${input.id}-error`).textContent = message;
    input.setAttribute("aria-invalid", String(message !== ""));
    return message === "";
};

const clearFieldErrors = () => coordinateInputs.forEach((input) => {
    document.getElementById(`${input.id}-error`).textContent = "";
    input.removeAttribute("aria-invalid");
});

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

const showResult = (content, { isFailure = false } = {}) => {
    resultSection.replaceChildren(content);
    resultSection.classList.toggle("failure", isFailure);
    resultSection.hidden = false;
};

const hideResult = () => {
    resultSection.replaceChildren();
    resultSection.classList.remove("failure");
    resultSection.hidden = true;
};

const renderWeather = (weather) => showResult(renderDefinitionList([
    ["Warunki", weather.condition.description],
    ["Temperatura", formatValue(weather.temperatureCelsius, "°C")],
    ["Odczuwalna", formatValue(weather.apparentTemperatureCelsius, "°C")],
    ["Wilgotność", formatValue(weather.relativeHumidityPercent, "%")],
    ["Wiatr", formatValue(weather.windSpeedKmh, "km/h")],
    ["Strefa czasowa", weather.timeZone],
    ["Pomiar", formatObservedAt(weather.observedAt)],
]));

const renderFailure = (message) => {
    const paragraph = document.createElement("p");
    paragraph.textContent = message;
    showResult(paragraph, { isFailure: true });
};

const problemMessageFrom = async (response) => {
    const problem = await response.json().catch(() => null);
    const validationMessages = Object.values(problem?.errors ?? {}).flat();
    return validationMessages.length > 0
        ? validationMessages.join(" ")
        : problem?.detail ?? problem?.title ?? `Błąd serwera (HTTP ${response.status}).`;
};

const fetchCurrentWeather = async ({ latitude, longitude }, signal) => {
    const query = new URLSearchParams({ latitude: String(latitude), longitude: String(longitude) });
    const response = await fetch(`${currentWeatherEndpoint}?${query}`, {
        headers: { Accept: "application/json" },
        signal,
    }).catch((error) => {
        throw error.name === "AbortError" ? error : new Error("Brak połączenia z serwerem.");
    });
    if (!response.ok) throw new Error(await problemMessageFrom(response));
    return response.json();
};

const setLoading = (isLoading) => {
    submitButton.disabled = isLoading;
    submitButton.textContent = isLoading ? "Pobieranie…" : "Sprawdź pogodę";
};

const cancelPendingRequest = () => {
    pendingRequest?.abort();
    pendingRequest = null;
};

form.addEventListener("submit", async (event) => {
    event.preventDefault();

    const allFieldsValid = coordinateInputs.map(showFieldError).every(Boolean);
    if (!allFieldsValid) return;

    cancelPendingRequest();
    const request = new AbortController();
    pendingRequest = request;
    setLoading(true);

    try {
        const coordinates = {
            latitude: form.elements.latitude.valueAsNumber,
            longitude: form.elements.longitude.valueAsNumber,
        };
        renderWeather(await fetchCurrentWeather(coordinates, request.signal));
    } catch (error) {
        if (error.name === "AbortError") return;
        renderFailure(error.message);
    } finally {
        if (pendingRequest === request) {
            pendingRequest = null;
            setLoading(false);
        }
    }
});

const fillCoordinates = ({ latitude, longitude }) => {
    cancelPendingRequest();
    setLoading(false);
    clearFieldErrors();
    hideResult();
    form.elements.latitude.value = latitude;
    form.elements.longitude.value = longitude;
};

clearButton.addEventListener("click", () => fillCoordinates(clearedCoordinates));

cityExamplesList.addEventListener("click", (event) => {
    const cityButton = event.target.closest(".city-example");
    if (!cityButton) return;
    fillCoordinates(cityButton.dataset);
    form.elements.latitude.focus();
});

coordinateInputs.forEach((input) => input.addEventListener("input", () => {
    if (input.hasAttribute("aria-invalid")) showFieldError(input);
}));
