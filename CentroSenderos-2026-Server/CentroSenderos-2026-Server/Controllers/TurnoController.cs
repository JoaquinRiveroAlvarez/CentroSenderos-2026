using CentroSenderos_2026_BD;
using CentroSenderos_2026_BD.Datos.Entity;
using Microsoft.EntityFrameworkCore;
using CentroSenderos_2026_Repositorio.Repositorios;
using CentroSenderos_2026_Shared.DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authorization;

namespace CentroSenderos_2026_Server.Controllers
{
    [Authorize(Policy = "EsProfesional")]
    [ApiController]
    [Route("api/turno")]
    public class TurnoController : ControllerBase
    {
        private readonly ApplicationDbContext context;
        private readonly ITurnoRepositorio repositorio;
        private readonly ILogger<TurnoController> logger;

        public TurnoController(
            ITurnoRepositorio repositorio,
            ILogger<TurnoController> logger,
            ApplicationDbContext context
        )
        {
            this.repositorio = repositorio;
            this.logger = logger;
            this.context = context;
        }

        private async Task<bool> RegistrarCambioConUsuario(Func<Task<bool>> cambio)
        {
            if (context.Database.ProviderName != "Npgsql.EntityFrameworkCore.PostgreSQL")
                return await cambio();

            var usuarioId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;
            await using var transaccion = await context.Database.BeginTransactionAsync();
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('senderos.usuario_id', {usuarioId ?? string.Empty}, true)");
            var resultado = await cambio();
            await transaccion.CommitAsync();
            return resultado;
        }

        private IQueryable<Turno> TurnosPermitidos(bool incluirMixtos = false) =>
            AlcanceProfesional.TurnosPermitidos(context, User, incluirMixtos);

        private IQueryable<Turno> TurnosMixtosPropios() =>
            AlcanceProfesional.TurnosMixtosPropios(context, User);

        private async Task<bool> PuedeGestionarTurno(int id, bool serie = false, bool incluirMixtos = true)
        {
            if (AlcanceProfesional.TieneAccesoCompleto(User))
                return true;

            var permitidos = TurnosPermitidos(incluirMixtos: incluirMixtos && !serie);
            var turno = await permitidos.Where(t => t.Id == id)
                .Select(t => new { t.SerieTurnoId }).FirstOrDefaultAsync();
            return turno is not null && (!serie || turno.SerieTurnoId is null
                || !await context.Turnos.AnyAsync(t => t.SerieTurnoId == turno.SerieTurnoId
                    && !permitidos.Any(p => p.Id == t.Id)));
        }

        private async Task<bool> PuedeGestionarProfesionales(IEnumerable<int> ids)
        {
            if (AlcanceProfesional.TieneAccesoCompleto(User))
                return true;
            var solicitados = ids.Where(id => id > 0).Distinct().ToArray();
            var permitidos = AlcanceProfesional.Profesionales(context, User);
            return solicitados.Length == await permitidos.Distinct().CountAsync(id => solicitados.Contains(id));
        }

        private Task<bool> PuedeGestionarProfesionales(TurnoDTO dto) =>
            PuedeGestionarProfesionales(dto.ProfesionalIds
                .Concat(dto.ProfesionalPrestaciones.Select(p => p.ProfesionalId)));

        private async Task<bool> PuedeEditarParticipantes(int id, TurnoDTO dto)
        {
            if (AlcanceProfesional.TieneAccesoCompleto(User))
                return true;

            var mixto = TurnosMixtosPropios().Where(t => t.Id == id);
            var actuales = await mixto.SelectMany(t => t.TurnoProfesionales)
                .Select(p => p.ProfesionalId).ToListAsync();
            if (actuales.Count == 0)
                return await PuedeGestionarProfesionales(dto);

            if (dto.ModificarTodaLaSerie || !actuales.ToHashSet().SetEquals(dto.ProfesionalIds))
            {
                return false;
            }

            var profesionalPropioId = await AlcanceProfesional.Propios(context, User)
                .Where(profesionalId => actuales.Contains(profesionalId))
                .OrderBy(profesionalId => profesionalId)
                .Select(profesionalId => (int?)profesionalId)
                .FirstOrDefaultAsync();

            if (profesionalPropioId is null)
            {
                return false;
            }

            var turno = await repositorio.SelectPorId(id);

            return turno is not null && dto.ProfesionalPrestaciones.All(seleccion =>
                actuales.Contains(seleccion.ProfesionalId)
                && (seleccion.ProfesionalId == profesionalPropioId
                    || turno.ProfesionalPrestaciones.Any(guardada =>
                        guardada.ProfesionalId == seleccion.ProfesionalId
                        && guardada.TipoPrestacionId == seleccion.TipoPrestacionId)));
        }

