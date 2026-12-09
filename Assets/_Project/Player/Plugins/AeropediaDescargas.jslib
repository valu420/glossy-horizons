// Épica E12 · Aeropedia (HU-57, CA4): en WebGL, "Guardar en el dispositivo" descarga las fotos en vez de copiarlas.
mergeInto(LibraryManager.library, {
  DescargarArchivoAeropedia: function (nombrePtr, datosPtr, largo) {
    var nombre = UTF8ToString(nombrePtr);
    var datos = HEAPU8.slice(datosPtr, datosPtr + largo);
    var blob = new Blob([datos], { type: "image/jpeg" });
    var url = URL.createObjectURL(blob);
    var a = document.createElement("a");
    a.href = url; a.download = nombre;
    document.body.appendChild(a); a.click(); document.body.removeChild(a);
    setTimeout(function () { URL.revokeObjectURL(url); }, 1500);
  }
});
