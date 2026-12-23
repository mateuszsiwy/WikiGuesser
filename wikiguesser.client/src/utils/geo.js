const rad = (degrees) => degrees * Math.PI / 180;

export function distanceKm(a, b) {
    const h = Math.sin(rad(b.lat - a.lat) / 2) ** 2 +
        Math.cos(rad(a.lat)) * Math.cos(rad(b.lat)) * Math.sin(rad(b.lng - a.lng) / 2) ** 2;
    return 6371 * 2 * Math.asin(Math.min(1, Math.sqrt(h)));
}

// Keep in sync with GameSessionService.Score on the server
export const pointsFor = (distance) => Math.max(0, Math.round(10000 - distance * 5));

export const formatNumber = (value) => Math.round(value).toLocaleString('en-US');

export const formatDistance = (km) => km < 1 ? 'less than 1 km' : `${formatNumber(km)} km`;

export const toLatLng = (location) => location && {
    lat: Number(location.latitude),
    lng: Number(location.longitude),
    countryName: location.countryName
};