        private async Task<bool> PuedeConsultarDisponibilidad(IEnumerable<int> ids, int? turnoId)
        {
            if (turnoId is null)
                return await PuedeGestionarProfesionales(ids);
            if (!await PuedeGestionarTurno(turnoId.Value))
                return false;
            if (await PuedeGestionarProfesionales(ids))
                return true;

            var solicitados = ids.Where(id => id > 0).Distinct().ToArray();
            var actuales = TurnosMixtosPropios().Where(t => t.Id == turnoId)
                .SelectMany(t => t.TurnoProfesionales).Select(p => p.ProfesionalId);
            return solicitados.Length == await actuales.Distinct().CountAsync(id => solicitados.Contains(id));
        }

        [HttpGet("{id:int}/historial-asistencias")]
        public async Task<ActionResult<List<TurnoAsistenciaHistorialDTO>>> ObtenerHistorialAsistencias(int id)
        {
            try
            {
                if (!await PuedeGestionarTurno(id))
                    return NotFound();

                if (!await context.Turnos.AnyAsync(t => t.Id == id &&
                    t.EstadoRegistro == CentroSenderos_2026_Shared.Enum.EnumEstadoRegistro.activo))
                    return NotFound();

                var historial = await context.Database.SqlQuery<TurnoAsistenciaHistorialDTO>($"""
                    SELECT "Id", "TurnoId", "PacienteId", "AsistenciaAnterior",
                           "AsistenciaNueva", "Origen", "FechaUtc", "UsuarioId",
                           NULL::text AS "NombrePaciente", NULL::text AS "NombreResponsable"
                    FROM "TurnoAsistenciaHistorial"
                    WHERE "TurnoId" = {id}
                    """)
                    .OrderByDescending(h => h.FechaUtc)
                    .ThenByDescending(h => h.Id)
                    .ToListAsync();

                var pacienteIds = historial.Select(h => h.PacienteId).Distinct().ToArray();
                var usuarioIds = historial.Where(h => h.UsuarioId != null)
                    .Select(h => h.UsuarioId!).Distinct().ToArray();

                var pacientes = await context.Pacientes.AsNoTracking()
                    .Where(p => pacienteIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p.Nombre);
                var usuarios = await context.Users.AsNoTracking()
                    .Where(u => usuarioIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Email, u.UserName })
                    .ToListAsync();
                var emails = usuarios.Select(u => u.Email ?? string.Empty)
                    .Where(e => e.Length > 0).Select(e => e.ToUpperInvariant()).Distinct().ToArray();
                var profesionales = await context.Profesionales.AsNoTracking()
                    .Where(p => emails.Contains(p.Email.ToUpper()))
                    .Select(p => new { p.Email, p.Nombre }).ToListAsync();
                var responsables = usuarios.ToDictionary(u => u.Id, u =>
                {
                    var coincidencias = profesionales.Where(p =>
                        string.Equals(p.Email, u.Email, StringComparison.OrdinalIgnoreCase)).ToList();
                    return coincidencias.Count == 1 ? coincidencias[0].Nombre :
                        u.UserName ?? u.Email ?? "Usuario sin nombre";
                });

                foreach (var movimiento in historial)
                {
                    movimiento.NombrePaciente = pacientes.GetValueOrDefault(movimiento.PacienteId);
                    movimiento.NombreResponsable = movimiento.Origen == "Automatico" ? "Sistema" :
                        movimiento.UsuarioId is null ? "No identificado" :
                        responsables.GetValueOrDefault(movimiento.UsuarioId) ?? "Usuario no disponible";
                }

                return Ok(historial);
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "consultar el historial de asistencias",
                    "No pudimos cargar el historial de asistencias. Intentá nuevamente.");
            }
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TurnoDTO>> GetById(int id)
        {
            try
            {
                if (!await PuedeGestionarTurno(id))
                {
                    return NotFound();
                }

                var entidad = await repositorio.SelectPorId(id);

                if (entidad is null)
                {
                    return NotFound(new RespuestaDTO
                    {
                        mensaje = "No encontramos el turno solicitado."
                    });
                }

                entidad.ParticipantesFijos = !AlcanceProfesional.TieneAccesoCompleto(User)
                    && await TurnosMixtosPropios().AnyAsync(t => t.Id == id);

                if (entidad.ParticipantesFijos)
                {
                    entidad.ProfesionalPropioId = await AlcanceProfesional.Propios(context, User)
                        .Where(profesionalId => entidad.ProfesionalIds.Contains(profesionalId))
                        .OrderBy(profesionalId => profesionalId)
                        .Select(profesionalId => (int?)profesionalId)
                        .FirstOrDefaultAsync();
                }

                return Ok(entidad);
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "cargar el turno",
                    "No pudimos cargar el turno en este momento. Intentá nuevamente."
                );
            }
        }

        [HttpGet("ListaTurnos")]
        public async Task<IActionResult> GetListaTurnos()
        {
            try
            {
                var lista = AlcanceProfesional.TieneAccesoCompleto(User)
                    ? await repositorio.SelectListaTurnos()
                    : await repositorio.SelectListaTurnos(
                        await TurnosPermitidos(incluirMixtos: true).Select(t => t.Id).ToArrayAsync());

                if (lista is null || !lista.Any())
                {
                    return NotFound(
                        "No hay turnos disponibles."
                    );
                }

                await CargarOrigenDelCierre(lista);
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "cargar el listado de turnos",
                    "No pudimos cargar los turnos en este momento. " +
                    "Intentá nuevamente."
                );
            }
        }

        private IQueryable<Turno> ConsultaAgenda() =>
            (AlcanceProfesional.TieneAccesoCompleto(User)
                ? context.Turnos.AsQueryable()
                : TurnosPermitidos(incluirMixtos: true))
            .AsNoTracking().Where(t => t.EstadoRegistro == CentroSenderos_2026_Shared.Enum.EnumEstadoRegistro.activo);

        private async Task<List<TurnoListadoDTO>> ProyectarAgenda(IQueryable<Turno> consulta)
        {
            var ids = await consulta.Select(t => t.Id).Distinct().ToArrayAsync();
            if (ids.Length == 0) return new List<TurnoListadoDTO>();
            var turnos = await repositorio.SelectListaTurnos(ids);
            await CargarOrigenDelCierre(turnos);
            return turnos;
        }

        [HttpGet("agenda")]
        public async Task<IActionResult> GetAgenda(DateOnly desde, DateOnly hasta, DateOnly semanaDesde, DateOnly semanaHasta)
        {
            if (desde == default || hasta <= desde || hasta.DayNumber - desde.DayNumber > 42 ||
                semanaDesde == default || semanaHasta <= semanaDesde || semanaHasta.DayNumber - semanaDesde.DayNumber > 7)
                return BadRequest("El período de la agenda no es válido.");
            try
            {
                var inicio = desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var fin = hasta.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var inicioSemana = semanaDesde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var finSemana = semanaHasta.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                return Ok(await ProyectarAgenda(ConsultaAgenda().Where(t =>
                    (t.FechaInicio >= inicio && t.FechaInicio < fin) ||
                    (t.FechaInicio >= inicioSemana && t.FechaInicio < finSemana))));
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "cargar el período de la agenda", "No pudimos cargar los turnos de este período. Intentá nuevamente.");
            }
        }

        [HttpGet("listado/{id:int}")]
        public async Task<IActionResult> GetTurnoListado(int id)
        {
            try
            {
                var turno = (await ProyectarAgenda(ConsultaAgenda().Where(t => t.Id == id))).FirstOrDefault();
                return turno is null ? NotFound() : Ok(turno);
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "cargar el turno", "No pudimos cargar el turno. Intentá nuevamente.");
            }
        }

        [HttpGet("buscar-proximos")]
        public async Task<IActionResult> BuscarProximos(string? texto)
        {
            try
            {
                var palabras = (texto ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (palabras.Length == 0) return Ok(new List<TurnoListadoDTO>());
                var ahora = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,
                    "America/Argentina/Cordoba"), DateTimeKind.Utc);
                var consulta = ConsultaAgenda().Where(t => t.FechaInicio >= ahora &&
                    t.EstadoTurno == CentroSenderos_2026_Shared.Enum.EnumEstadoTurno.reservado);
                var pacientes = await consulta.SelectMany(t => t.TurnoPacientes)
                    .Select(p => new { p.PacienteId, Nombre = p.Pacientes!.Nombre }).Distinct().ToListAsync();
                var comparador = System.Globalization.CultureInfo.GetCultureInfo("es-AR").CompareInfo;
                var ids = pacientes.Where(p => palabras.All(palabra => comparador.IndexOf(p.Nombre ?? string.Empty, palabra,
                    System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0))
                    .Select(p => p.PacienteId).Distinct().ToArray();
                return Ok(await ProyectarAgenda(consulta.Where(t => t.TurnoPacientes.Any(p => ids.Contains(p.PacienteId)))));
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "buscar próximos turnos", "No pudimos buscar próximos turnos. Intentá nuevamente.");
            }
        }

        [HttpGet("filtros-agenda")]
        public async Task<IActionResult> GetFiltrosAgenda()
        {
            try
            {
                var consulta = ConsultaAgenda();
                var tipos = await consulta.Select(t => new { Id = t.TipoTurnoId, Nombre = t.TipoTurnos != null ? t.TipoTurnos.Tipo : "Turno" })
                    .Distinct().ToListAsync();
                var pacientes = await consulta.SelectMany(t => t.TurnoPacientes)
                    .Select(p => new { Id = p.PacienteId, Nombre = p.Pacientes != null ? p.Pacientes.Nombre : "Paciente" }).Distinct().ToListAsync();
                var prestaciones = consulta.SelectMany(t => t.TurnoTipoPrestaciones)
                    .Where(p => p.EstadoRegistro == CentroSenderos_2026_Shared.Enum.EnumEstadoRegistro.activo);
                var profesionales = await prestaciones.Select(p => new { Id = p.ProfesionalId, Nombre = p.Profesionales != null ? p.Profesionales.Nombre : "Profesional" })
                    .Distinct().ToListAsync();
                var areas = await prestaciones.Select(p => new { Id = p.TipoPrestaciones!.TipoAreaId,
                    Nombre = p.TipoPrestaciones.TipoArea != null ? p.TipoPrestaciones.TipoArea.Tipo : "Sin área asignada" })
                    .Distinct().ToListAsync();
                var tiposPrestacion = await prestaciones.Select(p => new { Id = p.TipoPrestacionId,
                    Nombre = p.TipoPrestaciones != null ? p.TipoPrestaciones.Tipo : "Sin prestación" }).Distinct().ToListAsync();

                return Ok(new TurnoFiltrosDTO
                {
                    Tipos = tipos.Where(x => x.Id > 0).Select(x => new TurnoFiltroOpcionDTO { Valor = x.Id.ToString(), Nombre = x.Nombre ?? "Turno" }).ToList(),
                    Profesionales = profesionales.Where(x => x.Id > 0).Select(x => new TurnoFiltroOpcionDTO { Valor = x.Id.ToString(), Nombre = x.Nombre ?? "Profesional" }).ToList(),
                    Pacientes = pacientes.Where(x => x.Id > 0).Select(x => new TurnoFiltroOpcionDTO { Valor = x.Id.ToString(), Nombre = x.Nombre ?? "Paciente" }).ToList(),
                    Areas = areas.Select(x => new TurnoFiltroOpcionDTO { Valor = x.Id?.ToString() ?? "sin-area", Nombre = x.Nombre ?? "Sin área asignada" }).ToList(),
                    Prestaciones = tiposPrestacion.Select(x => new TurnoFiltroOpcionDTO { Valor = x.Id.ToString(), Nombre = x.Nombre ?? "Sin prestación" }).ToList()
                });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "cargar filtros de la agenda", "No pudimos cargar las opciones de filtros. Intentá nuevamente.");
            }
        }

        private async Task CargarOrigenDelCierre(List<TurnoListadoDTO> turnos)
        {
            var ids = turnos.Where(t => t.EstadoTurno == CentroSenderos_2026_Shared.Enum.EnumEstadoTurno.atendido)
                .Select(t => t.Id).ToArray();
            if (ids.Length == 0 || !context.Database.IsNpgsql())
                return;

            try
            {
                if (!await context.Database.SqlQueryRaw<bool>(
                    """SELECT to_regclass('"CierresAutomaticosTurno"') IS NOT NULL AS "Value" """).SingleAsync())
                    return;

                var cierres = await context.Database.SqlQuery<OrigenDelCierre>(
                    $"""
                    SELECT "TurnoId", "CerradoUtc", "PacientesAutomaticos" FROM "CierresAutomaticosTurno"
                    WHERE "TurnoId" = ANY ({ids}) AND "CerradoUtc" IS NOT NULL AND NOT "EstadoManual"
                    """).ToDictionaryAsync(c => c.TurnoId);

                foreach (var turno in turnos)
                {
                    if (!cierres.TryGetValue(turno.Id, out var cierre))
                        continue;
                    turno.CierreAutomaticoUtc = cierre.CerradoUtc;
                    foreach (var paciente in turno.PacientesDetalle)
                        paciente.AsistenciaAutomatica = cierre.PacientesAutomaticos.Contains(paciente.PacienteId);
                }
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState == Npgsql.PostgresErrorCodes.UndefinedTable)
            {
                // La tabla puede haber desaparecido entre la consulta y una reversión de la migración.
            }
        }

        private sealed record OrigenDelCierre(int TurnoId, DateTime CerradoUtc, int[] PacientesAutomaticos);

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Put(int id, [FromBody] TurnoDTO dto)
        {
            try
            {
                if (!await PuedeGestionarTurno(id, dto.ModificarTodaLaSerie)
                    || !await PuedeEditarParticipantes(id, dto)) return Forbid();
                var resultado =
                    await RegistrarCambioConUsuario(() => repositorio.ActualizarTurno(id, dto));

                if (!resultado)
                {
                    return NotFound(
                        new RespuestaDTO
                        {
                            mensaje =
                                "No encontramos el turno que querés actualizar."
                        }
                    );
                }

                var mensaje = dto.ModificarTodaLaSerie
                    ? "Los turnos futuros de la serie se actualizaron correctamente."
                    : "El turno se actualizó correctamente.";

                return Ok(
                    new RespuestaDTO
                    {
                        mensaje = mensaje
                    }
                );
            }
            catch (ApplicationException ex)
            {
                return BadRequest(
                    new RespuestaDTO
                    {
                        mensaje = ex.Message
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "actualizar el turno",
                    "No pudimos guardar los cambios del turno. " +
                    "Intentá nuevamente."
                );
            }
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] TurnoDTO dto)
        {
            try
            {
                if (!await PuedeGestionarProfesionales(dto)) return Forbid();
                var id =
                    await repositorio.InsertarTurno(dto);

                return Ok(id);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(
                    new RespuestaDTO
                    {
                        mensaje = ex.Message
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "crear el turno",
                    "No pudimos crear el turno en este momento. " +
                    "Intentá nuevamente."
                );
            }
        }

        [HttpGet("{id:int}/reprogramacion/horarios")]
        public async Task<ActionResult<List<HorarioTurnoDTO>>> GetHorariosReprogramacion(int id, DateOnly fecha, TimeOnly? hora = null, int? consultorioDestinoId = null)
        {
            try
            {
                if (!await PuedeGestionarTurno(id))
                    return NotFound();

                var horarios = await repositorio.HorariosReprogramacion(id, fecha, hora, consultorioDestinoId);
                await OcultarParticipantesDeConflictos(horarios);
                return Ok(horarios);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "consultar la reprogramación",
                    "No pudimos consultar los horarios disponibles. Intentá nuevamente.");
            }
        }

        [HttpPut("{id:int}/reprogramacion")]
        public async Task<ActionResult<DateTime>> Reprogramar(int id, TurnoReprogramacionDTO cambio)
        {
            try
            {
                if (!await PuedeGestionarTurno(id))
                    return NotFound();

                var fin = await repositorio.ReprogramarTurno(id, cambio);
                if (fin is null)
                    return Conflict(new RespuestaDTO { mensaje = "El turno ya no está reservado." });

                return Ok(fin.Value);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "reprogramar el turno",
                    "No pudimos reprogramar el turno. Volvé a consultar los horarios.");
            }
        }

        [HttpGet("Disponibles")]
        public async Task<ActionResult<List<string>>> GetDisponibles(
            DateOnly fecha,
            int tipoTurnoId,
            int consultorioId,
            [FromQuery] List<int>? profesionalIds = null,
            [FromQuery] List<int>? pacienteIds = null,
            int? turnoIdExcluir = null,
            [FromQuery] int intervaloMinutos = 5
        )
        {
            try
            {
                if (!await PuedeConsultarDisponibilidad(profesionalIds ?? [], turnoIdExcluir))
                    return Forbid();
                var horarios =
                    await repositorio.HorariosDisponibles(
                        fecha,
                        tipoTurnoId,
                        consultorioId,
                        profesionalIds,
                        pacienteIds,
                        turnoIdExcluir,
                        intervaloMinutos
                    );

                var lista = horarios
                    .Select(hora =>
                        hora.ToString("HH:mm")
                    )
                    .ToList();

                return Ok(lista);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(
                    new RespuestaDTO
                    {
                        mensaje = ex.Message
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "consultar los horarios disponibles",
                    "No pudimos consultar los horarios disponibles. " +
                    "Intentá nuevamente."
                );
            }
        }

        [HttpGet("ProximosHuecos")]
        public async Task<ActionResult<List<HuecoTurnoDTO>>> GetProximosHuecos(
            DateOnly fecha, int tipoTurnoId, int consultorioId,
            [FromQuery] List<int> profesionalIds, [FromQuery] List<int> pacienteIds, int? turnoIdExcluir = null, string? franja = null, TimeOnly? horaReferencia = null)
        {
            try
            {
                if (!await PuedeConsultarDisponibilidad(profesionalIds, turnoIdExcluir))
                    return Forbid();

                return Ok(await repositorio.BuscarProximosHuecos(fecha, tipoTurnoId,
                    profesionalIds, pacienteIds, consultorioId, turnoIdExcluir, franja, horaReferencia));
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "buscar los próximos huecos",
                    "No pudimos buscar horarios. Intentá nuevamente.");
            }
        }

        [HttpGet("{id:int}/reprogramacion/proximos-huecos")]
        public async Task<ActionResult<List<HuecoTurnoDTO>>> GetHuecosReprogramacion(
            int id, DateOnly fecha, int? consultorioDestinoId, string? franja = null, TimeOnly? horaReferencia = null)
        {
            try
            {
                if (!await PuedeGestionarTurno(id))
                    return NotFound();

                return Ok(await repositorio.BuscarHuecosReprogramacion(id, fecha, consultorioDestinoId, franja, horaReferencia));
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "buscar los próximos huecos",
                    "No pudimos buscar horarios. Intentá nuevamente.");
            }
        }

        [HttpGet("{id:int}/horarios-serie")]
        public async Task<ActionResult<List<HorarioTurnoDTO>>> GetHorariosSerie(int id, int tipoTurnoId, int consultorioId,
            [FromQuery] List<int>? profesionalIds = null, [FromQuery] List<int>? pacienteIds = null,
            [FromQuery] int intervaloMinutos = 30, [FromQuery] TimeOnly? hora = null)
        {
            try
            {
                if (!await PuedeGestionarTurno(id, serie: true) ||
                    !await PuedeGestionarProfesionales(profesionalIds ?? []))
                    return Forbid();
                var horarios = await repositorio.HorariosSerie(id, tipoTurnoId, consultorioId,
                    profesionalIds ?? [], pacienteIds ?? [], intervaloMinutos, hora);
                await OcultarParticipantesDeConflictos(horarios);
                return Ok(horarios);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "consultar horarios de la serie",
                    "No pudimos consultar los horarios de la serie. Intentá nuevamente.");
            }
        }

        [HttpGet("Horarios")]
        public async Task<ActionResult<List<HorarioTurnoDTO>>> GetHorarios(
            DateOnly fecha,
            int tipoTurnoId,
            int consultorioId,
            [FromQuery] List<int>? profesionalIds = null,
            [FromQuery] List<int>? pacienteIds = null,
            int? turnoIdExcluir = null,
            [FromQuery] int intervaloMinutos = 5,
            [FromQuery] TimeOnly? hora = null,
            [FromQuery] bool soloFuturos = false
        )
        {
            try
            {
                if (!await PuedeConsultarDisponibilidad(profesionalIds ?? [], turnoIdExcluir))
                    return Forbid();
                var horarios =
                    await repositorio.HorariosConOcupacion(
                        fecha,
                        tipoTurnoId,
                        consultorioId,
                        profesionalIds,
                        pacienteIds,
                        turnoIdExcluir,
                        intervaloMinutos,
                        hora,
                        soloFuturos
                    );

                await OcultarParticipantesDeConflictos(horarios);
                return Ok(horarios);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(
                    new RespuestaDTO
                    {
                        mensaje = ex.Message
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "consultar los horarios disponibles",
                    "No pudimos consultar los horarios disponibles. " +
                    "Intentá nuevamente."
                );
            }
        }

        private async Task OcultarParticipantesDeConflictos(List<HorarioTurnoDTO> horarios)
        {
            if (!AlcanceProfesional.TieneAccesoCompleto(User))
            {
                var ids = horarios.SelectMany(h => h.Conflictos).Select(c => c.TurnoId).Distinct().ToArray();
                var permitidos = (await TurnosPermitidos(incluirMixtos: true).Where(t => ids.Contains(t.Id))
                    .Select(t => t.Id).ToListAsync()).ToHashSet();
                foreach (var conflicto in horarios.SelectMany(h => h.Conflictos)
                    .Where(c => !permitidos.Contains(c.TurnoId)))
                {
                    conflicto.TurnoId = 0;
                    conflicto.Profesionales.Clear();
                    conflicto.Pacientes.Clear();
                }
            }
        }

        [HttpGet("VerificarDisponibilidad")]
        public async Task<ActionResult<bool>> VerificarDisponibilidad(
            DateOnly fecha,
            TimeOnly hora,
            int tipoTurnoId,
            int consultorioId,
            [FromQuery] List<int>? profesionalIds = null,
            [FromQuery] List<int>? pacienteIds = null,
            int? turnoIdExcluir = null
        )
        {
            try
            {
                if (!await PuedeConsultarDisponibilidad(profesionalIds ?? [], turnoIdExcluir))
                    return Forbid();
                var disponible = await repositorio.EsHorarioDisponible(
                    fecha,
                    hora,
                    tipoTurnoId,
                    consultorioId,
                    profesionalIds,
                    pacienteIds,
                    turnoIdExcluir
                );

                return Ok(disponible);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(
                    new RespuestaDTO
                    {
                        mensaje = ex.Message
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "verificar disponibilidad del horario",
                    "No pudimos verificar el horario. Intentá nuevamente."
                );
            }
        }
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await PuedeGestionarTurno(id, incluirMixtos: false)) return Forbid();
                var resultado =
                    await repositorio.DeleteTurno(id);

                if (!resultado)
                {
                    return NotFound(
                        new RespuestaDTO
                        {
                            mensaje =
                                "No encontramos el turno que querés eliminar."
                        }
                    );
                }

                return Ok(
                    new RespuestaDTO
                    {
                        mensaje =
                            "El turno se eliminó correctamente."
                    }
                );
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "eliminar el turno",
                    "No pudimos eliminar el turno en este momento. " +
                    "Intentá nuevamente."
                );
            }
        }

        private ObjectResult ErrorInterno(Exception exception, string operacion, string mensaje)
        {
            logger.LogError(
                exception,
                "Error inesperado al {Operacion}.",
                operacion
            );

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new RespuestaDTO
                {
                    mensaje = mensaje
                }
            );
        }

        [HttpPut("{id:int}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] CentroSenderos_2026_Shared.Enum.EnumEstadoTurno estado, [FromQuery] bool confirmarSobrescritura = false)
        {
            try
            {
                if (!await PuedeGestionarTurno(id)) return Forbid();
                var actualizado = await RegistrarCambioConUsuario(() => confirmarSobrescritura
                    ? repositorio.CambiarEstadoTurno(id, estado, true)
                    : repositorio.CambiarEstadoTurno(id, estado));

                if (!actualizado)
                {
                    return NotFound(new RespuestaDTO
                    {
                        mensaje = "No encontramos el turno solicitado."
                    });
                }

                return Ok(new RespuestaDTO
                {
                    mensaje = "El estado del turno se actualizó correctamente."
                });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "cambiar el estado del turno",
                    "No pudimos actualizar el estado. Intentá nuevamente."
                );
            }
        }

        [HttpPut("{id:int}/cancelar")]
        public async Task<IActionResult> CancelarTurnos(int id, [FromQuery] bool cancelarSiguientes = false)
        {
            try
            {
                if (!await PuedeGestionarTurno(id, cancelarSiguientes, incluirMixtos: false)) return Forbid();
                var cantidadCancelada = await repositorio.CancelarTurnos(
                    id,
                    cancelarSiguientes
                );

                var mensaje = cantidadCancelada == 1
                    ? "Se canceló 1 turno correctamente."
                    : $"Se cancelaron {cantidadCancelada} turnos correctamente.";

                return Ok(new RespuestaDTO
                {
                    mensaje = mensaje
                });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "cancelar turnos",
                    "No pudimos cancelar los turnos. Intentá nuevamente."
                );
            }
        }

        [HttpPut("{turnoId:int}/asistencias-pendientes")]
        public async Task<IActionResult> RegistrarAsistenciasPendientes(int turnoId, [FromBody] int[] pacientesEsperados)
        {
            try
            {
                if (!await PuedeGestionarTurno(turnoId)) return Forbid();
                if (pacientesEsperados is null || pacientesEsperados.Length == 0)
                    return BadRequest(new RespuestaDTO { mensaje = "No hay asistencias pendientes para registrar." });
                var actualizado = await RegistrarCambioConUsuario(() =>
                    repositorio.RegistrarAsistenciasPendientes(turnoId, pacientesEsperados));
                if (!actualizado) return NotFound();
                return Ok(new RespuestaDTO { mensaje = "Asistencias pendientes registradas." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return ErrorInterno(ex, "registrar asistencias pendientes",
                    "No pudimos guardar las asistencias. Intentá nuevamente.");
            }
        }

        [HttpPut("{turnoId:int}/pacientes/{pacienteId:int}/asistencia")]
        public async Task<IActionResult> CambiarAsistenciaPaciente(int turnoId, int pacienteId, [FromBody] TurnoPacienteAsistenciaDTO dto)
        {
            try
            {
                if (!await PuedeGestionarTurno(turnoId)) return Forbid();
                var actualizado = await RegistrarCambioConUsuario(() => repositorio.CambiarAsistenciaPaciente(
                    turnoId,
                    pacienteId,
                    dto.Asistencia
                ));

                if (!actualizado)
                {
                    return NotFound(new RespuestaDTO
                    {
                        mensaje =
                            "No encontramos al paciente asignado a ese turno."
                    });
                }

                return Ok(new RespuestaDTO
                {
                    mensaje = "La asistencia se actualizó correctamente."
                });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new RespuestaDTO
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                return ErrorInterno(
                    ex,
                    "actualizar la asistencia del paciente",
                    "No pudimos guardar la asistencia. Intentá nuevamente."
                );
            }
        }
    }
}
