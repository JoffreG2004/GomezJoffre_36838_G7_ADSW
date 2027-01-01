// Marcación desde el navegador: cámara, ubicación puntual y cola cifrada para trabajar sin conexión.
// El servidor siempre vuelve a revisar todo; aquí solo se avisa pronto y se evita perder marcaciones.
"use strict";
const HORAS_DATOS = 4;             // antigüedad máxima de los datos guardados (RNF-05)
const $ = id => document.getElementById(id);

// ---------------- Almacén local cifrado (IndexedDB + AES-GCM) ----------------
// La clave se crea en el dispositivo y el navegador no permite extraerla. Solo funciona en localhost o con HTTPS.
const Local = {
    disponible: !!(window.crypto && crypto.subtle && window.indexedDB),
    abrir() {
        return this.bd ??= new Promise((ok, mal) => {
            const p = indexedDB.open("sca-rbg", 2);
            // Crea solo los almacenes que falten: así se repara un dispositivo donde quedó incompleto
            p.onupgradeneeded = () => ["claves", "datos", "cola", "conflictos"].filter(t => !p.result.objectStoreNames.contains(t)).forEach(t => p.result.createObjectStore(t));
            p.onsuccess = () => { p.result.onversionchange = () => p.result.close(); ok(p.result); };
            p.onerror = () => mal(p.error);
            p.onblocked = () => mal(new Error("El sistema está abierto en otra pestaña."));
        });
    },
    async pedir(tienda, modo, accion) {
        const bd = await this.abrir();
        return new Promise((ok, mal) => {
            const p = accion(bd.transaction(tienda, modo).objectStore(tienda));
            p.onsuccess = () => ok(p.result);
            p.onerror = () => mal(p.error);
        });
    },
    async clave() {
        let c = await this.pedir("claves", "readonly", t => t.get("aes"));
        if (!c) {
            c = await crypto.subtle.generateKey({ name: "AES-GCM", length: 256 }, false, ["encrypt", "decrypt"]);
            await this.pedir("claves", "readwrite", t => t.put(c, "aes"));
        }
        return c;
    },
    async guardar(tienda, id, valor) {
        const iv = crypto.getRandomValues(new Uint8Array(12));
        const cifrado = await crypto.subtle.encrypt({ name: "AES-GCM", iv }, await this.clave(), new TextEncoder().encode(JSON.stringify(valor)));
        await this.pedir(tienda, "readwrite", t => t.put({ iv, cifrado }, id));
    },
    async descifrar(r) {
        return JSON.parse(new TextDecoder().decode(await crypto.subtle.decrypt({ name: "AES-GCM", iv: r.iv }, await this.clave(), r.cifrado)));
    },
    async leer(tienda, id) {
        const r = await this.pedir(tienda, "readonly", t => t.get(id));
        return r ? this.descifrar(r) : null;
    },
    async todos(tienda) { return Promise.all((await this.pedir(tienda, "readonly", t => t.getAll())).map(r => this.descifrar(r))); },
    borrar(tienda, id) { return this.pedir(tienda, "readwrite", t => t.delete(id)); }
};

// ---------------- Datos para marcar sin conexión ----------------
async function actualizarDatos() {
    if (!Local.disponible) return;
    try {
        const r = await fetch("/api/datos-locales");
        if (r.ok) await Local.guardar("datos", "actual", await r.json());
        else if (r.status === 401) await Local.borrar("datos", "actual");
    } catch { /* sin conexión: se siguen usando los guardados mientras no venzan */ }
}

function distancia(a, b, c, d) {
    const r = g => g * Math.PI / 180, x = Math.sin(r(c - a) / 2) ** 2 + Math.cos(r(a)) * Math.cos(r(c)) * Math.sin(r(d - b) / 2) ** 2;
    return 12742000 * Math.asin(Math.sqrt(x));
}
async function huella(texto) {
    const h = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(texto));
    return [...new Uint8Array(h)].map(b => b.toString(16).padStart(2, "0")).join("");
}

