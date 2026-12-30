// Foto de la ficha: al elegirla se recorta en cuadrado, se reduce a 480 px y se envía como JPG.
// Al volver a dibujarla también se pierden los datos ocultos del archivo, como el lugar donde se tomó.
document.querySelector("[data-foto] input[type=file]")?.addEventListener("change", async e => {
    const campo = e.target, formulario = campo.form, aviso = formulario.querySelector(".error-campo"), lado = 480;
    e.stopPropagation();      // validar.js revisa archivos de evidencia; la foto tiene sus propias reglas
    if (!campo.files[0]) return;
    aviso.hidden = true;
    try {
        const imagen = await createImageBitmap(campo.files[0]), corte = Math.min(imagen.width, imagen.height);
        const lienzo = Object.assign(document.createElement("canvas"), { width: lado, height: lado }), dibujo = lienzo.getContext("2d");
        dibujo.fillStyle = "#fff";
        dibujo.fillRect(0, 0, lado, lado);
        dibujo.drawImage(imagen, (imagen.width - corte) / 2, (imagen.height - corte) / 2, corte, corte, 0, 0, lado, lado);
        const jpg = await new Promise(listo => lienzo.toBlob(listo, "image/jpeg", .88)), archivos = new DataTransfer();
        archivos.items.add(new File([jpg], "foto.jpg", { type: "image/jpeg" }));
        campo.files = archivos.files;
        formulario.requestSubmit();
    } catch {
        campo.value = "";
        aviso.textContent = "No se pudo abrir esa imagen. Prueba con otra en JPG, PNG o WEBP.";
        aviso.hidden = false;
    }
});
