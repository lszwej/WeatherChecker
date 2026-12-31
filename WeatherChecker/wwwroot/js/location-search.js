import { fetchJson } from "./api-client.js";
import { fetchDeviceCoordinates } from "./device-location.js";
import { fetchDevicePlaceName } from "./device-place.js";
import { currentLanguage, LocalizedError, onLanguageChange, setErrorText, setPlainText, setTranslatedText } from "./i18n.js";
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
let pendingDeviceLocation = null;
let pendingPlaceLookup = null;
let displayedDeviceCoordinates = null;

const setBusy = (isBusy, busyLabelKey) => {
    searchButton.disabled = isBusy;
    setTranslatedText(searchButton, isBusy ? busyLabelKey : "action.search");
};

const weatherLookup = createWeatherLookup({
    onLoadingChange: (isLoading) => setBusy(isLoading, "action.loading"),
});

const describeLocation = ({ name, region, country }) => [name, region, country].filter(Boolean).join(", ");

const formatCoordinates = ({ latitude, longitude }) => `${latitude.toFixed(4)}, ${longitude.toFixed(4)}`;

const formatDeviceCoordinates = ({ latitude, longitude }) => `${latitude}, ${longitude}`;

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
    button.append(describeLocation(location), coordinates);
    button.addEventListener("click", () => selectLocation(location));
    item.append(button);
    return item;
};

const showMatches = (matches) => {
    matchesList.replaceChildren(...matches.map(renderMatch));
    matchesList.hidden = matches.length === 0;
};

const cancelDeviceLocation = () => {
    if (!pendingDeviceLocation) return;
    pendingDeviceLocation.abort();
    pendingDeviceLocation = null;
    setPlainText(statusElement, "");
};

const forgetDevicePlace = () => {
    pendingPlaceLookup?.abort();
    pendingPlaceLookup = null;
    displayedDeviceCoordinates = null;
};

const resetSearch = () => {
    cancelDeviceLocation();
    forgetDevicePlace();
    pendingSearch?.abort();
    pendingSearch = null;
    weatherLookup.reset();
    clearError();
    showMatches([]);
    setPlainText(statusElement, "");
};

const selectLocation = (location) => {
    resetSearch();
    setTranslatedText(statusElement, "location.selected", { location: describeLocation(location) });
    nameInput.focus();
    weatherLookup.show(location.coordinates);
};

const showDevicePlace = async (coordinates) => {
    pendingPlaceLookup?.abort();
    const lookup = new AbortController();
    pendingPlaceLookup = lookup;

    const place = await fetchDevicePlaceName(coordinates, lookup.signal).catch(() => null);
    if (!place || lookup.signal.aborted) return;
    setTranslatedText(statusElement, "device.locatedIn", { place, coordinates: formatDeviceCoordinates(coordinates) });
};

const showDeviceWeather = async () => {
    const deviceLocation = new AbortController();
    pendingDeviceLocation = deviceLocation;
    setTranslatedText(statusElement, "device.locating");

    try {
        const coordinates = await fetchDeviceCoordinates();
        if (deviceLocation.signal.aborted) return;
        setTranslatedText(statusElement, "device.located", { coordinates: formatDeviceCoordinates(coordinates) });
        displayedDeviceCoordinates = coordinates;
        showDevicePlace(coordinates);
        weatherLookup.show(coordinates);
    } catch (error) {
        if (!deviceLocation.signal.aborted) setErrorText(statusElement, error);
    } finally {
        if (pendingDeviceLocation === deviceLocation) pendingDeviceLocation = null;
    }
};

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
    showDeviceWeather();
});

nameInput.addEventListener("input", () => {
    cancelDeviceLocation();
    clearError();
});

onLanguageChange(() => {
    if (displayedDeviceCoordinates) showDevicePlace(displayedDeviceCoordinates);
});
