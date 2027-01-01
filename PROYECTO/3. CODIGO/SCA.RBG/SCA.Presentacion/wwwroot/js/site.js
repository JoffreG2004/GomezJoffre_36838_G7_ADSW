// Ayudas comunes de las pantallas.

// En el celular cada fila de una tabla se ve como una tarjeta: cada celda lleva el nombre de su columna.
document.querySelectorAll("table").forEach(tabla => {
    const titulos = [...tabla.querySelectorAll("thead th")].map(t => t.textContent.trim());
    tabla.querySelectorAll("tbody tr").forEach(fila => [...fila.children].forEach((celda, i) => { if (titulos[i]) celda.dataset.titulo = titulos[i]; }));
});

// data-paginas="10": una lista larga se ve de 10 en 10, para no recorrer toda la página.
document.querySelectorAll("[data-paginas]").forEach(lista => {
    const porPagina = +lista.dataset.paginas, filas = [...lista.children], total = Math.ceil(filas.length / porPagina);
    if (total < 2) return;
    const barra = document.createElement("nav"), texto = document.createElement("span");
    barra.className = "paginas"; barra.setAttribute("aria-label", "Páginas de la lista"); texto.setAttribute("role", "status");
    let pagina = 0;
    const [antes, despues] = [["Anterior", -1], ["Siguiente", 1]].map(([nombre, paso]) => {
        const b = document.createElement("button");
        b.type = "button"; b.className = "sec mini"; b.textContent = nombre;
        b.addEventListener("click", () => { pagina += paso; mostrar(); (lista.closest("table") ?? lista).scrollIntoView({ block: "nearest" }); });
        return b;
    });
    const mostrar = () => {
        const desde = pagina * porPagina;
        filas.forEach((f, i) => f.hidden = i < desde || i >= desde + porPagina);
        texto.textContent = `${desde + 1} a ${Math.min(desde + porPagina, filas.length)} de ${filas.length}`;
        antes.disabled = pagina === 0; despues.disabled = pagina === total - 1;
    };
    barra.append(antes, texto, despues);
    (lista.closest("table") ?? lista).after(barra);
    mostrar();
});

// Un formulario enviado no se puede enviar dos veces (salvo las descargas, que no cambian de página).
document.querySelectorAll("form[method=post]:not([data-descarga])").forEach(f =>
    f.addEventListener("submit", () => setTimeout(() => f.querySelectorAll("button").forEach(b => b.disabled = true))));

// data-ver="campo=valor1|valor2": el bloque solo se muestra y se envía cuando ese campo tiene uno de esos valores.
function actualizarBloques() {
    document.querySelectorAll("[data-ver]").forEach(bloque => {
        const [campo, valores] = bloque.dataset.ver.split("=");
        const control = bloque.closest("form").elements[campo];
        bloque.hidden = !valores.split("|").includes(control.value);
        bloque.querySelectorAll("input,select,textarea").forEach(c => c.disabled = bloque.hidden);
    });
}
document.addEventListener("change", actualizarBloques);
actualizarBloques();

// Al cerrar la sesión se borran del dispositivo los datos guardados para marcar sin conexión (la cola pendiente se conserva).
document.querySelector("form[action='/Acceso/Salir']")?.addEventListener("submit", () => {
    const p = indexedDB.open("sca-rbg");
    p.onupgradeneeded = () => p.transaction.abort();          // en este dispositivo nunca se marcó: no se crea un almacén vacío
    p.onsuccess = () => { if (p.result.objectStoreNames.contains("datos")) p.result.transaction("datos", "readwrite").objectStore("datos").clear(); };
});
