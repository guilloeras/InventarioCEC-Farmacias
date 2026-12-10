// Preferencia de tema local del navegador. El tema de Admin es el valor por
// defecto; si el usuario eligió claro/oscuro aquí, esa elección gana.
window.inventarioTema = {
    clave: 'inventario-tema',

    leer: function () {
        try {
            var valor = localStorage.getItem(this.clave);
            return valor === 'light' || valor === 'dark' ? valor : null;
        } catch (e) {
            return null;
        }
    },

    guardar: function (valor) {
        try {
            if (valor === 'light' || valor === 'dark') {
                localStorage.setItem(this.clave, valor);
            }
        } catch (e) {
            // Modo privado o almacenamiento bloqueado: el cambio sigue vigente en la sesión.
        }
    },

    aplicar: function (temaGlobal) {
        var preferencia = this.leer();
        var efectivo = preferencia || this.resolverGlobal(temaGlobal);
        document.documentElement.setAttribute('data-theme', efectivo);
        document.documentElement.setAttribute('data-bs-theme', efectivo);
        return efectivo;
    },

    resolverGlobal: function (temaGlobal) {
        if (temaGlobal === 'dark' || temaGlobal === 'light') {
            return temaGlobal;
        }

        if (temaGlobal === 'auto' && window.matchMedia &&
            window.matchMedia('(prefers-color-scheme: dark)').matches) {
            return 'dark';
        }

        return 'light';
    }
};
