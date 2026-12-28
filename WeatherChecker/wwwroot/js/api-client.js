import { LocalizedError } from "./i18n.js";

const problemErrorFrom = async (response) => {
    const problem = await response.json().catch(() => null);
    const validationMessages = Object.values(problem?.errors ?? {}).flat();
    const message = validationMessages.join(" ") || problem?.detail || problem?.title;
    return message ? new Error(message) : new LocalizedError("error.server", { status: response.status });
};

export const fetchJson = async (path, parameters, signal) => {
    const response = await fetch(`${path}?${new URLSearchParams(parameters)}`, {
        headers: { Accept: "application/json" },
        signal,
    }).catch((error) => {
        throw error.name === "AbortError" ? error : new LocalizedError("error.connection");
    });
    if (!response.ok) throw await problemErrorFrom(response);
    return response.json();
};
