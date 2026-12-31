import { LocalizedError } from "./i18n.js";

const coordinateDecimalPlaces = 2;
const positionOptions = Object.freeze({
    enableHighAccuracy: false,
    timeout: 10_000,
    maximumAge: 0,
});

const isDeviceLocationSupported = () => window.isSecureContext && "geolocation" in navigator;

const roundToApproximateArea = (degrees) => Number(degrees.toFixed(coordinateDecimalPlaces));

const locationErrorFrom = ({ code }) => new LocalizedError(
    code === GeolocationPositionError.PERMISSION_DENIED ? "device.denied" : "device.unavailable");

export const fetchDeviceCoordinates = () => new Promise((resolve, reject) => {
    if (!isDeviceLocationSupported()) {
        reject(new LocalizedError("device.unsupported"));
        return;
    }

    navigator.geolocation.getCurrentPosition(
        ({ coords }) => resolve({
            latitude: roundToApproximateArea(coords.latitude),
            longitude: roundToApproximateArea(coords.longitude),
        }),
        (error) => reject(locationErrorFrom(error)),
        positionOptions);
});
