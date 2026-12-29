// Campos con ayuda visual: código de país del teléfono, datos ocultos al salir del campo, «Otro cargo» y filtros que buscan solos.
"use strict";
const CODIGOS = ("1 7 20 27 30 31 32 33 34 36 39 40 41 43 44 45 46 47 48 49 51 52 53 54 55 56 57 58 60 61 62 63 64 65 66 81 82 84 86 90 91 92 93 94 95 98 " +
    "211 212 213 216 218 220 221 222 223 224 225 226 227 228 229 230 231 232 233 234 235 236 237 238 239 240 241 242 243 244 245 246 248 249 250 251 252 253 254 255 256 257 258 260 261 262 263 264 265 266 267 268 269 290 291 297 298 299 " +
    "350 351 352 353 354 355 356 357 358 359 370 371 372 373 374 375 376 377 378 380 381 382 383 385 386 387 389 420 421 423 " +
    "500 501 502 503 504 505 506 507 508 509 590 591 592 593 594 595 596 597 598 599 670 672 673 674 675 676 677 678 679 680 681 682 683 685 686 687 688 689 690 691 692 " +
    "850 852 853 855 856 880 886 960 961 962 963 964 965 966 967 968 970 971 972 973 974 975 976 977 992 993 994 995 996 998").split(" ");

// ---------------- Teléfono: el sistema guarda el número completo (+593991234567); en pantalla el código va aparte ----------------
const codigoPais = c => c.parentElement.querySelector(".codigo")?.value ?? "";
function separarCodigo(c) {
    const lista = c.parentElement.querySelector(".codigo"), v = c.value.replace(/[^0-9+]/g, "");
    if (v.startsWith("+")) {
        const n = v.replace(/\+/g, ""), codigo = [3, 2, 1].map(k => n.slice(0, k)).find(x => CODIGOS.includes(x));
        if (!codigo) return;
        lista.value = "+" + codigo;
        c.value = n.slice(codigo.length);
    } else if (lista.value === "+593" && /^0[2-79][0-9]{7,8}$/.test(v)) c.value = v.slice(1);       // 0991234567 es 991234567
}
document.querySelectorAll(".telefono").forEach(caja => {
    const lista = caja.querySelector(".codigo"), c = caja.querySelector("input");
    CODIGOS.forEach(x => lista.add(new Option("+" + x, "+" + x)));
    lista.value = "+593";
    lista.hidden = false;
    separarCodigo(c);
    c.addEventListener("input", () => separarCodigo(c));             // antes que la revisión de validar.js
    lista.addEventListener("change", () => { if (c.value) c.dispatchEvent(new Event("input", { bubbles: true })); });
    c.form.addEventListener("formdata", e => { if (!c.disabled && c.value) e.formData.set(c.name, lista.value + c.value); });
});

// ---------------- Documento y teléfono se ocultan al salir del campo; al entrar se ven completos ----------------
document.querySelectorAll("form [data-campo=documento],form [data-campo=telefono]").forEach(c => {
    const tapa = document.createElement("span");
    tapa.className = "tapa"; tapa.setAttribute("aria-hidden", "true");
    c.after(tapa);
    const tapar = () => {
        const v = c.value, oculto = v.length > 4 && document.activeElement !== c;
        // •••••• 4821 y 9•• ••• •••; cada tramo de puntos va en <i>, un poco más grande que el texto
        const texto = !oculto ? "" : c.dataset.campo === "documento" ? "•".repeat(v.length - 4) + " " + v.slice(-4)
            : (v[0] + "•".repeat(v.length - 1)).replace(/^(...)(...)(.+)$/, "$1 $2 $3");
        tapa.replaceChildren(...texto.split(/(•+)/).map(x => { if (x[0] !== "•") return x.replaceAll(" ", "\u00a0"); const i = document.createElement("i"); i.textContent = x; return i; }));
        c.classList.toggle("tapado", oculto);
    };
    ["focus", "blur", "input", "change"].forEach(e => c.addEventListener(e, tapar));
    tapar();
});

// ---------------- Contraseña: el botón del ojo la muestra o la oculta. Al enviar el formulario vuelve a ocultarse ----------------
document.querySelectorAll("input[type=password]").forEach(c => {
    const boton = document.createElement("button");
    boton.type = "button"; boton.className = "ver-clave"; boton.title = "Mostrar u ocultar la contraseña";
    boton.setAttribute("aria-label", "Mostrar " + (c.labels[0]?.textContent.toLowerCase() ?? "contraseña"));
    const poner = visible => {
        c.type = visible ? "text" : "password";
        boton.setAttribute("aria-pressed", visible);
        boton.innerHTML = `<svg class="ico" aria-hidden="true"><use href="/img/iconos.svg#${visible ? "eye-off" : "eye"}"></use></svg>`;
    };
    boton.addEventListener("click", () => poner(c.type === "password"));
    c.form.addEventListener("submit", () => poner(false));
    c.spellcheck = false; c.setAttribute("autocapitalize", "none");
    c.after(boton);
    poner(false);
});

// ---------------- Cargo: lista de los que ya se usan; «Otro cargo» permite escribir uno nuevo ----------------
document.querySelectorAll("select.cargo").forEach(lista => lista.addEventListener("change", () => {
    if (!lista.selectedOptions[0].hasAttribute("data-otro")) return;
    const texto = lista.parentElement.querySelector("input");
    lista.hidden = lista.disabled = true;
    texto.hidden = texto.disabled = false;
    texto.id = lista.id; lista.removeAttribute("id");
    texto.focus();
}));

// ---------------- Filtros sin botón: buscan al elegir una opción o con Enter ----------------
document.querySelectorAll("form[data-auto]").forEach(f => f.addEventListener("change", e => { if (e.target.matches("select")) f.requestSubmit(); }));

// El menú de la cuenta se cierra al pulsar fuera o con Escape
const cuenta = document.querySelector(".cuenta");
document.addEventListener("click", e => { if (cuenta?.open && !cuenta.contains(e.target)) cuenta.open = false; });
document.addEventListener("keydown", e => { if (e.key === "Escape" && cuenta?.open) { cuenta.open = false; cuenta.querySelector("summary").focus(); } });
