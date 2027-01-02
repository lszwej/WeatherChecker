import { fetchJson } from "./api-client.js";
import { createDeviceLookup } from "./device-lookup.js";
import { currentLanguage, LocalizedError, setErrorText, setPlainText, setTranslatedText } from "./i18n.js";
import { locationHistory } from "./location-memory.js";
import { describePlace, formatCoordinates } from "./place-text.js";
import { createRecentPlaces } from "./recent-places.js";
import { createWeatherLookup } from "./weather-lookup.js";

const locationsEndpoint = "/locations";
const minNameLength = 2;

const form = document.getElementById("location-form");
const nameInput = form.elements["location-name"];
const searchButton = document.getElementById("location-search-button");
const clearButton = document.getElementById("clear-button");
const deviceLocationButton = document.getElementById("device-location-button");
const errorElement = document.getElementById("location-name-error");
const statusElement = document.getElementById("location-status");
const matchesList = document.getElementById("location-matches");

let pendingSearch = null;

const setBusy = (isBusy, busyLabelKey) => {
    searchButton.disabled = isBusy;
    setTranslatedText(searchButton, isBusy ? busyLabelKey : "action.search");
};

const weatherLookup = createWeatherLookup({
    onLoadingChange: (isLoading) => setBusy(isLoading, "action.loading"),
});

const showError = (error) => {
    setErrorText(errorElement, error);
    nameInput.setAttribute("aria-invalid", "true");
};

const clearError = () => {
    setPlainText(errorElement, "");
    nameInput.removeAttribute("aria-invalid");
};

const renderMatch = (location) => {
    const item = document.createElement("li");
    const button = document.createElement("button");
    const coordinates = document.createElement("small");
    button.type = "button";
    button.className = "choice";
    coordinates.textContent = formatCoordinates(location.coordinates);
    button.append(describePlace(location), coordinates);
    button.addEventListener("click", () => selectLocation(location));
    item.append(button);
    return item;
};

const showMatches = (matches) => {
    matchesList.replaceChildren(...matches.map(renderMatch));
    matchesList.hidden = matches.length === 0;
};

const resetSearch = () => {
    deviceLookup.reset();
    pendingSearch?.abort();
    pendingSearch = null;
    weatherLookup.reset();
    clearError();
    showMatches([]);
};

const showLocation = (location) => {
    resetSearch();
    setTranslatedText(statusElement, "location.selected", { location: describePlace(location) });
    weatherLookup.show(location.coordinates);
};

const selectLocation = (location) => {
    recentPlaces.remember(location);
    showLocation(location);
    nameInput.focus();
};

const recentPlaces = createRecentPlaces({
    history: locationHistory,
    onSelect: selectLocation,
    focusWhenEmpty: clearButton,
});

const deviceLookup = createDeviceLookup({
    statusElement,
    onLocated: (coordinates) => {
        recentPlaces.remember({ coordinates });
        weatherLookup.show(coordinates);
    },
    onNamed: recentPlaces.rename,
});

form.addEventListener("submit", async (event) => {
    event.preventDefault();
    resetSearch();

    const name = nameInput.value.trim();
    if (name.length < minNameLength) {
        showError(new LocalizedError("location.tooShort", { minLength: minNameLength }));
        return;
    }

    const search = new AbortController();
    pendingSearch = search;
    setBusy(true, "action.searching");

    try {
        const matches = await fetchJson(locationsEndpoint, { name, language: currentLanguage() }, search.signal);
        showMatches(matches);
        setTranslatedText(statusElement, matches.length > 0 ? "location.choose" : "location.notFound", { name });
    } catch (error) {
        if (error.name !== "AbortError") showError(error);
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

deviceLocationButton.addEventListener("click", () => {
    resetSearch();
    nameInput.value = "";
    deviceLookup.start();
});

nameInput.addEventListener("input", () => {
    deviceLookup.cancelDetection();
    clearError();
});

const lastPlace = recentPlaces.mostRecent();
if (lastPlace) showLocation(lastPlace);
