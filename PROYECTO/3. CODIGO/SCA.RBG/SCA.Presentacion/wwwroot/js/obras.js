// Pantalla de obras: dibuja la jornada en una línea de 24 horas y permite agregar o quitar horarios.
"use strict";
const minutos = hora => { const [h, m] = (hora || "").split(":").map(Number); return h * 60 + m; };

// El trabajo va en rojo y el descanso en claro. Si un tramo pasa la medianoche se parte en dos.
function dibujarTurno(turno, horas) {
    const [inicio, salida, regreso, fin] = horas.map(minutos), tramos = [[inicio, salida, "trabajo"], [salida, regreso, "descanso"], [regreso, fin, "trabajo"]];
    turno.replaceChildren();
    if ([inicio, salida, regreso, fin].some(Number.isNaN)) { turno.hidden = true; return; }
    turno.hidden = false;
    const poner = (desde, hasta, clase) => {
        const tramo = document.createElement("i");
        tramo.className = clase;
        tramo.style.left = desde / 14.4 + "%";
        tramo.style.width = (hasta - desde) / 14.4 + "%";
        turno.append(tramo);
    };
    tramos.forEach(([desde, hasta, clase]) => hasta >= desde ? poner(desde, hasta, clase) : (poner(desde, 1440, clase), poner(0, hasta, clase)));
    [0, 6, 12, 18, 24].forEach(h => {
        const marca = document.createElement("span");
        marca.textContent = h + " h";
        marca.style.left = h / .24 + "%";
        turno.append(marca);
    });
    turno.setAttribute("aria-hidden", "true");
}
const dibujarTodos = zona => zona.querySelectorAll(".turno").forEach(t => dibujarTurno(t, t.dataset.horas.split(",")));
dibujarTodos(document);

document.addEventListener("input", e => {
    if (e.target.id === "radio") document.querySelector("[data-radio]").textContent = e.target.value || "0";
    if (e.target.type !== "time") return;
    const campos = e.target.closest(".campos");
    dibujarTurno(campos.parentElement.querySelector(":scope > .turno"), [...campos.querySelectorAll("input")].map(c => c.value));
});

// Cada horario va en la siguiente posición de la lista; al quitar uno, los que siguen se recorren
const zona = document.getElementById("nuevos");
document.getElementById("agregarHorario")?.addEventListener("click", () => {
    const i = +zona.dataset.siguiente;
    zona.insertAdjacentHTML("beforeend", document.getElementById("plantillaHorario").innerHTML.replaceAll("__i__", i));
    zona.dataset.siguiente = i + 1;
    dibujarTodos(zona.lastElementChild);
    zona.lastElementChild.scrollIntoView({ block: "nearest", behavior: "smooth" });
});
zona?.addEventListener("click", e => {
    const boton = e.target.closest(".quitar");
    if (!boton) return;
    const bloques = [...zona.children], quitado = boton.closest("fieldset"), posicion = bloques.indexOf(quitado);
    bloques.slice(posicion + 1).forEach(b => b.querySelectorAll("[name]").forEach(c => c.name = c.name.replace(/\[(\d+)\]/, (_, n) => `[${n - 1}]`)));
    quitado.remove();
    zona.dataset.siguiente--;
});
