const problemMessageFrom = async (response) => {
    const problem = await response.json().catch(() => null);
    const validationMessages = Object.values(problem?.errors ?? {}).flat();
    return validationMessages.length > 0
        ? validationMessages.join(" ")
        : problem?.detail ?? problem?.title ?? `Błąd serwera (HTTP ${response.status}).`;
};

export const fetchJson = async (path, parameters, signal) => {
    const response = await fetch(`${path}?${new URLSearchParams(parameters)}`, {
        headers: { Accept: "application/json" },
        signal,
    }).catch((error) => {
        throw error.name === "AbortError" ? error : new Error("Brak połączenia z serwerem.");
    });
    if (!response.ok) throw new Error(await problemMessageFrom(response));
    return response.json();
};
