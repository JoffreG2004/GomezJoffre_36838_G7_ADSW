// Validación en pantalla: impide escribir lo que un campo no admite y explica qué corregir, debajo del campo.
// Es una ayuda: el servidor vuelve a revisar todo con las reglas de SCA.Logica/Validar.cs.
//   data-campo="nombre"  revisa el dato completo (formularios)
//   data-solo="nombre"   solo limita lo que se puede escribir (filtros de búsqueda)
"use strict";
(() => {
    const letras = v => new Set((v.toLowerCase().match(/\p{L}/gu) ?? [])).size;      // letras distintas
    const palabras = "Escribe con palabras, no solo números o signos.";

    // limpia: deja solo lo que se puede escribir · aviso: por qué · falla: qué falta corregir ("" si está bien)
    const sin = patron => v => v.replace(patron, "");
    const REGLAS = {
        nombre: {
            limpia: sin(/[^\p{L}\p{M} '’\-]/gu), aviso: "Aquí solo van letras, sin números ni otros signos.",
            falla: v => /^(?!.*(\p{L})\1{3})\p{L}[\p{L}\p{M}]*([ '’\-]\p{L}[\p{L}\p{M}]*)*['’]?$/u.test(v) ? "" : "Usa solo letras, con un solo espacio, guion o apóstrofe entre palabras."
        },
        cargo: { limpia: sin(/[^\p{L}\p{M}0-9 \-.()]/gu), aviso: "Solo letras, números, espacios, guiones, punto y paréntesis.", falla: v => (v.match(/\p{L}/gu) ?? []).length > 1 ? "" : palabras },
        obra: { limpia: sin(/[^\p{L}\p{M}0-9 .,\-\/()]/gu), aviso: "Solo letras, números, espacios y los signos . , - / ( ).", falla: v => (v.match(/\p{L}/gu) ?? []).length > 1 ? "" : palabras },
        rol: {
            limpia: sin(/[^\p{L}\p{M}0-9 _\-]/gu), aviso: "Solo letras, números, espacios, guiones y guion bajo.",
            falla: v => / {2}/.test(v) ? "Deja un solo espacio entre palabras." : (v.match(/\p{L}/gu) ?? []).length > 1 ? "" : palabras
        },
        texto: { limpia: sin(/[\u0000-\u0008\u000B-\u001F\u007F-\u009F]/g), aviso: "", falla: v => /<\s*\/?\s*[a-z!]/i.test(v) ? "No uses etiquetas ni código." : letras(v) > 1 ? "" : palabras },
        // El código del país se elige aparte (js/campos.js); aquí se revisa el número completo
        telefono: {
            limpia: sin(/[^0-9]/g), maximo: 14, aviso: "Solo números: el código del país se elige a la izquierda.",
            falla: (v, c) => {
                const t = codigoPais(c) + v;
                return !/^\+[1-9][0-9]{7,14}$/.test(t) ? "El número está incompleto: con el código del país lleva entre 8 y 15 dígitos."
                    : t.startsWith("+593") && !/^\+593(9[0-9]{8}|[2-7][0-9]{7})$/.test(t) ? "En Ecuador lleva 9 dígitos si es celular (991234567) u 8 si es fijo (22345678), sin el 0 inicial." : "";
            }
        },
        cedula: { limpia: sin(/[^0-9]/g), maximo: 10, aviso: "La cédula solo lleva números.", falla: v => cedulaValida(v) ? "" : v.length < 10 ? `La cédula tiene 10 dígitos: faltan ${10 - v.length}.` : "El número de cédula no es correcto: revisa los dígitos." },
        documento: { limpia: sin(/[^A-Za-z0-9\-]/g), aviso: "Solo letras, números y guiones, sin espacios.", falla: v => /^[A-Z0-9][A-Z0-9\-]{3,18}[A-Z0-9]$/i.test(v) ? "" : "Escribe entre 5 y 20 letras, números o guiones; no puede empezar ni terminar con guion." },
        correo: {
            limpia: v => { const [local, ...dominio] = v.replace(/[^A-Za-z0-9.!#$%&'*+\/=?^_`{|}~@\-]/g, "").split("@"); return dominio.length ? local + "@" + dominio.join("") : local; }, aviso: "El correo va sin espacios ni tildes y con una sola @.",
            falla: v => /^(?!\.)(?!.*\.\.)(?!.*\.@)[a-z0-9.!#$%&'*+\/=?^_`{|}~\-]{1,64}@([a-z0-9]([a-z0-9\-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$/i.test(v) ? "" : "Escribe un correo completo, con @ y dominio (ejemplo: nombre@rbg.com)."
        },
        clave: {
            limpia: sin(/\s/g), aviso: "La contraseña no lleva espacios.",
            falla: v => {
                const faltan = [[v.length >= 8, "8 caracteres"], [/\p{Lu}/u.test(v), "una mayúscula"], [/\p{Ll}/u.test(v), "una minúscula"], [/\p{Nd}/u.test(v), "un número"]].filter(x => !x[0]).map(x => x[1]);
                return faltan.length ? "Le falta: " + faltan.join(", ") + "." : "";
            }
        }
    };

    // Cédula ecuatoriana: provincia, tercer dígito y dígito verificador (módulo 10)
    function cedulaValida(c) {
        const provincia = +c.slice(0, 2);
        if (!/^[0-9]{10}$/.test(c) || !(provincia >= 1 && provincia <= 24 || provincia === 30) || c[2] > "5") return false;
        const suma = [...c.slice(0, 9)].reduce((s, d, i) => { const p = d * (i % 2 ? 1 : 2); return s + (p > 9 ? p - 9 : p); }, 0);
        return (10 - suma % 10) % 10 === +c[9];
    }

    const hermano = (c, nombre) => c.form?.elements[nombre];
    // El número de documento se revisa según el tipo elegido en el mismo formulario
    const regla = c => {
        const r = c.dataset.campo ?? c.dataset.solo;
        return REGLAS[r === "documento" && hermano(c, "d.TipoDocumento")?.value.startsWith("Cédula") ? "cedula" : r];
    };
    const etiqueta = c => (c.labels?.[0]?.textContent ?? "Este dato").replace(/\(.*?\)|:.*/g, "").trim();
    const editable = c => c?.matches?.("input:not([type=hidden]):not([type=checkbox]),select,textarea");
    const decimales = c => (c.step.split(".")[1] ?? "").length;

    // ---------------- No dejar escribir ----------------
    document.addEventListener("beforeinput", e => {
        const c = e.target, r = editable(c) && regla(c);
        if (e.data == null || e.isComposing) return;
        if (c.type === "number") {
            const permitido = new RegExp("^[0-9" + (decimales(c) ? ".," : "") + (+c.min < 0 ? "\\-" : "") + "]+$");
            if (!permitido.test(e.data)) { e.preventDefault(); avisar(c, decimales(c) ? "Aquí solo van números." : "Aquí solo van números enteros."); }
        } else if (r && e.data.length === 1) {
            const inicio = c.selectionStart ?? c.value.length, nuevo = c.value.slice(0, inicio) + e.data + c.value.slice(c.selectionEnd ?? inicio);
            if (r.limpia(nuevo).length < nuevo.length) { e.preventDefault(); avisar(c, r.aviso); }
            else if (nuevo.length > (r.maximo ?? Infinity)) e.preventDefault();
        }
    });
    // Lo que se pega, se dicta o se autocompleta también se limpia. Devuelve true si se quitó algo
    function limpiar(c) {
        const r = regla(c), escrito = c.value;
        if (c.type === "number" && escrito.split(".")[1]?.length > decimales(c)) {
            c.value = escrito.slice(0, escrito.indexOf(".") + decimales(c) + 1);
            avisar(c, `Usa máximo ${decimales(c)} decimales.`);
            return true;
        }
        if (!r) return false;
        let limpio = r.limpia(escrito);
        const quitado = limpio.length < escrito.length;
        if (r.maximo) limpio = limpio.slice(0, r.maximo);
        if (r === REGLAS.documento) limpio = limpio.toUpperCase();
        if (limpio === escrito) return false;
        const cursor = c.selectionStart === null ? null : Math.max(0, c.selectionStart - (escrito.length - limpio.length));
        c.value = limpio;
        if (cursor !== null) c.setSelectionRange(cursor, cursor);
        if (quitado) avisar(c, r.aviso);
        return quitado;
    }
    document.addEventListener("input", e => {
        if (!editable(e.target) || e.isComposing) return;
        if (!limpiar(e.target) && e.target.getAttribute("aria-invalid") === "true") revisar(e.target, true);
        parientes(e.target);
    });
    document.addEventListener("compositionend", e => { if (editable(e.target)) limpiar(e.target); });

    // ---------------- Revisar el dato completo ----------------
    function falla(c) {
        c.setCustomValidity("");
        if (c.disabled) return "";
        const v = c.type === "file" || c.type === "password" ? c.value : c.value.trim(), s = c.validity, n = etiqueta(c);
        if (s.badInput) return c.type === "number" ? "Escribe un número válido." : "Escribe una fecha y hora completas y que existan.";
        if (c.required && v === "") return c.matches("select") ? `${n}: elige una opción.` : `${n}: es obligatorio.`;
        if (c.type === "file") return archivos(c);
        if (c.type === "checkbox" || v === "" || c.matches("select")) return "";
        if (c.minLength > 0 && v.length < c.minLength && c.dataset.campo !== "clave") return `Escribe al menos ${c.minLength} caracteres: faltan ${c.minLength - v.length}.`;
        if (s.rangeUnderflow || s.rangeOverflow) return rango(c);
        if (s.stepMismatch) return decimales(c) ? `Usa máximo ${decimales(c)} decimales.` : "Escribe un número entero.";
        if (c.name === "confirmacion" && v !== hermano(c, "nueva").value) return "Las contraseñas no coinciden.";
        if (c.name === "nueva" && v !== "" && v === hermano(c, "actual")?.value) return "Debe ser distinta de la contraseña actual.";
        return (c.dataset.campo && regla(c)?.falla(v, c)) || horario(c);
    }
    function rango(c) {
        const f = x => x.replace("T", " "), bajo = c.validity.rangeUnderflow;
        if (c.type === "number") return `Escribe un número entre ${c.min} y ${c.max}.`;
        return bajo ? `No puede ser antes del ${f(c.min)}.` : `No puede ser después del ${f(c.max)}.`;
    }
    function archivos(c) {
        const lista = [...c.files], malo = lista.find(a => !/\.(pdf|jpe?g|png)$/i.test(a.name)), grande = lista.find(a => a.size > 10485760), vacio = lista.find(a => a.size === 0);
        const tipo = hermano(c, "d.Tipo")?.selectedOptions[0];
        return lista.length > 3 ? "Adjunta máximo 3 archivos." : malo ? `${malo.name}: solo se admiten PDF, JPG o PNG.` : grande ? `${grande.name}: supera los 10 MB.` : vacio ? `${vacio.name}: el archivo está vacío.`
            : lista.length === 0 && tipo?.dataset.evidencia === "True" ? `${tipo.value} necesita al menos un archivo de evidencia.` : "";
    }
    // Las cuatro horas de un horario van en orden; en un turno nocturno las de la madrugada son del día siguiente
    function horario(c) {
        const [, base, campo] = c.name.match(/^(d\.Horarios\[\d+\]\.)(\w+)$/) ?? [];
        const orden = ["Inicio", "SalidaDescanso", "RegresoDescanso", "Fin"], i = orden.indexOf(campo);
        if (i < 0) return "";
        const horas = orden.map(o => hermano(c, base + o)?.value ?? "");
        if (horas.includes("")) return "";
        const noche = hermano(c, base + "FinalizaDiaSiguiente")?.checked, min = h => h.slice(0, 2) * 60 + +h.slice(3, 5), t = horas.map(min);
        if (campo === "Fin" && t[3] <= t[0] && !noche) return "Termina antes de empezar: corrige la hora o marca «Termina al día siguiente».";
        if (campo === "Fin" && t[3] > t[0] && noche) return "Termina el mismo día: quita la marca «Termina al día siguiente».";
        for (let k = 1; k < 4; k++) while (noche && t[k] <= t[k - 1] && t[k] < 2880) t[k] += 1440;
        if (i > 0 && t[i] <= t[i - 1]) return `Debe ser después de ${["", "la hora de inicio", "la salida al descanso", "el regreso del descanso"][i]} (${horas[i - 1]}).`;
        return i > 0 && t[i] - t[0] >= 1440 ? "La salida y el regreso del descanso deben estar dentro del horario." : "";
    }
    function dias(form) {
        for (const grupo of form.querySelectorAll(".dias")) {
            const casillas = [...grupo.querySelectorAll("input")], error = casillas[0].disabled || casillas.some(x => x.checked) ? "" : "Elige al menos un día.";
            casillas[0].setCustomValidity(error);
            pintar(casillas[0], error, grupo);
        }
    }

    // ---------------- Mostrar el mensaje debajo del campo ----------------
    let numero = 0;
    function pintar(c, texto, junto = c) {
        let p = document.getElementById(c.dataset.error);
        if (!p && texto) {
            p = document.createElement("p");
            p.id = c.dataset.error = "error-" + ++numero;
            p.className = "error-campo"; p.setAttribute("role", "alert");
            junto.after(p);
            c.setAttribute("aria-describedby", ((c.getAttribute("aria-describedby") ?? "") + " " + p.id).trim());
        }
        if (!p) return;
        p.textContent = texto; p.hidden = !texto;
        texto ? c.setAttribute("aria-invalid", "true") : c.removeAttribute("aria-invalid");
    }
    const avisar = (c, texto) => pintar(c, texto);
    function revisar(c, mostrar) {
        const texto = falla(c);
        c.setCustomValidity(texto);
        if (mostrar) pintar(c, texto);
        return texto === "";
    }
    // Un cambio puede arreglar otro campo del mismo formulario (horas, fechas, confirmación, tipo de documento)
    function parientes(c) {
        if (!c.form) return;
        limites(c.form);
        for (const otro of c.form.elements) if (otro !== c && editable(otro) && otro.getAttribute("aria-invalid") === "true") revisar(otro, true);
        if (c.closest(".dias") && c.checked) dias(c.form);
    }
    // Al salir de un campo se revisa. Si se salió pulsando algo, se espera al clic: el mensaje movería el botón antes de soltarlo
    let pulsando = false, pendiente = null;
    const salir = c => { if (c.value !== "" || c.validity.badInput) revisar(c, true); else pintar(c, ""); };
    document.addEventListener("focusout", e => { if (editable(e.target)) pulsando ? pendiente = e.target : salir(e.target); });
    document.addEventListener("pointerdown", () => { pulsando = true; }, true);
    for (const fin of ["pointerup", "pointercancel"]) document.addEventListener(fin, () => setTimeout(() => {
        pulsando = false;
        if (pendiente) salir(pendiente);
        pendiente = null;
    }), true);
    document.addEventListener("change", e => {
        const c = e.target;
        if (c.name === "d.TipoDocumento") tipoDocumento(c);
        if (c.type === "file" || (c.name === "d.Tipo" && c.form.elements.archivos?.getAttribute("aria-invalid") === "true")) revisar(c.type === "file" ? c : c.form.elements.archivos, true);
        parientes(c);
    });

    // ---------------- Al enviar ----------------
    // Se revisa justo antes: el navegador no envía el formulario mientras un campo tenga un error
    document.addEventListener("click", e => {
        const boton = e.target.closest?.("button");
        if (!boton?.form || boton.type !== "submit") return;
        pendiente = null;
        const campos = [...boton.form.elements].filter(editable);
        campos.forEach(c => revisar(c, true));
        dias(boton.form);
        const malo = boton.form.querySelector(":invalid:not(fieldset)");
        if (malo) { e.preventDefault(); malo.focus(); malo.scrollIntoView({ block: "center" }); }
    }, true);
    document.addEventListener("invalid", e => e.preventDefault(), true);       // en lugar del globo del navegador se usa el mensaje propio
    // Si hay dos botones (Aprobar y Rechazar), Enter no decide por la persona
    document.addEventListener("keydown", e => { if (e.key === "Enter" && e.target.matches("input") && e.target.form?.querySelectorAll("button[name]").length > 1) e.preventDefault(); });

    // ---------------- Límites que dependen de otro campo ----------------
    function tipoDocumento(tipo) {
        const cedula = tipo.value.startsWith("Cédula"), numero = hermano(tipo, "d.Documento"), pais = hermano(tipo, "d.PaisDocumento");
        numero.inputMode = cedula ? "numeric" : "text";
        if (cedula) pais.value = "EC";
        for (const o of pais.options) o.disabled = cedula && o.value !== "EC";       // la cédula siempre es de Ecuador
        limpiar(numero);
        if (numero.value !== "") revisar(numero, true);
    }
    function limites(form) {
        for (const [inicio, fin] of [["desde", "hasta"], ["d.FechaInicio", "d.FechaFin"]]) {
            const a = form.elements[inicio], b = form.elements[fin];
            if (a?.type === "date" && b?.type === "date") { b.dataset.min ??= b.min; b.min = a.value > b.dataset.min ? a.value : b.dataset.min; }
        }
    }
    document.querySelectorAll("input[type=date]").forEach(c => { c.min ||= "2000-01-01"; c.max ||= "2100-12-31"; });
    document.querySelectorAll("form").forEach(limites);
    document.querySelectorAll("select[name='d.TipoDocumento']").forEach(tipoDocumento);

    // Si el servidor rechazó un dato ("Número de documento: ya pertenece a…"), el mensaje va debajo de ese campo y no arriba
    const aviso = document.querySelector(".aviso.bad"), [, campo, motivo] = aviso?.textContent.trim().match(/^([^:]+): (.+)$/s) ?? [];
    const rechazado = campo && [...document.querySelectorAll("form[method=post] :is(input,select,textarea)")].find(c => editable(c) && c.offsetParent && etiqueta(c) === campo);
    if (rechazado) {
        pintar(rechazado, /ya pertenece/.test(motivo) ? "Este documento ya está registrado." : motivo[0].toUpperCase() + motivo.slice(1));
        aviso.classList.add("oculto");
    }
})();
