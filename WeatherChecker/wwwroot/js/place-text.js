export const formatCoordinates = ({ latitude, longitude }) => `${latitude.toFixed(4)}, ${longitude.toFixed(4)}`;

export const describePlace = ({ name, region, country, coordinates }) =>
    [name, region, country].filter(Boolean).join(", ") || formatCoordinates(coordinates);
