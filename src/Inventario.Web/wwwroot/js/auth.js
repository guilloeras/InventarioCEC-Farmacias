window.inventarioAuth = {
    login: async function (url, nombreUsuario, password) {
        try {
            const response = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ nombreUsuario, password })
            });
            return { ok: response.ok, status: response.status };
        } catch {
            return { ok: false, status: 0 };
        }
    },
    logout: async function (url) {
        try {
            await fetch(url, {
                method: 'POST',
                credentials: 'same-origin'
            });
        } catch {
            // La navegación posterior limpia el estado del circuito.
        }
    }
};
