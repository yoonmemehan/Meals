const API_BASE = "https://localhost:7108/api";

const api = {
    getToken: () => localStorage.getItem("canteen_token"),
    getUser: () => JSON.parse(localStorage.getItem("canteen_user") || "null"),
    setAuth: (token, user) => {
        localStorage.setItem("canteen_token", token);
        localStorage.setItem("canteen_user", JSON.stringify(user));
    },
    clearAuth: () => {
        localStorage.removeItem("canteen_token");
        localStorage.removeItem("canteen_user");
    },
    async request(path, options = {}) {
        const headers = { "Content-Type": "application/json", ...(options.headers || {}) };
        const token = api.getToken();
        if (token) headers["Authorization"] = `Bearer ${token}`;

        const res = await fetch(`${API_BASE}${path}`, { ...options, headers });
        if (res.status === 204) return null;
        const data = await res.json().catch(() => ({}));
        if (!res.ok) throw new Error(data.message || `Request failed (${res.status})`);
        return data;
    }
};
