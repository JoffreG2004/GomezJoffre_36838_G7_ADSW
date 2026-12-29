// Árbol de permisos: «Todo el módulo» marca o quita sus acciones, y el contador de cada módulo se actualiza.
document.querySelectorAll(".modulo").forEach(modulo => {
    const todo = modulo.querySelector("[data-todo]"), cuantos = modulo.querySelector(".cuantos");
    const acciones = [...modulo.querySelectorAll("[name=claves]")];
    if (!todo) return;                                       // solo consulta
    todo.closest("label").hidden = false;
    const contar = () => {
        const n = acciones.filter(a => a.checked).length;
        cuantos.textContent = `${n} de ${acciones.length}`;
        cuantos.classList.toggle("con", n > 0);
        todo.checked = n === acciones.length;
        todo.indeterminate = n > 0 && n < acciones.length;
    };
    todo.addEventListener("change", () => { acciones.forEach(a => a.checked = todo.checked); contar(); });
    acciones.forEach(a => a.addEventListener("change", contar));
    contar();
});
