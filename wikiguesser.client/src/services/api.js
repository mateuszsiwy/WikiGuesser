const API_URL = import.meta.env.VITE_API_URL;

// Returns parsed JSON; throws an Error whose message can be shown to the user
export async function api(path, body) {
    let response;
    try {
        response = await fetch(`${API_URL}/api/${path}`, body && {
            method: 'POST',
            headers: {'Content-Type': 'application/json'},
            body: JSON.stringify(body)
        });
    } catch {
        throw new Error('Cannot reach the server. Check your connection and try again.');
    }

    const text = await response.text();
    let data = text;
    try {
        data = JSON.parse(text);
    } catch {
        // Some endpoints return plain text
    }
    if (response.ok) return data;

    const errors = data?.errors && Object.values(data.errors).flat();
    throw new Error(errors?.length ? errors.join(' ') : 'Something went wrong on the server. Try again in a moment.');
}

// SignalR wraps messages from the server: "An unexpected error ... HubException: <message>"
export const hubMessage = (error) =>
    error?.message?.split('HubException: ')[1] ?? 'Something went wrong. Try again in a moment.';
