import { englishConditionsByWmoCode, translations } from "./translations.js";

const languageStorageKey = "weather-checker-language";
const languageChangeEvent = "weather-checker:language-change";
const defaultLanguage = "pl";
const localesByLanguage = Object.freeze({ pl: "pl-PL", en: "en-GB" });
const root = document.documentElement;

export class LocalizedError extends Error {
    constructor(key, parameters = {}) {
        super(key);
        this.name = "LocalizedError";
        this.key = key;
        this.parameters = parameters;
    }
}

const readStoredLanguage = () => {
    try {
        const storedLanguage = localStorage.getItem(languageStorageKey);
        return Object.hasOwn(translations, storedLanguage) ? storedLanguage : null;
    } catch {
        return null;
    }
};

const storeLanguage = (language) => {
    try {
        localStorage.setItem(languageStorageKey, language);
    } catch {
        return;
    }
};

let activeLanguage = readStoredLanguage() ?? defaultLanguage;

export const currentLanguage = () => activeLanguage;

export const currentLocale = () => localesByLanguage[activeLanguage];

export const translate = (key, parameters = {}) =>
    (translations[activeLanguage][key] ?? translations[defaultLanguage][key] ?? key)
        .replace(/\{(\w+)\}/g, (placeholder, name) => parameters[name] ?? placeholder);

export const describeCondition = ({ code, description }) =>
    activeLanguage === "en" ? englishConditionsByWmoCode[code] ?? "Unknown" : description;

const translateText = (element) => {
    element.textContent = translate(element.dataset.i18n, JSON.parse(element.dataset.i18nParameters ?? "{}"));
};

const translateAttributes = (element) => element.dataset.i18nAttributes
    .split(",")
    .map((entry) => entry.split(":"))
    .forEach(([attribute, key]) => element.setAttribute(attribute, translate(key)));

export const setPlainText = (element, text) => {
    delete element.dataset.i18n;
    delete element.dataset.i18nParameters;
    element.textContent = text;
};

export const setTranslatedText = (element, key, parameters = {}) => {
    element.dataset.i18n = key;
    element.dataset.i18nParameters = JSON.stringify(parameters);
    translateText(element);
};

export const setErrorText = (element, error) =>
    error instanceof LocalizedError
        ? setTranslatedText(element, error.key, error.parameters)
        : setPlainText(element, error.message);

const translatePage = () => {
    root.lang = activeLanguage;
    document.querySelectorAll("[data-i18n]").forEach(translateText);
    document.querySelectorAll("[data-i18n-attributes]").forEach(translateAttributes);
    document.dispatchEvent(new CustomEvent(languageChangeEvent));
};

export const onLanguageChange = (listener) => document.addEventListener(languageChangeEvent, listener);

export const changeLanguage = (language) => {
    if (!Object.hasOwn(translations, language) || language === activeLanguage) return;
    activeLanguage = language;
    storeLanguage(language);
    translatePage();
};

window.addEventListener("pageshow", ({ persisted }) => {
    if (persisted) changeLanguage(readStoredLanguage() ?? activeLanguage);
});

translatePage();
