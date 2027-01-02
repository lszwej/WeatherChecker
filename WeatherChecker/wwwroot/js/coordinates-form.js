import { createDeviceLookup } from "./device-lookup.js";
import { setPlainText, setTranslatedText } from "./i18n.js";
import { coordinatesHistory } from "./location-memory.js";
import { createRecentPlaces } from "./recent-places.js";
import { createWeatherLookup } from "./weather-lookup.js";

const clearedCoordinates = Object.freeze({ latitude: "", longitude: "" });

const form = document.getElementById("weather-form");
const submitButton = document.getElementById("submit-button");
const clearButton = document.getElementById("clear-button");
const deviceLocationButton = document.getElementById("device-location-button");
const statusElement = document.getElementById("location-status");
const cityExamplesList = form.querySelector(".city-examples");
const coordinateInputs = [form.elements.latitude, form.elements.longitude];

const weatherLookup = createWeatherLookup({
    onLoadingChange: (isLoading) => {
        submitButton.disabled = isLoading;
        setTranslatedText(submitButton, isLoading ? "action.loading" : "action.checkWeather");
    },
});

const validationErrorFor = (input) => {
    const { validity, min, max } = input;
    if (validity.valueMissing) return { key: "validation.required" };
    if (validity.badInput) return { key: "validation.invalidNumber" };
    if (validity.rangeUnderflow || validity.rangeOverflow) return { key: "validation.outOfRange", parameters: { min, max } };
    return null;
};

const showFieldError = (input) => {
    const error = validationErrorFor(input);
    const errorElement = document.getElementById(`${input.id}-error`);
    if (error) setTranslatedText(errorElement, error.key, error.parameters);
    else setPlainText(errorElement, "");
    input.setAttribute("aria-invalid", String(error !== null));
    return error === null;
};

const clearFieldErrors = () => coordinateInputs.forEach((input) => {
    setPlainText(document.getElementById(`${input.id}-error`), "");
    input.removeAttribute("aria-invalid");
});

const fillCoordinates = ({ latitude, longitude }) => {
    weatherLookup.reset();
    clearFieldErrors();
    form.elements.latitude.value = latitude;
    form.elements.longitude.value = longitude;
};

const replaceCoordinates = (coordinates) => {
    deviceLookup.reset();
    fillCoordinates(coordinates);
};

const checkWeather = (coordinates) => {
    recentCoordinates.remember({ coordinates });
    weatherLookup.show(coordinates);
};

const recentCoordinates = createRecentPlaces({
    history: coordinatesHistory,
    onSelect: ({ coordinates }) => {
        replaceCoordinates(coordinates);
        checkWeather(coordinates);
        form.elements.latitude.focus();
    },
    focusWhenEmpty: clearButton,
});

const deviceLookup = createDeviceLookup({
    statusElement,
    onLocated: (coordinates) => {
        fillCoordinates(coordinates);
        checkWeather(coordinates);
    },
    onNamed: recentCoordinates.rename,
});

form.addEventListener("submit", (event) => {
    event.preventDefault();
    deviceLookup.reset();

    const allFieldsValid = coordinateInputs.map(showFieldError).every(Boolean);
    if (!allFieldsValid) return;

    checkWeather({
        latitude: form.elements.latitude.valueAsNumber,
        longitude: form.elements.longitude.valueAsNumber,
    });
});

clearButton.addEventListener("click", () => replaceCoordinates(clearedCoordinates));

deviceLocationButton.addEventListener("click", () => {
    fillCoordinates(clearedCoordinates);
    deviceLookup.start();
});

cityExamplesList.addEventListener("click", (event) => {
    const cityButton = event.target.closest(".city-example");
    if (!cityButton) return;
    replaceCoordinates(cityButton.dataset);
    form.elements.latitude.focus();
});

coordinateInputs.forEach((input) => input.addEventListener("input", () => {
    deviceLookup.cancelDetection();
    if (input.hasAttribute("aria-invalid")) showFieldError(input);
}));

const lastChecked = recentCoordinates.mostRecent();
if (lastChecked) {
    fillCoordinates(lastChecked.coordinates);
    weatherLookup.show(lastChecked.coordinates, { revealResult: false });
}
