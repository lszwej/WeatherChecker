import { changeLanguage, currentLanguage, onLanguageChange } from "./i18n.js";

const menu = document.getElementById("language-menu");
const trigger = menu.querySelector("summary");
const currentFlag = trigger.querySelector("img");
const options = [...menu.querySelectorAll("[data-language]")];

const close = () => {
    menu.open = false;
};

const syncSelection = () => options.forEach((option) => {
    const isSelected = option.dataset.language === currentLanguage();
    option.setAttribute("aria-pressed", String(isSelected));
    if (isSelected) currentFlag.src = option.querySelector("img").src;
});

options.forEach((option) => option.addEventListener("click", () => {
    changeLanguage(option.dataset.language);
    close();
    trigger.focus();
}));

document.addEventListener("click", (event) => {
    if (!menu.contains(event.target)) close();
});

menu.addEventListener("focusout", ({ relatedTarget }) => {
    if (relatedTarget && !menu.contains(relatedTarget)) close();
});

menu.addEventListener("keydown", (event) => {
    if (event.key !== "Escape" || !menu.open) return;
    close();
    trigger.focus();
});

onLanguageChange(syncSelection);
syncSelection();
