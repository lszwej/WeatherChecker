import { fetchJson } from "./api-client.js";
import { currentLanguage, currentLocale } from "./i18n.js";

const reverseGeocodingEndpoint = "https://api.bigdatacloud.net/data/reverse-geocode-client";

const countryNameFrom = (countryCode) =>
    countryCode ? new Intl.DisplayNames([currentLocale()], { type: "region" }).of(countryCode) : null;

export const fetchDevicePlaceName = async ({ latitude, longitude }, signal) => {
    const { city, locality, countryCode } = await fetchJson(
        reverseGeocodingEndpoint, { latitude, longitude, localityLanguage: currentLanguage() }, signal);
    return [city || locality, countryNameFrom(countryCode)].filter(Boolean).join(", ");
};