// Revisión con los datos guardados. Devuelve el error o "".
async function revisarLocal(pedido, datos) {
    if (!datos) return "Este dispositivo todavía no guardó los datos de tu obra. Conéctate una vez para poder marcar sin conexión.";
    if (Date.now() - Date.parse(datos.version) > HORAS_DATOS * 3600000) return `Los datos guardados tienen más de ${HORAS_DATOS} horas. Conéctate para actualizarlos.`;
    const obra = datos.obras.find(o => o.id === pedido.idObra) ?? (pedido.modalidad === "enlace" ? datos.obras[0] : null);
    if (!obra) return "Obra no autorizada: no tienes una asignación vigente en esta obra.";
    if (pedido.modalidad === "qr") {
        const h = await huella(pedido.token), p = datos.personas.find(x => x.idObra === obra.id && x.huellaQR === h);
        if (!p) return "El código QR no pertenece a un Colaborador asignado a esta obra.";
        if (p.estado !== "Activo") return "QR inactivo: este código fue desactivado o reemplazado.";
        return "";
    }
    if (pedido.precision > 50) return `Precisión mayor a 50 m: la lectura fue de ${Math.round(pedido.precision)} m.`;
    const d = distancia(pedido.latitud, pedido.longitud, obra.latitud, obra.longitud);
    return d <= obra.radio ? "" : `Fuera del radio: estás a ${Math.round(d)} m de la obra y el máximo es ${obra.radio} m.`;
}

// ---------------- Envío y cola ----------------
const ESPERA = 15000;              // si el servidor no responde en 15 segundos, se trata como falta de conexión
const enviar = p => fetch("/api/marcar", { signal: AbortSignal.timeout(ESPERA), method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(p) });

// La pantalla siempre termina con un resultado: si algo falla, lo dice en vez de quedarse en "Registrando…"
const marcar = pedido => registrar(pedido).catch(() => mostrar(false, "No registrada", "No se pudo completar la marcación en este dispositivo. Recarga la página y vuelve a intentar."));
async function registrar(pedido) {
    pedido.id = crypto.randomUUID?.() ?? ([1e7] + -1e3 + -4e3 + -8e3 + -1e11).replace(/[018]/g, c => (c ^ crypto.getRandomValues(new Uint8Array(1))[0] & 15 >> c / 4).toString(16));
    const captura = new Date().toISOString();
    try { if (Local.disponible && (await Local.todos("cola")).length > 0 && navigator.onLine) await sincronizar(); }     // las pendientes van primero
    catch { /* si falla el almacén del dispositivo, con conexión se marca igual */ }
    let r;
    try { r = await enviar(pedido); }
    catch {
        if (!Local.disponible) return mostrar(false, "Sin conexión", "No se pudo enviar la marcación. Revisa tu conexión y vuelve a intentar.");
        const datos = await Local.leer("datos", "actual"), falla = await revisarLocal(pedido, datos);
        if (falla) return mostrar(false, "No registrada", falla);
        await Local.guardar("cola", pedido.id, { ...pedido, captura, versionDatos: datos.version, cuenta: datos.idCuenta });
        mostrar(true, "Guardada en el dispositivo", "Pendiente de sincronización. Se enviará cuando vuelva la conexión.");
        return pintarCola();
    }
    if (r.status === 401) return location.href = "/Acceso?volver=" + encodeURIComponent(location.pathname);
    if (!r.ok) return mostrar(false, "No registrada", "El sistema no pudo guardar la marcación. Vuelve a intentar.");
    const d = await r.json();
    mostrar(d.exito, d.titulo + (d.hora ? ` · ${d.hora}` : ""), d.mensaje, d.puntos);
    document.dispatchEvent(new CustomEvent("marcada", { detail: d }));
    actualizarDatos();
}

let sincronizando = false;
async function sincronizar() {
    if (sincronizando || !Local.disponible) return;
    sincronizando = true;
    try {
        const cola = (await Local.todos("cola")).sort((a, b) => a.captura.localeCompare(b.captura));     // en el orden en que se marcaron
        if (cola.length === 0) return;
        const cuenta = await fetch("/api/datos-locales", { signal: AbortSignal.timeout(ESPERA) }).then(r => r.ok ? r.json() : null);
        for (const p of cola.filter(x => cuenta && x.cuenta === cuenta.idCuenta)) {
            const { cuenta: _, ...pedido } = p, r = await enviar(pedido);
            if (!r.ok) break;
            const d = await r.json();
            if (!d.exito) await Local.guardar("conflictos", p.id, { id: p.id, captura: p.captura, mensaje: d.mensaje });
            await Local.borrar("cola", p.id);
        }
        document.dispatchEvent(new CustomEvent("marcada", { detail: {} }));
    } catch { /* se intentará otra vez cuando vuelva la conexión */ }
    finally { sincronizando = false; await pintarCola().catch(() => { }); }
}

