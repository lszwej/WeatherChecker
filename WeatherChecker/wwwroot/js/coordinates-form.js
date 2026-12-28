import { setPlainText, setTranslatedText } from "./i18n.js";
import { createWeatherLookup } from "./weather-lookup.js";

const clearedCoordinates = Object.freeze({ latitude: "", longitude: "" });

const form = document.getElementById("weather-form");
const submitButton = document.getElementById("submit-button");
const clearButton = document.getElementById("clear-button");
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

form.addEventListener("submit", (event) => {
    event.preventDefault();

    const allFieldsValid = coordinateInputs.map(showFieldError).every(Boolean);
    if (!allFieldsValid) return;

    weatherLookup.show({
        latitude: form.elements.latitude.valueAsNumber,
        longitude: form.elements.longitude.valueAsNumber,
    });
});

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
