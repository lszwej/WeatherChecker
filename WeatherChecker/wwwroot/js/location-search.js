import { fetchJson } from "./api-client.js";
import { createWeatherLookup } from "./weather-lookup.js";

const locationsEndpoint = "/locations";
const minNameLength = 2;

const form = document.getElementById("location-form");
const nameInput = form.elements["location-name"];
const searchButton = document.getElementById("location-search-button");
const clearButton = document.getElementById("clear-button");
const errorElement = document.getElementById("location-name-error");
const statusElement = document.getElementById("location-status");
const matchesList = document.getElementById("location-matches");

let pendingSearch = null;

const setBusy = (isBusy, busyLabel) => {
    searchButton.disabled = isBusy;
    searchButton.textContent = isBusy ? busyLabel : "Szukaj";
};

const weatherLookup = createWeatherLookup({
    onLoadingChange: (isLoading) => setBusy(isLoading, "Pobieranie…"),
});

const describeLocation = ({ name, region, country }) => [name, region, country].filter(Boolean).join(", ");

const formatCoordinates = ({ latitude, longitude }) => `${latitude.toFixed(4)}, ${longitude.toFixed(4)}`;

const showError = (message) => {
    errorElement.textContent = message;
    nameInput.setAttribute("aria-invalid", "true");
};

const clearError = () => {
    errorElement.textContent = "";
    nameInput.removeAttribute("aria-invalid");
};

const renderMatch = (location) => {
    const item = document.createElement("li");
    const button = document.createElement("button");
    const coordinates = document.createElement("small");
    button.type = "button";
    button.className = "choice";
    coordinates.textContent = formatCoordinates(location.coordinates);
    button.append(describeLocation(location), coordinates);
    button.addEventListener("click", () => selectLocation(location));
    item.append(button);
    return item;
};

const showMatches = (matches) => {
    matchesList.replaceChildren(...matches.map(renderMatch));
    matchesList.hidden = matches.length === 0;
};

const resetSearch = () => {
    pendingSearch?.abort();
    pendingSearch = null;
    weatherLookup.reset();
    clearError();
    showMatches([]);
    statusElement.textContent = "";
};

const selectLocation = (location) => {
    resetSearch();
    statusElement.textContent = `Wybrano: ${describeLocation(location)}`;
    nameInput.focus();
    weatherLookup.show(location.coordinates);
};

form.addEventListener("submit", async (event) => {
    event.preventDefault();
    resetSearch();

    const name = nameInput.value.trim();
    if (name.length < minNameLength) {
        showError(`Wpisz co najmniej ${minNameLength} znaki.`);
        return;
    }

    const search = new AbortController();
    pendingSearch = search;
    setBusy(true, "Szukanie…");

    try {
        const matches = await fetchJson(locationsEndpoint, { name }, search.signal);
        showMatches(matches);
        statusElement.textContent = matches.length > 0
            ? "Wybierz miejscowość z listy:"
            : `Nie znaleziono miejscowości „${name}”.`;
    } catch (error) {
        if (error.name !== "AbortError") showError(error.message);
    } finally {
        if (pendingSearch === search) {
            pendingSearch = null;
            setBusy(false);
        }
    }
});

clearButton.addEventListener("click", () => {
    resetSearch();
    nameInput.value = "";
    nameInput.focus();
});

nameInput.addEventListener("input", clearError);
