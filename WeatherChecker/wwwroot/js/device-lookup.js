import { fetchDeviceCoordinates } from "./device-location.js";
import { fetchDevicePlaceName } from "./device-place.js";
import { onLanguageChange, setErrorText, setPlainText, setTranslatedText } from "./i18n.js";

const formatDeviceCoordinates = ({ latitude, longitude }) => `${latitude}, ${longitude}`;

export const createDeviceLookup = ({ statusElement, onLocated, onNamed }) => {
    let pendingDetection = null;
    let pendingNaming = null;
    let locatedCoordinates = null;

    const showPlaceName = async (coordinates) => {
        pendingNaming?.abort();
        const naming = new AbortController();
        pendingNaming = naming;

        const place = await fetchDevicePlaceName(coordinates, naming.signal).catch(() => null);
        if (!place || naming.signal.aborted) return;
        setTranslatedText(statusElement, "device.locatedIn", { place, coordinates: formatDeviceCoordinates(coordinates) });
        onNamed(coordinates, place);
    };

    const cancelDetection = () => {
        if (!pendingDetection) return;
        pendingDetection.abort();
        pendingDetection = null;
        setPlainText(statusElement, "");
    };

    const reset = () => {
        cancelDetection();
        pendingNaming?.abort();
        pendingNaming = null;
        locatedCoordinates = null;
        setPlainText(statusElement, "");
    };

    const start = async () => {
        reset();
        const detection = new AbortController();
        pendingDetection = detection;
        setTranslatedText(statusElement, "device.locating");

        try {
            const coordinates = await fetchDeviceCoordinates();
            if (detection.signal.aborted) return;
            setTranslatedText(statusElement, "device.located", { coordinates: formatDeviceCoordinates(coordinates) });
            locatedCoordinates = coordinates;
            onLocated(coordinates);
            showPlaceName(coordinates);
        } catch (error) {
            if (!detection.signal.aborted) setErrorText(statusElement, error);
        } finally {
            if (pendingDetection === detection) pendingDetection = null;
        }
    };

    onLanguageChange(() => {
        if (locatedCoordinates) showPlaceName(locatedCoordinates);
    });

    return { start, reset, cancelDetection };
};
