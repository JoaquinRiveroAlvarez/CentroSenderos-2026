export function desplazarAHora(contenedor, hora, usarMarcaActual) {
    if (!contenedor) return;

    const marcaActual = usarMarcaActual ? contenedor.querySelector(".grilla-ahora") : null;
    const destino = marcaActual ?? contenedor.querySelector(`[data-hora-agenda="${hora}"]`);
    const encabezado = contenedor.querySelector(".grilla-esquina");
    if (!destino || !encabezado) return;

    const posicion = contenedor.scrollTop + destino.getBoundingClientRect().top
        - encabezado.getBoundingClientRect().bottom - 16;
    const reducirMovimiento = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    contenedor.scrollTo({ top: Math.max(0, posicion), behavior: reducirMovimiento ? "instant" : "smooth" });
}

export function desplazarATurno(contenedor, turnoId) {
    const turno = contenedor?.querySelector(`[data-turno-agenda="${turnoId}"]`);
    const encabezado = contenedor?.querySelector(".grilla-esquina");
    if (!turno || !encabezado) return;

    turno.focus({ preventScroll: true });
    const tarjeta = turno.getBoundingClientRect();
    const grilla = contenedor.getBoundingClientRect();
    const cabecera = encabezado.getBoundingClientRect();
    contenedor.scrollTo({
        top: Math.max(0, contenedor.scrollTop + tarjeta.top - cabecera.bottom - 12),
        left: Math.max(0, contenedor.scrollLeft + tarjeta.left - grilla.left - cabecera.width - 8),
        behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth"
    });
}

export function desplazarEnListado(contenido, turnoId, fecha) {
    if (!contenido) return;

    const tarjeta = turnoId == null ? null : contenido.querySelector(`[data-turno-listado="${turnoId}"]`);
    const destino = tarjeta ?? contenido.querySelector(`[data-dia-agenda="${fecha}"]`) ?? contenido;
    destino.scrollIntoView({
        block: "start",
        behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth"
    });
}

export function leerPosicion(grilla) {
    return [grilla?.scrollLeft ?? 0, grilla?.scrollTop ?? 0, window.scrollX, window.scrollY]
        .map(Math.round).join(",");
}

export function restaurarPosicion(grilla, posicion) {
    const valores = posicion.split(",").map(Number);
    if (valores.length !== 4 || !valores.every(Number.isFinite)) return;

    const [left, top, paginaX, paginaY] = valores;
    grilla?.scrollTo({ left, top, behavior: "instant" });
    window.scrollTo({ left: paginaX, top: paginaY, behavior: "instant" });
}

export function resaltarTurno(contenido, turnoId) {
    const tarjeta = contenido?.querySelector(`[data-turno-agenda="${turnoId}"], [data-turno-listado="${turnoId}"]`);
    if (!tarjeta) return;

    tarjeta.classList.add("turno-resaltado");
    setTimeout(() => tarjeta.classList.remove("turno-resaltado"), 2800);
}
