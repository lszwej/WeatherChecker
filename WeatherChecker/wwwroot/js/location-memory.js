const maxRememberedPlaces = 5;

const readStored = (key) => {
    try {
        return JSON.parse(localStorage.getItem(key));
    } catch {
        return null;
    }
};

const store = (key, value) => {
    try {
        localStorage.setItem(key, JSON.stringify(value));
    } catch {
        return;
    }
};

const forget = (key) => {
    try {
        localStorage.removeItem(key);
    } catch {
        return;
    }
};

const isWithin = (value, limit) => Number.isFinite(value) && Math.abs(value) <= limit;

const areCoordinates = (value) => isWithin(value?.latitude, 90) && isWithin(value?.longitude, 180);

const isOptionalText = (value) => (value ?? null) === null || typeof value === "string";

const isPlace = (value) =>
    areCoordinates(value?.coordinates) && [value.name, value.region, value.country].every(isOptionalText);

const isAt = (coordinates) => (place) =>
    place.coordinates.latitude === coordinates.latitude && place.coordinates.longitude === coordinates.longitude;

const createPlaceHistory = (storageKey) => {
    const read = () => {
        const storedPlaces = readStored(storageKey);
        return Array.isArray(storedPlaces) ? storedPlaces.filter(isPlace).slice(0, maxRememberedPlaces) : [];
    };

    const save = (places) => store(storageKey, places.slice(0, maxRememberedPlaces));

    const remember = ({ name, region, country, coordinates }) => {
        const places = read();
        const isSamePlace = isAt(coordinates);
        const knownName = places.find(isSamePlace)?.name;
        save([
            { name: name ?? knownName ?? null, region, country, coordinates },
            ...places.filter((place) => !isSamePlace(place)),
        ]);
    };

    const rename = (coordinates, name) => {
        const isRenamedPlace = isAt(coordinates);
        save(read().map((place) => isRenamedPlace(place) ? { ...place, name } : place));
    };

    const forgetPlace = ({ coordinates }) => {
        const isForgottenPlace = isAt(coordinates);
        save(read().filter((place) => !isForgottenPlace(place)));
    };

    return Object.freeze({ read, remember, rename, forgetPlace, forgetAll: () => forget(storageKey) });
};

export const locationHistory = createPlaceHistory("weather-checker-recent-places");

export const coordinatesHistory = createPlaceHistory("weather-checker-recent-coordinates");
