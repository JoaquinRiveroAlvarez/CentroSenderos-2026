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