// ---------------- Cámara y ubicación (solo mientras se marca) ----------------
let camara = null, abriendo = false;
function cerrarCamara() {
    camara?.getTracks().forEach(t => t.stop());
    camara = null;
    if ($("lector")) $("lector").hidden = true;
}
const FALLAS_CAMARA = {
    NotAllowedError: "Activa el permiso de cámara en el navegador o sube una foto del QR.",
    NotReadableError: "Otra aplicación está usando la cámara. Ciérrala y vuelve a intentar.",
    NotFoundError: "Este dispositivo no tiene una cámara disponible. Sube una foto del QR."
};
async function escanear(alLeer) {
    if (abriendo || camara) return;                     // un segundo toque no abre otra cámara
    if (!navigator.mediaDevices?.getUserMedia) return mostrar(false, "Cámara no disponible", "El navegador solo permite la cámara con HTTPS. Abre la dirección que empieza con https:// o sube una foto del QR.");
    const video = $("video");
    abriendo = true;
    try {
        camara = await navigator.mediaDevices.getUserMedia({ audio: false, video: { facingMode: "environment", width: { ideal: 1280 }, height: { ideal: 720 } } });
        $("lector").hidden = false;
        video.srcObject = camara;
        await video.play();
    }
    catch (e) {
        cerrarCamara();
        return mostrar(false, "Cámara no disponible", FALLAS_CAMARA[e.name] ?? `No se pudo abrir la cámara (${e.name}). Vuelve a intentar o sube una foto del QR.`);
    }
    finally { abriendo = false; }
    const actual = camara;
    actual.getVideoTracks()[0].onended = () => {
        if (camara !== actual) return;
        cerrarCamara();
        mostrar(false, "La cámara se apagó", "El celular cerró la cámara. Pulsa Escanear QR otra vez o sube una foto del QR.");
    };
    // Se lee una copia pequeña de la imagen, unas cinco veces por segundo, para no trabar el celular
    const lienzo = document.createElement("canvas"), g = lienzo.getContext("2d", { willReadFrequently: true });
    (function leer() {
        if (camara !== actual) return;
        if (video.videoWidth) {
            const escala = Math.min(1, 640 / Math.max(video.videoWidth, video.videoHeight)), w = Math.round(video.videoWidth * escala), h = Math.round(video.videoHeight * escala);
            if (lienzo.width !== w || lienzo.height !== h) { lienzo.width = w; lienzo.height = h; }
            g.drawImage(video, 0, 0, w, h);
            const q = jsQR(g.getImageData(0, 0, w, h).data, w, h);
            if (q?.data) { cerrarCamara(); return alLeer(q.data); }
        }
        setTimeout(leer, 200);
    })();
}
async function leerFoto(archivo, alLeer) {
    let imagen;
    try { imagen = await createImageBitmap(archivo); } catch { return mostrar(false, "No registrada", "El archivo no es una imagen."); }
    const escala = Math.min(1, 1200 / Math.max(imagen.width, imagen.height)), lienzo = document.createElement("canvas"), g = lienzo.getContext("2d");
    lienzo.width = imagen.width * escala; lienzo.height = imagen.height * escala;
    g.fillStyle = "#fff"; g.fillRect(0, 0, lienzo.width, lienzo.height);
    g.drawImage(imagen, 0, 0, lienzo.width, lienzo.height);
    const q = jsQR(g.getImageData(0, 0, lienzo.width, lienzo.height).data, lienzo.width, lienzo.height);
    q?.data ? alLeer(q.data) : mostrar(false, "No registrada", "No se encontró un código QR en la imagen. Toma la foto más cerca y con buena luz.");
}
function ubicacion() {
    // Demostración: usa el centro de la obra. Solo aparece si ModoDemostracion está activo en appsettings
    if ($("simular")?.checked) { const o = obraElegida(); return Promise.resolve({ latitud: +o.dataset.lat, longitud: +o.dataset.lon, precision: 10, antiguedad: 0 }); }
    return new Promise(ok => {
        if (!navigator.geolocation) return ok({});
        navigator.geolocation.getCurrentPosition(
            p => ok({ latitud: p.coords.latitude, longitud: p.coords.longitude, precision: p.coords.accuracy, antiguedad: Math.max(0, Math.round((Date.now() - p.timestamp) / 1000)) }),
            e => ok({ error: e.code === 1 ? "Permiso denegado: activa el permiso de ubicación en el navegador y vuelve a intentar." : "No se pudo obtener la ubicación. Sal a un lugar abierto y vuelve a intentar.", denegado: e.code === 1 }),
            { enableHighAccuracy: true, maximumAge: 0, timeout: 9000 });
    });
}

