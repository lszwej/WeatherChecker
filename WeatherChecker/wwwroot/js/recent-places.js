import { onLanguageChange, translate } from "./i18n.js";
import { describePlace, formatCoordinates } from "./place-text.js";

const removeButtonClass = "recent-place-remove";

export const createRecentPlaces = ({ history, onSelect, focusWhenEmpty }) => {
    const section = document.getElementById("recent-places");
    const list = document.getElementById("recent-places-list");
    const clearHistoryButton = document.getElementById("clear-history-button");

    const renderSelectButton = (place) => {
        const button = document.createElement("button");
        const coordinates = formatCoordinates(place.coordinates);
        button.type = "button";
        button.className = "choice";
        button.append(place.name || coordinates);
        if (place.name) {
            const details = document.createElement("small");
            details.textContent = [place.region, place.country].filter(Boolean).join(", ") || coordinates;
            button.append(details);
        }
        button.addEventListener("click", () => onSelect(place));
        return button;
    };

    const renderRemoveButton = (place, position) => {
        const button = document.createElement("button");
        const label = translate("recent.remove", { location: describePlace(place) });
        button.type = "button";
        button.className = removeButtonClass;
        button.textContent = "×";
        button.title = label;
        button.setAttribute("aria-label", label);
        button.addEventListener("click", () => {
            history.forgetPlace(place);
            refresh();
            focusRemoveButtonNear(position);
        });
        return button;
    };

    const renderPlace = (place, position) => {
        const item = document.createElement("li");
        item.append(renderSelectButton(place), renderRemoveButton(place, position));
        return item;
    };

    const focusRemoveButtonNear = (position) => {
        const removeButtons = [...list.querySelectorAll(`.${removeButtonClass}`)];
        (removeButtons[position] ?? removeButtons.at(-1) ?? focusWhenEmpty).focus();
    };

    const refresh = () => {
        const places = history.read();
        list.replaceChildren(...places.map(renderPlace));
        section.hidden = places.length === 0;
    };

    clearHistoryButton.addEventListener("click", () => {
        history.forgetAll();
        refresh();
        focusWhenEmpty.focus();
    });

    const remember = (place) => {
        history.remember(place);
        refresh();
    };

    const rename = (coordinates, name) => {
        history.rename(coordinates, name);
        refresh();
    };

    onLanguageChange(refresh);
    refresh();

    return { remember, rename, mostRecent: () => history.read().at(0) ?? null };
};
