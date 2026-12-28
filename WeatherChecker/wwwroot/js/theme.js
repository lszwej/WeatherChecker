(() => {
    const themeStorageKey = "weather-checker-theme";
    const supportedThemes = Object.freeze(["light", "dark"]);
    const darkSchemeQuery = window.matchMedia("(prefers-color-scheme: dark)");
    const root = document.documentElement;

    const readStoredTheme = () => {
        try {
            const storedTheme = localStorage.getItem(themeStorageKey);
            return supportedThemes.includes(storedTheme) ? storedTheme : null;
        } catch {
            return null;
        }
    };

    const storeTheme = (theme) => {
        try {
            localStorage.setItem(themeStorageKey, theme);
        } catch {
            return;
        }
    };

    const systemTheme = () => (darkSchemeQuery.matches ? "dark" : "light");
    const currentTheme = () => root.dataset.theme;
    const oppositeOf = (theme) => (theme === "dark" ? "light" : "dark");

    const toggleLabelOf = ({ dataset }) =>
        currentTheme() === "dark" ? dataset.lightLabel : dataset.darkLabel;

    const syncToggleButton = () => {
        const toggleButton = document.getElementById("theme-toggle");
        if (!toggleButton) return;
        toggleButton.setAttribute("aria-pressed", String(currentTheme() === "dark"));
        const label = toggleLabelOf(toggleButton);
        if (!label) return;
        toggleButton.setAttribute("aria-label", label);
        toggleButton.title = label;
    };

    const applyTheme = (theme) => {
        root.dataset.theme = theme;
        syncToggleButton();
    };

    applyTheme(readStoredTheme() ?? systemTheme());

    darkSchemeQuery.addEventListener("change", () => {
        if (readStoredTheme() === null) applyTheme(systemTheme());
    });

    document.addEventListener("weather-checker:language-change", syncToggleButton);

    document.addEventListener("DOMContentLoaded", () => {
        syncToggleButton();
        document.getElementById("theme-toggle")?.addEventListener("click", () => {
            const nextTheme = oppositeOf(currentTheme());
            storeTheme(nextTheme);
            applyTheme(nextTheme);
        });
    });
})();
