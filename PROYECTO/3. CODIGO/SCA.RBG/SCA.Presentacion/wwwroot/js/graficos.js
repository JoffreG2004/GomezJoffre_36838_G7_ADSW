// Al pasar el cursor (o tocar) una barra de los reportes aparece un recuadro con sus horas exactas.
"use strict";
(() => {
    const caja = document.createElement("div");
    caja.className = "dato"; caja.hidden = true; caja.setAttribute("aria-hidden", "true");
    document.body.append(caja);
    const linea = (clase, texto, valor) => {
        const p = document.createElement("p"), marca = document.createElement("i"), b = document.createElement("b");
        marca.className = clase; b.textContent = valor + " h";
        p.append(marca, b, " " + texto);
        return p;
    };
    document.querySelectorAll("[data-dato]").forEach(barra => {
        const mostrar = () => {
            const titulo = document.createElement("span");
            titulo.textContent = barra.dataset.dato;
            caja.replaceChildren(titulo, linea("nomina", "para nómina", barra.dataset.nomina), linea("adicional", "adicionales", barra.dataset.adicionales));
            caja.hidden = false;
            const r = barra.getBoundingClientRect(), ancho = caja.offsetWidth;
            caja.style.left = Math.max(8, Math.min(innerWidth - ancho - 8, r.left + r.width / 2 - ancho / 2)) + "px";
            caja.style.top = Math.max(8, r.top - caja.offsetHeight - 6) + "px";
        };
        barra.addEventListener("pointerenter", mostrar);
        barra.addEventListener("pointerleave", () => caja.hidden = true);
    });
    addEventListener("scroll", () => caja.hidden = true, { passive: true });
})();
