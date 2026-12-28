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
        submitButton.textContent = isLoading ? "Pobieranie…" : "Sprawdź pogodę";
    },
});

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
