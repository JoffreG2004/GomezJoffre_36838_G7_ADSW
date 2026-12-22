// Ayudas comunes de las pantallas.

// En el celular cada fila de una tabla se ve como una tarjeta: cada celda lleva el nombre de su columna.
document.querySelectorAll("table").forEach(tabla => {
    const titulos = [...tabla.querySelectorAll("thead th")].map(t => t.textContent.trim());
    tabla.querySelectorAll("tbody tr").forEach(fila => [...fila.children].forEach((celda, i) => { if (titulos[i]) celda.dataset.titulo = titulos[i]; }));
});

// Un formulario enviado no se puede enviar dos veces (salvo las descargas, que no cambian de página).
document.querySelectorAll("form[method=post]:not([data-descarga])").forEach(f =>
    f.addEventListener("submit", () => setTimeout(() => f.querySelectorAll("button").forEach(b => b.disabled = true))));

// data-ver="campo=valor1|valor2": el bloque solo se muestra y se envía cuando ese campo tiene uno de esos valores.
function actualizarBloques() {
    document.querySelectorAll("[data-ver]").forEach(bloque => {
        const [campo, valores] = bloque.dataset.ver.split("=");
        const control = bloque.closest("form").elements[campo];
        const visible = valores.split("|").includes(control.value);
        bloque.hidden = !visible;
        bloque.querySelectorAll("input,select,textarea").forEach(c => c.disabled = !visible);
    });
}
document.addEventListener("change", actualizarBloques);
actualizarBloques();

// Al cerrar la sesión se borran del dispositivo los datos guardados para marcar sin conexión (la cola pendiente se conserva).
document.querySelector("form[action='/Acceso/Salir']")?.addEventListener("submit", () => {
    const p = indexedDB.open("sca-rbg");
    p.onsuccess = () => { if (p.result.objectStoreNames.contains("datos")) p.result.transaction("datos", "readwrite").objectStore("datos").clear(); };
});
