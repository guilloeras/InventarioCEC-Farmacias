window.invCopyText = async (text) => {
    if (navigator.clipboard?.writeText) {
        try {
            await navigator.clipboard.writeText(text);
            return;
        } catch {
            // El portapapeles moderno requiere foco; se usa el fallback siguiente.
        }
    }

    const area = document.createElement('textarea');
    area.value = text;
    area.style.position = 'fixed';
    area.style.opacity = '0';
    document.body.appendChild(area);
    area.focus({ preventScroll: true });
    area.select();
    const copiado = document.execCommand('copy');
    area.remove();

    if (!copiado) {
        throw new Error('No se pudo copiar la hoja al portapapeles.');
    }
};

window.invDownloadCsv = (fileName, content) => {
    const blob = new Blob(['\uFEFF' + content], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
};

window.invPrint = () => window.print();