// ---------------- Pantalla ----------------
const obraElegida = () => $("obra").selectedOptions?.[0] ?? $("obra");
function mostrar(exito, titulo, detalle, puntos) {
    const caja = $("resultado");
    caja.className = "res " + (exito === null ? "idle" : exito ? "ok" : "bad");
    caja.innerHTML = '<div class="icono" aria-hidden="true"></div><h2></h2><p></p>';
    caja.children[0].textContent = exito === null ? "…" : exito ? "✓" : "✕";
    caja.children[1].textContent = titulo;
    caja.children[2].textContent = detalle;
    if (puntos > 0) { const b = document.createElement("div"); b.className = "grande"; b.textContent = `+${puntos} pts`; caja.append(b); }
}
async function pintarCola() {
    const caja = $("pendientes");
    if (!caja || !Local.disponible) return;
    const cola = (await Local.todos("cola")).sort((a, b) => a.captura.localeCompare(b.captura)), conflictos = await Local.todos("conflictos");
    const hora = f => new Date(f).toLocaleString("es-EC", { dateStyle: "short", timeStyle: "short" });
    caja.hidden = cola.length + conflictos.length === 0;
    caja.innerHTML = "<h2>Marcaciones sin conexión</h2><ul></ul>";
    const linea = (texto, boton) => { const li = document.createElement("li"); li.textContent = texto; if (boton) li.append(boton); caja.lastChild.append(li); };
    cola.forEach(p => linea(`${hora(p.captura)} · Pendiente de sincronización`));
    conflictos.forEach(c => {
        const b = document.createElement("button");
        b.type = "button"; b.className = "sec mini"; b.textContent = "Entendido";
        b.onclick = async () => { await Local.borrar("conflictos", c.id); pintarCola(); };
        linea(`${hora(c.captura)} · No se aceptó: ${c.mensaje} `, b);
    });
}

function iniciarMarcacion() {
    const conQR = token => { mostrar(null, "Registrando…", "Espera la confirmación."); return marcar({ modalidad: "qr", idObra: $("obra").value, token: token.trim() }); };
    $("escanear")?.addEventListener("click", () => { if (camara || abriendo) return; mostrar(null, "Escaneando", "Pon el código QR del Colaborador frente a la cámara."); escanear(conQR); });
    $("detener")?.addEventListener("click", () => { cerrarCamara(); mostrar(null, "Escaneo cancelado", "La cámara se apagó."); });
    $("foto")?.addEventListener("change", e => { if (e.target.files[0]) leerFoto(e.target.files[0], conQR); e.target.value = ""; });
    $("demoQR")?.addEventListener("click", () => conQR($("demoToken").value));
    $("marcar")?.addEventListener("click", async e => {
        const boton = e.currentTarget;
        boton.disabled = true;
        mostrar(null, "Obteniendo ubicación…", "Se usa una sola vez, para esta marcación.");
        const u = await ubicacion();
        // Si negó el permiso, igual se envía para que el rechazo quede en la bitácora
        if (u.error && !u.denegado) mostrar(false, "No registrada", u.error);
        else await marcar({ modalidad: boton.dataset.modalidad, idObra: $("obra").value, ...u });
        boton.disabled = false;
    });
    addEventListener("online", sincronizar);
    addEventListener("pagehide", cerrarCamara);
    setInterval(() => { sincronizar(); }, 30000);
    setInterval(actualizarDatos, 600000);
    pintarCola().catch(() => { }).then(sincronizar).then(actualizarDatos);
    navigator.serviceWorker?.register("/sw.js").catch(() => { });
}
