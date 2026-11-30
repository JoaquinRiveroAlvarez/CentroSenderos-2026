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
