using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CentroSenderos_2026_BD;
using CentroSenderos_2026_BD.Datos.Entity;
using CentroSenderos_2026_Shared.DTO;
using CentroSenderos_2026_Shared.Enum;
using CentroSenderos_2026_Shared.Recurrencias;
using CentroSenderos_2026_Shared.Reglas;
using Microsoft.EntityFrameworkCore;
using Modelado2025_1Repositorio.Repositorios;

namespace CentroSenderos_2026_Repositorio.Repositorios
{
    public class TurnoRepositorio :
        Repositorio<Turno>,
        ITurnoRepositorio
    {
        private readonly ApplicationDbContext context;

        public TurnoRepositorio(ApplicationDbContext context)
            : base(context)
        {
            this.context = context;
        }

        public async Task<TurnoDTO?> SelectPorId(int id)
        {
            var turno = await context.Turnos
                .Include(t => t.SerieTurno)
                .Include(t => t.TurnoProfesionales)
                    .ThenInclude(tp => tp.Profesionales)
                .Include(t => t.TurnoPacientes)
                    .ThenInclude(tp => tp.Pacientes)
                .Include(t => t.TurnoTipoPrestaciones)
                .Where(t => t.Id == id)
                .Select(t => new TurnoDTO
                {
                    Id = t.Id,
                    Fecha = t.FechaInicio.Date,

                    Hora = TimeOnly.FromDateTime(
                        t.FechaInicio
                    ),

                    FechaFin = t.FechaFin,
                    EstadoTurno = t.EstadoTurno,
                    TipoTurnoId = t.TipoTurnoId,
                    TipoConsultorioId = t.TipoConsultorioId,
                    SerieTurnoId = t.SerieTurnoId,

                    FrecuenciaRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.Frecuencia
                        : EnumFrecuenciaRecurrenciaTurno.noRepite,

                    IntervaloRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.Intervalo
                        : 1,

                    UnidadRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.UnidadPersonalizada
                        : null,

                    FechaHastaRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.FechaHasta
                        : null,

                    // Compatibilidad con el frontend anterior.
                    ProfesionalId = t.TurnoProfesionales
                        .Select(tp => tp.ProfesionalId)
                        .FirstOrDefault(),

                    NombreProfesional = t.TurnoProfesionales
                        .Select(tp => tp.Profesionales!.Nombre)
                        .FirstOrDefault(),

                    PacienteId = t.TurnoPacientes
                        .Select(tp => tp.PacienteId)
                        .FirstOrDefault(),

                    NombrePaciente = t.TurnoPacientes
                        .Select(tp => tp.Pacientes!.Nombre)
                        .FirstOrDefault(),

                    ProfesionalIds = t.TurnoProfesionales
                        .Select(tp => tp.ProfesionalId)
                        .ToList(),

                    PacienteIds = t.TurnoPacientes
                        .Select(tp => tp.PacienteId)
                        .ToList(),

                    TipoPrestacionIds = t.TurnoTipoPrestaciones
                        .Where(relacion =>
                            relacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                        )
                        .Select(relacion => relacion.TipoPrestacionId)
                        .ToList(),

                    ProfesionalPrestaciones = t.TurnoTipoPrestaciones
                        .Where(relacion =>
                            relacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                        )
                        .Select(relacion =>
                            new TurnoProfesionalPrestacionDTO
                            {
                                ProfesionalId = relacion.ProfesionalId,

                                NombreProfesional =
                                    relacion.Profesionales != null
                                        ? relacion.Profesionales.Nombre
                                        : "Sin profesional",

                                TipoAreaId = relacion.TipoPrestaciones!.TipoAreaId,
                                NombreTipoArea = relacion.TipoPrestaciones.TipoArea != null
                                    ? relacion.TipoPrestaciones.TipoArea.Tipo
                                    : null,

                                TipoPrestacionId = relacion.TipoPrestacionId,

                                NombreTipoPrestacion =
                                    relacion.TipoPrestaciones != null
                                        ? relacion.TipoPrestaciones.Tipo
                                        : "Sin prestación"
                            }
                        )
                        .ToList(),

                    PacientesDetalle = t.TurnoPacientes
                        .OrderBy(relacion => relacion.Pacientes!.Nombre)
                        .Select(relacion => new TurnoPacienteDetalleDTO
                        {
                            PacienteId = relacion.PacienteId,

                            NombrePaciente = relacion.Pacientes != null
                                ? relacion.Pacientes.Nombre
                                : "Paciente",

                            TipoObraSocialId = relacion.TipoObraSocialId,
                            NombreObraSocial = relacion.NombreObraSocial,
                            NombreDiagnostico =
                            relacion.Pacientes != null &&
                            relacion.Pacientes.TipoDiagnosticos != null
                                ? relacion.Pacientes.TipoDiagnosticos.Tipo
                                : null,
                            AsistenciaProtegida = context.DetalleLiquidacionTurnos.Any(dt =>
                                dt.TurnoId == t.Id &&
                                dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                dt.DetalleLiquidacion != null &&
                                dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                dt.DetalleLiquidacion.Liquidaciones != null &&
                                dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                (dt.PacienteId == null || dt.PacienteId == relacion.PacienteId))
                                || (t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo
                                    && !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.Liquidacion.ProfesionalId))
                                || (t.DetalleLiquidacion != null &&
                                    t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    t.DetalleLiquidacion.Liquidaciones != null &&
                                    t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo
                                    && !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.DetalleLiquidacion.Liquidaciones.ProfesionalId)),
                            Asistencia = relacion.Asistencia
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (turno is not null)
            {
                var vinculos = await ObtenerLiquidacionesVinculadasPorTurnosAsync(new[] { id });
                if (vinculos.TryGetValue(id, out var liqs))
                    turno.LiquidacionesVinculadas = liqs;
            }

            return turno;
        }

        public Task<List<TurnoListadoDTO>> SelectListaTurnos() => SelectListaTurnos(null);

        public async Task<List<TurnoListadoDTO>> SelectListaTurnos(int[]? idsPermitidos)
        {
            var lista = await context.Turnos
                .Include(t => t.TipoTurnos)
                .Include(t => t.TipoConsultorios)
                .Include(t => t.SerieTurno)
                .Include(t => t.TurnoProfesionales)
                    .ThenInclude(tp => tp.Profesionales)
                .Include(t => t.TurnoPacientes)
                    .ThenInclude(tp => tp.Pacientes)
                .Include(t => t.TurnoTipoPrestaciones)
                    .ThenInclude(tp => tp.TipoPrestaciones)
                .Where(t =>
                    t.EstadoRegistro == EnumEstadoRegistro.activo &&
                    (idsPermitidos == null || idsPermitidos.Contains(t.Id))
                )
                .Select(t => new TurnoListadoDTO
                {
                    Id = t.Id,
                    FechaInicio = t.FechaInicio,
                    FechaFin = t.FechaFin,
                    EstadoTurno = t.EstadoTurno,
                    TipoTurnoId = t.TipoTurnoId,

                    NombreTipoTurno = t.TipoTurnos != null
                        ? t.TipoTurnos.Tipo
                        : "Sin tipo",

                    TipoConsultorioId = t.TipoConsultorioId,

                    NombreTipoConsultorio = t.TipoConsultorios != null
                        ? t.TipoConsultorios.Tipo
                        : string.Empty,

                    SerieTurnoId = t.SerieTurnoId,

                    FrecuenciaRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.Frecuencia
                        : EnumFrecuenciaRecurrenciaTurno.noRepite,

                    IntervaloRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.Intervalo
                        : 1,

                    UnidadRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.UnidadPersonalizada
                        : null,

                    FechaHastaRecurrencia = t.SerieTurno != null
                        ? t.SerieTurno.FechaHasta
                        : null,

                    // Compatibilidad con el frontend anterior.
                    ProfesionalId = t.TurnoProfesionales
                        .Select(tp => tp.ProfesionalId)
                        .FirstOrDefault(),

                    NombreProfesional = t.TurnoProfesionales
                        .Select(tp => tp.Profesionales!.Nombre)
                        .FirstOrDefault(),

                    PacienteId = t.TurnoPacientes
                        .Select(tp => tp.PacienteId)
                        .FirstOrDefault(),

                    NombrePaciente = t.TurnoPacientes
                        .Select(tp => tp.Pacientes!.Nombre)
                        .FirstOrDefault(),

                    ProfesionalIds = t.TurnoProfesionales
                        .OrderBy(tp => tp.Profesionales!.Nombre)
                        .Select(tp => tp.ProfesionalId)
                        .ToList(),

                    NombresProfesionales = t.TurnoProfesionales
                        .OrderBy(tp => tp.Profesionales!.Nombre)
                        .Select(tp => tp.Profesionales!.Nombre)
                        .ToList(),

                    PacienteIds = t.TurnoPacientes
                        .OrderBy(tp => tp.Pacientes!.Nombre)
                        .Select(tp => tp.PacienteId)
                        .ToList(),

                    NombresPacientes = t.TurnoPacientes
                        .OrderBy(tp => tp.Pacientes!.Nombre)
                        .Select(tp => tp.Pacientes!.Nombre)
                        .ToList(),

                    TipoPrestacionIds = t.TurnoTipoPrestaciones
                        .Where(relacion =>
                            relacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                        )
                        .OrderBy(relacion =>
                            relacion.TipoPrestaciones!.Tipo
                        )
                        .Select(relacion => relacion.TipoPrestacionId)
                        .ToList(),

                    NombresTipoPrestaciones = t.TurnoTipoPrestaciones
                        .Where(relacion =>
                            relacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                        )
                        .OrderBy(relacion =>
                            relacion.TipoPrestaciones!.Tipo
                        )
                        .Select(relacion =>
                            relacion.TipoPrestaciones!.Tipo
                        )
                        .ToList(),

                    // Cada prestación conserva su profesional.
                    ProfesionalPrestaciones = t.TurnoTipoPrestaciones
                        .Where(relacion =>
                            relacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                        )
                        .OrderBy(relacion =>
                            relacion.Profesionales!.Nombre
                        )
                        .Select(relacion =>
                            new TurnoProfesionalPrestacionDTO
                            {
                                ProfesionalId = relacion.ProfesionalId,

                                NombreProfesional =
                                    relacion.Profesionales != null
                                        ? relacion.Profesionales.Nombre
                                        : "Sin profesional",

                                TipoAreaId = relacion.TipoPrestaciones!.TipoAreaId,
                                NombreTipoArea = relacion.TipoPrestaciones.TipoArea != null
                                    ? relacion.TipoPrestaciones.TipoArea.Tipo
                                    : null,

                                TipoPrestacionId = relacion.TipoPrestacionId,

                                NombreTipoPrestacion =
                                    relacion.TipoPrestaciones != null
                                        ? relacion.TipoPrestaciones.Tipo
                                        : "Sin prestación"
                            }
                        )
                        .ToList(),

                    PacientesDetalle = t.TurnoPacientes
                        .OrderBy(relacion => relacion.Pacientes!.Nombre)
                        .Select(relacion => new TurnoPacienteDetalleDTO
                        {
                            PacienteId = relacion.PacienteId,

                            NombrePaciente = relacion.Pacientes != null
                                ? relacion.Pacientes.Nombre
                                : "Paciente",

                            TipoObraSocialId = relacion.TipoObraSocialId,
                            NombreObraSocial = relacion.NombreObraSocial,
                            NombreDiagnostico =
                            relacion.Pacientes != null &&
                            relacion.Pacientes.TipoDiagnosticos != null
                                ? relacion.Pacientes.TipoDiagnosticos.Tipo
                                : null,
                            AsistenciaProtegida = context.DetalleLiquidacionTurnos.Any(dt =>
                                dt.TurnoId == t.Id &&
                                dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                dt.DetalleLiquidacion != null &&
                                dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                dt.DetalleLiquidacion.Liquidaciones != null &&
                                dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                (dt.PacienteId == null || dt.PacienteId == relacion.PacienteId))
                                || (t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo
                                    && !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.Liquidacion.ProfesionalId))
                                || (t.DetalleLiquidacion != null &&
                                    t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    t.DetalleLiquidacion.Liquidaciones != null &&
                                    t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo
                                    && !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.DetalleLiquidacion.Liquidaciones.ProfesionalId)),
                            Asistencia = relacion.Asistencia
                        })
                        .ToList()
                })
                .ToListAsync();

            if (lista.Count > 0)
            {
                var ids = lista.Select(t => t.Id).ToArray();
                var vinculos = await ObtenerLiquidacionesVinculadasPorTurnosAsync(ids);
                foreach (var item in lista)
                {
                    if (vinculos.TryGetValue(item.Id, out var liqs))
                        item.LiquidacionesVinculadas = liqs;
                }
            }

            return lista;
        }

        private async Task<Dictionary<int, List<TurnoLiquidacionVinculoDTO>>> ObtenerLiquidacionesVinculadasPorTurnosAsync(int[] turnoIds)
        {
            var resultado = new Dictionary<int, List<TurnoLiquidacionVinculoDTO>>();
            if (turnoIds == null || turnoIds.Length == 0)
                return resultado;

            var porTablaIntermedia = await context.DetalleLiquidacionTurnos
                .AsNoTracking()
                .Where(dt =>
                    turnoIds.Contains(dt.TurnoId) &&
                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                    dt.DetalleLiquidacion != null &&
                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                    dt.DetalleLiquidacion.Liquidaciones != null &&
                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo)
                .Select(dt => new
                {
                    dt.TurnoId,
                    LiquidacionId = dt.DetalleLiquidacion!.LiquidacionId,
                    DetalleLiquidacionId = dt.DetalleLiquidacionId,
                    NumeroLiquidacion = dt.DetalleLiquidacion.Liquidaciones!.NumeroLiquidacion,
                    dt.PacienteId
                })
                .ToListAsync();

            foreach (var v in porTablaIntermedia)
            {
                if (!resultado.TryGetValue(v.TurnoId, out var lista))
                {
                    lista = new List<TurnoLiquidacionVinculoDTO>();
                    resultado[v.TurnoId] = lista;
                }

                if (!lista.Any(x => x.LiquidacionId == v.LiquidacionId && x.DetalleLiquidacionId == v.DetalleLiquidacionId))
                {
                    lista.Add(new TurnoLiquidacionVinculoDTO
                    {
                        LiquidacionId = v.LiquidacionId,
                        DetalleLiquidacionId = v.DetalleLiquidacionId,
                        NumeroLiquidacion = v.NumeroLiquidacion ?? string.Empty,
                        PacienteId = v.PacienteId
                    });
                }
            }

            var porLegado = await context.Turnos
                .AsNoTracking()
                .Where(t => turnoIds.Contains(t.Id) && (t.DetalleLiquidacionId != null || t.LiquidacionId != null))
                .Select(t => new
                {
                    t.Id,
                    DetalleId = t.DetalleLiquidacion != null && t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo
                        ? (int?)t.DetalleLiquidacion.Id
                        : null,
                    DetalleLiqId = t.DetalleLiquidacion != null && t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                   t.DetalleLiquidacion.Liquidaciones != null && t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo
                        ? (int?)t.DetalleLiquidacion.Liquidaciones.Id
                        : null,
                    DetalleNumLiq = t.DetalleLiquidacion != null && t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    t.DetalleLiquidacion.Liquidaciones != null && t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo
                        ? t.DetalleLiquidacion.Liquidaciones.NumeroLiquidacion
                        : null,
                    DetallePacId = t.DetalleLiquidacion != null ? t.DetalleLiquidacion.PacienteId : null,
                    LiqId = t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo
                        ? (int?)t.Liquidacion.Id
                        : null,
                    LiqNum = t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo
                        ? t.Liquidacion.NumeroLiquidacion
                        : null
                })
                .ToListAsync();

            foreach (var item in porLegado)
            {
                int? liqId = item.DetalleLiqId ?? item.LiqId;
                string? numLiq = !string.IsNullOrWhiteSpace(item.DetalleNumLiq) ? item.DetalleNumLiq : item.LiqNum;
                int detId = item.DetalleId ?? 0;

                if (!liqId.HasValue || string.IsNullOrWhiteSpace(numLiq))
                    continue;

                if (!resultado.TryGetValue(item.Id, out var lista))
                {
                    lista = new List<TurnoLiquidacionVinculoDTO>();
                    resultado[item.Id] = lista;
                }

                if (!lista.Any(x => x.LiquidacionId == liqId.Value && (x.DetalleLiquidacionId == detId || detId == 0)))
                {
                    lista.Add(new TurnoLiquidacionVinculoDTO
                    {
                        LiquidacionId = liqId.Value,
                        DetalleLiquidacionId = detId,
                        NumeroLiquidacion = numLiq,
                        PacienteId = item.DetallePacId
                    });
                }
            }

            foreach (var entry in resultado)
            {
                entry.Value.Sort((a, b) =>
                {
                    int cmp = a.LiquidacionId.CompareTo(b.LiquidacionId);
                    return cmp != 0 ? cmp : a.DetalleLiquidacionId.CompareTo(b.DetalleLiquidacionId);
                });
            }

            return resultado;
        }

        public async Task<int> InsertarTurno(TurnoDTO dto)
        {
            if (dto.Hora == TimeOnly.MinValue)
            {
                throw new ApplicationException(
                    "Seleccioná un horario válido."
                );
            }

            if (dto.TipoTurnoId <= 0)
            {
                throw new ApplicationException(
                    "Seleccioná un tipo de turno válido."
                );
            }

            if (dto.TipoConsultorioId <= 0)
            {
                throw new ApplicationException(
                    "Seleccioná un consultorio válido."
                );
            }

            var profesionalIds = dto.ProfesionalIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var pacienteIds = dto.PacienteIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var profesionalPrestaciones = dto.ProfesionalPrestaciones
                .Where(seleccion =>
                    seleccion.ProfesionalId > 0 &&
                    seleccion.TipoPrestacionId > 0
                )
                .GroupBy(seleccion => seleccion.ProfesionalId)
                .Select(grupo => grupo.First())
                .ToList();

            var tipoPrestacionIds = profesionalPrestaciones
                .Select(seleccion => seleccion.TipoPrestacionId)
                .Distinct()
                .ToList();

            // Compatibilidad temporal con el frontend anterior.
            if (profesionalIds.Count == 0 && dto.ProfesionalId > 0)
            {
                profesionalIds.Add(dto.ProfesionalId);
            }

            if (pacienteIds.Count == 0 && dto.PacienteId > 0)
            {
                pacienteIds.Add(dto.PacienteId);
            }

            if (profesionalIds.Count == 0)
            {
                throw new ApplicationException(
                    "Seleccioná al menos un profesional."
                );
            }

            var tipoTurno = await context.TipoTurnos
                .FirstOrDefaultAsync(tipo =>
                    tipo.Id == dto.TipoTurnoId
                );

            if (tipoTurno is null)
            {
                throw new ApplicationException(
                    "El tipo de turno seleccionado ya no está disponible. " +
                    "Elegí otro e intentá nuevamente."
                );
            }

            var errorPacientes = ReglasTurno.ErrorCantidadPacientes(
                tipoTurno.Tipo, tipoTurno.RequierePacientes, pacienteIds.Count);
            if (errorPacientes is not null)
            {
                throw new ApplicationException(errorPacientes);
            }

            if (profesionalPrestaciones.Count != profesionalIds.Count)
            {
                throw new ApplicationException(
                    "Seleccioná una prestación para cada profesional."
                );
            }

            var profesionalesConPrestacion = profesionalPrestaciones
                .Select(seleccion => seleccion.ProfesionalId)
                .OrderBy(id => id)
                .ToList();

            var profesionalesSeleccionados = profesionalIds
                .OrderBy(id => id)
                .ToList();

            if (!profesionalesConPrestacion.SequenceEqual(
                profesionalesSeleccionados))
            {
                throw new ApplicationException(
                    "Revisá las prestaciones seleccionadas. " +
                    "Cada prestación debe corresponder a su profesional."
                );
            }

            var relacionesProfesionalPrestacion =
                await context.ProfesionalTipoPrestaciones
                    .Where(relacion =>
                        profesionalIds.Contains(relacion.ProfesionalId) &&
                        tipoPrestacionIds.Contains(relacion.TipoPrestacionId) &&
                        relacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                        relacion.Profesional.EstadoRegistro ==
                            EnumEstadoRegistro.activo &&
                        relacion.TipoPrestacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                    )
                    .Select(relacion => new
                    {
                        relacion.ProfesionalId,
                        relacion.TipoPrestacionId
                    })
                    .ToListAsync();

            var relacionesValidas = relacionesProfesionalPrestacion
                .Select(relacion => (
                    relacion.ProfesionalId,
                    relacion.TipoPrestacionId
                ))
                .ToHashSet();

            var existeSeleccionInvalida = profesionalPrestaciones
                .Any(seleccion =>
                    !relacionesValidas.Contains((
                        seleccion.ProfesionalId,
                        seleccion.TipoPrestacionId
                    ))
                );

            if (existeSeleccionInvalida)
            {
                throw new ApplicationException(
                    "La prestación seleccionada no está asignada al profesional. " +
                    "Elegí otra prestación."
                );
            }

            var fechasRecurrencia = CalculadorRecurrenciaTurno
                .CalcularFechas(
                    dto.Fecha,
                    dto.FrecuenciaRecurrencia,
                    dto.FechaHastaRecurrencia,
                    dto.IntervaloRecurrencia,
                    dto.UnidadRecurrencia
                );

            var fechasInicioUtc = fechasRecurrencia
                .Select(fecha =>
                    DateTime.SpecifyKind(
                        DateOnly.FromDateTime(fecha).ToDateTime(dto.Hora),
                        DateTimeKind.Utc
                    )
                )
                .ToList();

            var tipoTurnoId = tipoTurno.Id;
            var duracionMinutos = tipoTurno.DuracionMinutos;
            var primeraFechaInicio = fechasInicioUtc.Min();

            var ultimaFechaFin = fechasInicioUtc
                .Max()
                .AddMinutes(duracionMinutos);

            var turnosDelConsultorio = await context.Turnos
                .Where(turno =>
                    turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                    turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                    turno.TipoConsultorioId == dto.TipoConsultorioId &&
                    turno.FechaInicio < ultimaFechaFin &&
                    turno.FechaFin > primeraFechaInicio
                )
                .Select(turno => new
                {
                    turno.FechaInicio,
                    turno.FechaFin,

                    NombreConsultorio = turno.TipoConsultorios != null
                        ? turno.TipoConsultorios.Tipo
                        : "Consultorio"
                })
                .ToListAsync();

            var conflictosConsultorio = turnosDelConsultorio
                .Where(turnoExistente =>
                    fechasInicioUtc.Any(nuevaFechaInicio =>
                        turnoExistente.FechaInicio <
                            nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                        turnoExistente.FechaFin > nuevaFechaInicio
                    )
                )
                .ToList();

            if (conflictosConsultorio.Count > 0)
            {
                var nombreConsultorio =
                    conflictosConsultorio[0].NombreConsultorio;

                var horariosTexto = string.Join(
                    ", ",
                    conflictosConsultorio.Select(conflicto =>
                        $"{conflicto.FechaInicio:dd/MM/yyyy} " +
                        $"de {conflicto.FechaInicio:HH:mm} " +
                        $"a {conflicto.FechaFin:HH:mm}"
                    )
                );

                throw new ApplicationException(
                    $"El consultorio \"{nombreConsultorio}\" " +
                    "ya está ocupado en estos horarios: " +
                    $"{horariosTexto}."
                );
            }

            var turnosDeProfesionales = await context.Turnos
                .Where(turno =>
                    turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                    turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                    turno.FechaInicio < ultimaFechaFin &&
                    turno.FechaFin > primeraFechaInicio
                )
                .SelectMany(
                    turno => turno.TurnoProfesionales
                        .Where(relacion =>
                            profesionalIds.Contains(relacion.ProfesionalId)
                        ),
                    (turno, relacion) => new
                    {
                        turno.FechaInicio,
                        turno.FechaFin,

                        NombreProfesional = relacion.Profesionales != null
                            ? relacion.Profesionales.Nombre
                            : "Profesional"
                    }
                )
                .ToListAsync();

            var conflictosProfesionales = turnosDeProfesionales
                .Where(turnoExistente =>
                    fechasInicioUtc.Any(nuevaFechaInicio =>
                        turnoExistente.FechaInicio <
                            nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                        turnoExistente.FechaFin > nuevaFechaInicio
                    )
                )
                .ToList();

            if (conflictosProfesionales.Count > 0)
            {
                var conflictosTexto = string.Join(
                    ", ",
                    conflictosProfesionales.Select(conflicto =>
                        $"\"{conflicto.NombreProfesional}\" " +
                        $"el {conflicto.FechaInicio:dd/MM/yyyy} " +
                        $"de {conflicto.FechaInicio:HH:mm} " +
                        $"a {conflicto.FechaFin:HH:mm}"
                    )
                );

                var inicioMensaje = conflictosProfesionales.Count == 1
                    ? "El profesional"
                    : "Los profesionales";

                var verbo = conflictosProfesionales.Count == 1
                    ? "ya tiene"
                    : "ya tienen";

                throw new ApplicationException(
                    $"{inicioMensaje} {conflictosTexto} " +
                    $"{verbo} un turno en ese horario."
                );
            }

            var turnosDePacientes = await context.Turnos
                .Where(turno =>
                    turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                    turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                    turno.FechaInicio < ultimaFechaFin &&
                    turno.FechaFin > primeraFechaInicio
                )
                .SelectMany(
                    turno => turno.TurnoPacientes
                        .Where(relacion =>
                            pacienteIds.Contains(relacion.PacienteId)
                        ),
                    (turno, relacion) => new
                    {
                        turno.FechaInicio,
                        turno.FechaFin,

                        NombrePaciente = relacion.Pacientes != null
                            ? relacion.Pacientes.Nombre
                            : "Paciente"
                    }
                )
                .ToListAsync();

            var conflictosPacientes = turnosDePacientes
                .Where(turnoExistente =>
                    fechasInicioUtc.Any(nuevaFechaInicio =>
                        turnoExistente.FechaInicio <
                            nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                        turnoExistente.FechaFin > nuevaFechaInicio
                    )
                )
                .ToList();

            if (conflictosPacientes.Count > 0)
            {
                var conflictosTexto = string.Join(
                    ", ",
                    conflictosPacientes.Select(conflicto =>
                        $"\"{conflicto.NombrePaciente}\" " +
                        $"el {conflicto.FechaInicio:dd/MM/yyyy} " +
                        $"de {conflicto.FechaInicio:HH:mm} " +
                        $"a {conflicto.FechaFin:HH:mm}"
                    )
                );

                var inicioMensaje = conflictosPacientes.Count == 1
                    ? "El paciente"
                    : "Los pacientes";

                var verbo = conflictosPacientes.Count == 1
                    ? "ya tiene"
                    : "ya tienen";

                throw new ApplicationException(
                    $"{inicioMensaje} {conflictosTexto} " +
                    $"{verbo} un turno en ese horario."
                );
            }

            var datosPacientes = await context.Pacientes
                .Where(paciente => pacienteIds.Contains(paciente.Id))
                .Select(paciente => new
                {
                    paciente.Id,
                    paciente.TipoObraSocialId,

                    NombreObraSocial = paciente.TipoObraSociales != null
                        ? paciente.TipoObraSociales.Tipo
                        : null
                })
                .ToDictionaryAsync(paciente => paciente.Id);

            if (datosPacientes.Count != pacienteIds.Count)
            {
                throw new ApplicationException(
                    "Uno de los pacientes seleccionados ya no está disponible. " +
                    "Actualizá la página e intentá nuevamente."
                );
            }

            await using var transaccion = await context.Database
                .BeginTransactionAsync();

            try
            {
                SerieTurno? serieTurno = null;

                var esRecurrente =
                    dto.FrecuenciaRecurrencia !=
                    EnumFrecuenciaRecurrenciaTurno.noRepite;

                if (esRecurrente)
                {
                    serieTurno = new SerieTurno
                    {
                        Frecuencia = dto.FrecuenciaRecurrencia,
                        Intervalo = dto.IntervaloRecurrencia,

                        UnidadPersonalizada =
                            dto.FrecuenciaRecurrencia ==
                            EnumFrecuenciaRecurrenciaTurno.personalizado
                                ? dto.UnidadRecurrencia
                                : null,

                        FechaInicio = DateTime.SpecifyKind(
                            dto.Fecha.Date,
                            DateTimeKind.Utc
                        ),

                        FechaHasta = DateTime.SpecifyKind(
                            dto.FechaHastaRecurrencia!.Value.Date,
                            DateTimeKind.Utc
                        ),

                        EstadoRegistro = EnumEstadoRegistro.activo
                    };

                    context.SeriesTurnos.Add(serieTurno);

                    await context.SaveChangesAsync();
                }

                var turnos = fechasInicioUtc
                    .Select(fechaInicio => new Turno
                    {
                        FechaInicio = fechaInicio,
                        FechaFin = fechaInicio.AddMinutes(duracionMinutos),
                        EstadoTurno = dto.EstadoTurno,
                        TipoTurnoId = tipoTurnoId,
                        TipoConsultorioId = dto.TipoConsultorioId,
                        SerieTurnoId = serieTurno?.Id,
                        EstadoRegistro = EnumEstadoRegistro.activo
                    })
                    .ToList();

                context.Turnos.AddRange(turnos);

                // Obtenemos los Id antes de crear las relaciones.
                await context.SaveChangesAsync();

                var relacionesProfesionales = turnos
                    .SelectMany(turno =>
                        profesionalIds.Select(profesionalId =>
                            new TurnoProfesional
                            {
                                TurnoId = turno.Id,
                                ProfesionalId = profesionalId
                            }
                        )
                    )
                    .ToList();

                var relacionesPacientes = turnos
                    .SelectMany(turno =>
                        pacienteIds.Select(pacienteId =>
                        {
                            var datosPaciente = datosPacientes[pacienteId];

                            return new TurnoPaciente
                            {
                                TurnoId = turno.Id,
                                PacienteId = pacienteId,
                                Asistencia = null,

                                TipoObraSocialId =
                                    datosPaciente.TipoObraSocialId,

                                NombreObraSocial =
                                    datosPaciente.NombreObraSocial,

                                EstadoRegistro = EnumEstadoRegistro.activo
                            };
                        })
                    )
                    .ToList();

                var relacionesPrestaciones = turnos
                    .SelectMany(turno =>
                        profesionalPrestaciones.Select(seleccion =>
                            new TurnoTipoPrestacion
                            {
                                TurnoId = turno.Id,
                                ProfesionalId = seleccion.ProfesionalId,
                                TipoPrestacionId = seleccion.TipoPrestacionId,
                                EstadoRegistro = EnumEstadoRegistro.activo
                            }
                        )
                    )
                    .ToList();

                context.AddRange(relacionesProfesionales);
                context.AddRange(relacionesPacientes);
                context.AddRange(relacionesPrestaciones);

                await context.SaveChangesAsync();
                await transaccion.CommitAsync();

                return turnos.First().Id;
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        }

        public async Task<List<HuecoTurnoDTO>> BuscarProximosHuecos(DateOnly fecha, int tipoTurnoId,
            List<int> profesionalIds, List<int> pacienteIds, int consultorioId, int? turnoIdExcluir = null, string? franja = null, TimeOnly? horaReferencia = null)
        {
            var tipo = await context.TipoTurnos.FirstOrDefaultAsync(t =>
                t.Id == tipoTurnoId && t.EstadoRegistro == EnumEstadoRegistro.activo);
            if (tipo is null || tipo.DuracionMinutos <= 0)
                throw new ApplicationException("Elegí un tipo de turno con una duración válida.");
            if (profesionalIds.Count == 0 || (tipo.RequierePacientes && pacienteIds.Count == 0))
                throw new ApplicationException("Seleccioná los participantes requeridos para buscar horarios.");

            return await BuscarHuecos(fecha, TimeSpan.FromMinutes(tipo.DuracionMinutos),
                consultorioId, profesionalIds, pacienteIds, turnoIdExcluir, franja, horaReferencia);
        }

        public async Task<List<HuecoTurnoDTO>> BuscarHuecosReprogramacion(int id, DateOnly fecha, int? consultorioDestinoId, string? franja = null, TimeOnly? horaReferencia = null)
        {
            var turno = await CargarTurnoParaReprogramar(id)
                ?? throw new ApplicationException("El turno ya no está reservado.");
            var consultorioId = consultorioDestinoId ?? turno.TipoConsultorioId;

            return await BuscarHuecos(fecha, turno.FechaFin - turno.FechaInicio, consultorioId,
                turno.TurnoProfesionales.Select(p => p.ProfesionalId).ToList(), PacientesActivos(turno), id, franja,
                horaReferencia ?? TimeOnly.FromDateTime(turno.FechaInicio), turno.FechaInicio, turno.TipoConsultorioId);
        }

        private async Task<List<HuecoTurnoDTO>> BuscarHuecos(DateOnly fecha, TimeSpan duracion, int consultorioId,
            List<int> profesionalIds, List<int> pacienteIds, int? turnoIdExcluir, string? franja, TimeOnly? horaReferencia,
            DateTime? inicioOriginal = null, int? consultorioOriginalId = null)
        {
            var (horaDesde, horaHasta) = franja switch
            {
                null => (8, 20),
                "manana" => (8, 13),
                "siesta" => (14, 16),
                "tarde" => (17, 20),
                _ => throw new ApplicationException("Elegí una franja horaria válida.")
            };

            const int limiteSugerencias = 3;
            var ahora = HoraActualAgenda();
            var apertura = fecha.ToDateTime(new TimeOnly(horaDesde, 0), DateTimeKind.Utc);
            var ultimoInicioFranja = fecha.ToDateTime(new TimeOnly(horaHasta, 0), DateTimeKind.Utc);
            var cierreAgenda = fecha.ToDateTime(new TimeOnly(20, 0), DateTimeKind.Utc);
            if (ultimoInicioFranja <= ahora || cierreAgenda - apertura < duracion)
                return [];

            var consultorios = await context.TipoConsultorios
                .Where(c => c.EstadoRegistro == EnumEstadoRegistro.activo)
                .OrderByDescending(c => c.Id == consultorioId).ThenBy(c => c.Tipo).ThenBy(c => c.Id)
                .Select(c => new { c.Id, c.Tipo }).ToListAsync();
            var idsConsultorios = consultorios.Select(c => c.Id).ToList();

            var ocupacion = await context.Turnos
                .Where(t => t.EstadoRegistro == EnumEstadoRegistro.activo &&
                    t.EstadoTurno != EnumEstadoTurno.cancelado && (!turnoIdExcluir.HasValue || t.Id != turnoIdExcluir.Value) &&
                    t.FechaInicio < cierreAgenda && t.FechaFin > apertura)
                .Select(t => new
                {
                    t.TipoConsultorioId,
                    t.FechaInicio,
                    t.FechaFin,
                    BloqueaParticipantes = t.TurnoProfesionales.Any(p => profesionalIds.Contains(p.ProfesionalId)) ||
                        t.TurnoPacientes.Any(p => pacienteIds.Contains(p.PacienteId))
                })
                .Where(t => idsConsultorios.Contains(t.TipoConsultorioId) || t.BloqueaParticipantes)
                .ToListAsync();

            var porConsultorio = ocupacion.ToLookup(t => t.TipoConsultorioId);
            var porParticipantes = ocupacion.Where(t => t.BloqueaParticipantes).ToList();
            var referencia = horaReferencia is { } hora
                ? fecha.ToDateTime(hora, DateTimeKind.Utc)
                : apertura;

            var inicios = new List<DateTime>();
            for (var inicio = apertura; inicio <= ultimoInicioFranja; inicio = inicio.AddMinutes(15))
                inicios.Add(inicio);
            if (referencia >= apertura && referencia <= ultimoInicioFranja &&
                referencia.Ticks % TimeSpan.TicksPerMinute == 0 && !inicios.Contains(referencia))
                inicios.Add(referencia);

            var huecos = new List<HuecoTurnoDTO>();
            foreach (var inicio in inicios.OrderBy(i => (i - referencia).Duration()).ThenBy(i => i))
            {
                if (inicio <= ahora || cierreAgenda - inicio < duracion)
                    continue;

                var fin = inicio + duracion;
                if (porParticipantes.Any(t => t.FechaInicio < fin && t.FechaFin > inicio))
                    continue;

                var libre = consultorios.FirstOrDefault(c =>
                    (inicio != inicioOriginal || c.Id != consultorioOriginalId) &&
                    !porConsultorio[c.Id].Any(t => t.FechaInicio < fin && t.FechaFin > inicio));
                if (libre is null)
                    continue;

                huecos.Add(new(fecha, TimeOnly.FromDateTime(inicio), TimeOnly.FromDateTime(fin), libre.Id, libre.Tipo));
                if (huecos.Count == limiteSugerencias)
                    break;
            }

            return huecos;
        }

        public async Task<List<HorarioTurnoDTO>> HorariosReprogramacion(int id, DateOnly fecha, TimeOnly? hora = null, int? consultorioDestinoId = null)
        {
            var turno = await CargarTurnoParaReprogramar(id);
            if (turno is null)
                throw new ApplicationException("El turno ya no está reservado.");

            var consultorioId = await ResolverConsultorioReprogramacion(turno, consultorioDestinoId);
            var mismoConsultorio = consultorioId == turno.TipoConsultorioId;
            var ahora = HoraActualAgenda();
            if (hora.HasValue)
            {
                var inicio = fecha.ToDateTime(hora.Value);
                if (inicio <= ahora || (mismoConsultorio && inicio == turno.FechaInicio))
                    throw new ApplicationException("Elegí un horario futuro distinto del horario actual.");
            }

            var horarios = await ConstruirHorarios(fecha, turno.FechaFin - turno.FechaInicio, consultorioId,
                turno.TurnoProfesionales.Select(p => p.ProfesionalId).ToList(), PacientesActivos(turno),
                TurnosQueBloqueanReprogramacion(turno, consultorioId), 30, hora);

            return horarios.Where(h =>
            {
                var inicio = fecha.ToDateTime(TimeOnly.ParseExact(h.Hora, "HH:mm"));
                return inicio > ahora && (!mismoConsultorio || inicio != turno.FechaInicio);
            }).ToList();
        }

        public async Task<DateTime?> ReprogramarTurno(int id, TurnoReprogramacionDTO cambio)
        {
            await using var transaccion = await context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await BloquearAsistenciasTurno(id);
            var turno = await CargarTurnoParaReprogramar(id);
            if (turno is null)
                return null;

            await ValidarTurnosSinLiquidacion(new[] { turno.Id });
            if (turno.TurnoPacientes.Any(p => p.EstadoRegistro == EnumEstadoRegistro.activo && p.Asistencia.HasValue))
                throw new ApplicationException("No podés reprogramar un turno con asistencias registradas. Primero cambialas a Sin registrar.");

            if (turno.FechaInicio != cambio.InicioOriginal ||
                (cambio.ConsultorioOriginalId.HasValue && cambio.ConsultorioOriginalId != turno.TipoConsultorioId))
                throw new ApplicationException("El horario o consultorio del turno cambió. Volvé a abrir el detalle.");

            var consultorioId = await ResolverConsultorioReprogramacion(turno, cambio.ConsultorioDestinoId);
            var inicio = DateTime.SpecifyKind(cambio.Fecha.ToDateTime(cambio.Hora), DateTimeKind.Utc);
            var duracion = turno.FechaFin - turno.FechaInicio;
            if (inicio <= HoraActualAgenda() ||
                (inicio == turno.FechaInicio && consultorioId == turno.TipoConsultorioId) ||
                cambio.Hora < new TimeOnly(8, 0) || cambio.Hora.Ticks % TimeSpan.TicksPerMinute != 0 ||
                cambio.Hora.ToTimeSpan() + duracion > TimeSpan.FromHours(20))
                throw new ApplicationException("Elegí otro horario futuro entre las 08:00 y las 20:00.");

            var fin = inicio + duracion;
            if (await TurnosQueBloqueanReprogramacion(turno, consultorioId)
                .AnyAsync(otro => otro.FechaInicio < fin && otro.FechaFin > inicio))
                throw new ApplicationException("Ese horario ya está ocupado. Elegí otro.");

            turno.TipoConsultorioId = consultorioId;
            turno.FechaInicio = inicio;
            turno.FechaFin = fin;
            await context.SaveChangesAsync();
            await transaccion.CommitAsync();
            return fin;
        }

        private async Task<Turno?> CargarTurnoParaReprogramar(int id)
        {
            var turno = await context.Turnos
                .Include(t => t.TurnoProfesionales)
                .Include(t => t.TurnoPacientes)
                .FirstOrDefaultAsync(t => t.Id == id && t.EstadoRegistro == EnumEstadoRegistro.activo &&
                    t.EstadoTurno == EnumEstadoTurno.reservado);

            if (turno is not null && turno.FechaFin <= turno.FechaInicio)
                throw new ApplicationException("La duración del turno no es válida.");

            return turno;
        }

        private async Task<int> ResolverConsultorioReprogramacion(Turno turno, int? destinoId)
        {
            if (destinoId is not int id || id == turno.TipoConsultorioId)
                return turno.TipoConsultorioId;

            if (!await context.TipoConsultorios.AnyAsync(c => c.Id == id && c.EstadoRegistro == EnumEstadoRegistro.activo))
                throw new ApplicationException("El consultorio de destino ya no está disponible.");

            return id;
        }

        private IQueryable<Turno> TurnosQueBloqueanReprogramacion(Turno turno, int consultorioId) =>
            ConsultarTurnosQueBloquean(consultorioId,
                turno.TurnoProfesionales.Select(p => p.ProfesionalId).ToList(),
                PacientesActivos(turno))
                .Where(otro => otro.Id != turno.Id);

        private static List<int> PacientesActivos(Turno turno) =>
            turno.TurnoPacientes.Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo)
                .Select(p => p.PacienteId).ToList();

        private static DateTime HoraActualAgenda() =>
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Argentina/Cordoba");

        public async Task<List<TimeOnly>> HorariosDisponibles(DateOnly fecha, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null, int intervaloMinutos = 5)
        {
            var horarios = await HorariosConOcupacion(fecha, tipoTurnoId, consultorioId, profesionalIds, pacienteIds, turnoIdExcluir, intervaloMinutos);
            return horarios.Where(h => !h.Ocupado).Select(h => TimeOnly.ParseExact(h.Hora, "HH:mm")).ToList();
        }

        public async Task<List<HorarioTurnoDTO>> HorariosConOcupacion(DateOnly fecha, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null, int intervaloMinutos = 5, TimeOnly? hora = null, bool soloFuturos = false)
        {
            var ahora = HoraActualAgenda();
            if (soloFuturos && hora.HasValue && fecha.ToDateTime(hora.Value) <= ahora)
                throw new ApplicationException("Elegí un horario que todavía no haya pasado.");

            profesionalIds ??= new List<int>();
            pacienteIds ??= new List<int>();

            var tipoTurno = await context.TipoTurnos
                .FirstOrDefaultAsync(tipo => tipo.Id == tipoTurnoId);

            if (tipoTurno is null)
            {
                throw new ApplicationException(
                    "El tipo de turno seleccionado no es válido."
                );
            }

            var turnos = ConsultarTurnosQueBloquean(consultorioId, profesionalIds, pacienteIds)
                .Where(t => !turnoIdExcluir.HasValue || t.Id != turnoIdExcluir.Value);
            var horarios = await ConstruirHorarios(fecha, TimeSpan.FromMinutes(tipoTurno.DuracionMinutos),
                consultorioId, profesionalIds, pacienteIds, turnos, intervaloMinutos, hora);
            return soloFuturos
                ? horarios.Where(h => fecha.ToDateTime(TimeOnly.ParseExact(h.Hora, "HH:mm")) > ahora).ToList()
                : horarios;
        }

        public async Task<List<HorarioTurnoDTO>> HorariosSerie(int turnoId, int tipoTurnoId, int consultorioId,
            List<int> profesionalIds, List<int> pacienteIds, int intervaloMinutos, TimeOnly? hora)
        {
            var seleccionado = await context.Turnos.AsNoTracking()
                .Where(t => t.Id == turnoId && t.EstadoRegistro == EnumEstadoRegistro.activo)
                .Select(t => new { t.SerieTurnoId, t.FechaInicio }).FirstOrDefaultAsync();
            if (seleccionado is null || !seleccionado.SerieTurnoId.HasValue)
                throw new ApplicationException("Este turno no pertenece a una serie.");
            if (seleccionado.FechaInicio.Date < HoraActualAgenda().Date)
                throw new ApplicationException("Seleccioná un turno de hoy o una fecha futura para editar la serie.");

            var desde = seleccionado.FechaInicio.Date;
            var sesiones = await context.Turnos.AsNoTracking()
                .Where(t => t.SerieTurnoId == seleccionado.SerieTurnoId &&
                    t.EstadoRegistro == EnumEstadoRegistro.activo && t.FechaInicio >= desde)
                .Select(t => new { t.Id, t.FechaInicio }).ToListAsync();
            var ids = sesiones.Select(t => t.Id).ToArray();
            var fechas = sesiones.Select(t => DateOnly.FromDateTime(t.FechaInicio)).Distinct().OrderBy(f => f).ToList();
            if (fechas.Count == 0)
                throw new ApplicationException("No hay sesiones para consultar.");
            var tipo = await context.TipoTurnos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tipoTurnoId);
            if (tipo is null)
                throw new ApplicationException("El tipo de turno seleccionado no es válido.");

            var turnos = ConsultarTurnosQueBloquean(consultorioId, profesionalIds, pacienteIds)
                .Where(t => !ids.Contains(t.Id));
            return await ConstruirHorarios(fechas[0], TimeSpan.FromMinutes(tipo.DuracionMinutos),
                consultorioId, profesionalIds, pacienteIds, turnos, intervaloMinutos, hora, fechas);
        }

        private static async Task<List<HorarioTurnoDTO>> ConstruirHorarios(
            DateOnly fecha, TimeSpan duracion, int consultorioId, List<int> profesionalIds, List<int> pacienteIds,
            IQueryable<Turno> turnos, int intervaloMinutos, TimeOnly? hora, IReadOnlyList<DateOnly>? fechasSerie = null)
        {
            var horaInicioDia = new TimeOnly(8, 0);
            var horaFinDia = new TimeOnly(20, 0);
            if (duracion <= TimeSpan.Zero) throw new ApplicationException("La duración del turno no es válida.");
            if (hora.HasValue && (hora.Value.Second != 0 || hora.Value.Ticks % TimeSpan.TicksPerMinute != 0 ||
                hora.Value < horaInicioDia || hora.Value.ToTimeSpan() + duracion > horaFinDia.ToTimeSpan()))
                throw new ApplicationException("Elegí una hora desde las 08:00 que permita finalizar el turno a las 20:00 como máximo.");

            var fechas = fechasSerie ?? new[] { fecha };
            var fechaInicioDiaUtc = DateTime.SpecifyKind(
                fechas.Min().ToDateTime(horaInicioDia),
                DateTimeKind.Utc
            );

            var fechaFinDiaUtc = DateTime.SpecifyKind(
                fechas.Max().ToDateTime(horaFinDia),
                DateTimeKind.Utc
            );

            var turnosQueBloquean = await turnos
                .Where(turno =>
                    turno.FechaInicio < fechaFinDiaUtc &&
                    turno.FechaFin > fechaInicioDiaUtc
                )
                .Select(turno => new ConflictoTurnoDTO
                {
                    TurnoId = turno.Id,
                    ConflictoConsultorio = turno.TipoConsultorioId == consultorioId,
                    ConflictoProfesional = turno.TurnoProfesionales.Any(x => profesionalIds.Contains(x.ProfesionalId)),
                    ConflictoPaciente = turno.TurnoPacientes.Any(x => pacienteIds.Contains(x.PacienteId)),
                    Inicio = turno.FechaInicio,
                    Fin = turno.FechaFin,
                    Consultorio = turno.TipoConsultorios!.Tipo,
                    Profesionales = turno.TurnoProfesionales.Select(x => x.Profesionales!.Nombre).ToList(),
                    Pacientes = turno.TurnoPacientes.Select(x => x.Pacientes!.Nombre).ToList()
                })
                .ToListAsync();

            var horariosDisponibles = new List<HorarioTurnoDTO>();
            var minutosInicioDia = horaInicioDia.Hour * 60 + horaInicioDia.Minute;
            var minutosFinDia = horaFinDia.Hour * 60 + horaFinDia.Minute;

            // Las sugerencias usan el intervalo; una consulta manual evalúa un único minuto exacto.
            var paso = intervaloMinutos > 0 ? intervaloMinutos : 5;

            var primerMinuto = hora.HasValue ? hora.Value.Hour * 60 + hora.Value.Minute : minutosInicioDia;
            var ultimoMinuto = hora.HasValue ? primerMinuto : minutosFinDia - duracion.TotalMinutes;
            for (var m = primerMinuto; m <= ultimoMinuto; m += paso)
            {
                var horaActual = new TimeOnly(m / 60, m % 60);

                var inicios = fechas.Select(f => DateTime.SpecifyKind(f.ToDateTime(horaActual), DateTimeKind.Utc)).ToArray();
                horariosDisponibles.Add(new HorarioTurnoDTO
                {
                    Hora = horaActual.ToString("HH:mm"),
                    Conflictos = turnosQueBloquean.Where(t => inicios.Any(inicio =>
                        t.Inicio < inicio + duracion && t.Fin > inicio)).OrderBy(t => t.Inicio).ToList()
                });
            }

            return horariosDisponibles;
        }

        public async Task<bool> EsHorarioDisponible(DateOnly fecha, TimeOnly hora, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null)
        {
            profesionalIds ??= new List<int>();
            pacienteIds ??= new List<int>();

            var tipoTurno = await context.TipoTurnos
                .FirstOrDefaultAsync(tipo => tipo.Id == tipoTurnoId);

            if (tipoTurno is null) return false;

            var duracionMinutos = tipoTurno.DuracionMinutos;
            var horaInicioDia = new TimeOnly(8, 0);
            var horaFinDia = new TimeOnly(20, 0);

            var minutosHora = hora.Hour * 60 + hora.Minute;
            var minutosInicioDia = horaInicioDia.Hour * 60 + horaInicioDia.Minute;
            var minutosFinDia = horaFinDia.Hour * 60 + horaFinDia.Minute;

            if (minutosHora < minutosInicioDia || minutosHora + duracionMinutos > minutosFinDia)
            {
                return false;
            }

            var fechaInicioTurnoUtc = DateTime.SpecifyKind(
                fecha.ToDateTime(hora),
                DateTimeKind.Utc
            );
            var fechaFinTurnoUtc = fechaInicioTurnoUtc.AddMinutes(duracionMinutos);

            var turnosQueBloquean = await ConsultarTurnosQueBloquean(
                    consultorioId,
                    profesionalIds,
                    pacienteIds
                )
                .Where(turno =>
                    !turnoIdExcluir.HasValue ||
                    turno.Id != turnoIdExcluir.Value
                )
                .Where(turno =>
                    turno.FechaInicio < fechaFinTurnoUtc &&
                    turno.FechaFin > fechaInicioTurnoUtc
                )
                .AnyAsync();

            return !turnosQueBloquean;
        }

        public async Task<bool> ActualizarTurno(int id, TurnoDTO dto)
        {
            if (dto.Hora == TimeOnly.MinValue)
            {
                throw new ApplicationException(
                    "Seleccioná un horario válido."
                );
            }

            if (dto.TipoTurnoId <= 0)
            {
                throw new ApplicationException(
                    "Seleccioná un tipo de turno válido."
                );
            }

            if (dto.TipoConsultorioId <= 0)
            {
                throw new ApplicationException(
                    "Seleccioná un consultorio válido."
                );
            }

            var profesionalIds = dto.ProfesionalIds
                .Where(profesionalId => profesionalId > 0)
                .Distinct()
                .ToList();

            // Si la lista queda vacía, no se recupera el PacienteId anterior.
            var pacienteIds = dto.PacienteIds
                .Where(pacienteId => pacienteId > 0)
                .Distinct()
                .ToList();

            var profesionalPrestaciones = dto.ProfesionalPrestaciones
                .Where(seleccion =>
                    seleccion.ProfesionalId > 0 &&
                    seleccion.TipoPrestacionId > 0
                )
                .GroupBy(seleccion => seleccion.ProfesionalId)
                .Select(grupo => grupo.First())
                .ToList();

            var tipoPrestacionIds = profesionalPrestaciones
                .Select(seleccion => seleccion.TipoPrestacionId)
                .Distinct()
                .ToList();

            if (profesionalIds.Count == 0 && dto.ProfesionalId > 0)
            {
                profesionalIds.Add(dto.ProfesionalId);
            }

            if (profesionalIds.Count == 0)
            {
                throw new ApplicationException(
                    "Seleccioná al menos un profesional."
                );
            }

            var tipoTurno = await context.TipoTurnos
                .FirstOrDefaultAsync(tipo =>
                    tipo.Id == dto.TipoTurnoId
                );

            if (tipoTurno is null)
            {
                throw new ApplicationException(
                    "El tipo de turno seleccionado ya no está disponible. " +
                    "Elegí otro e intentá nuevamente."
                );
            }

            var errorPacientes = ReglasTurno.ErrorCantidadPacientes(
                tipoTurno.Tipo, tipoTurno.RequierePacientes, pacienteIds.Count);
            if (errorPacientes is not null)
            {
                throw new ApplicationException(errorPacientes);
            }

            if (profesionalPrestaciones.Count != profesionalIds.Count)
            {
                throw new ApplicationException(
                    "Seleccioná una prestación para cada profesional."
                );
            }

            var profesionalesConPrestacion = profesionalPrestaciones
                .Select(seleccion => seleccion.ProfesionalId)
                .OrderBy(profesionalId => profesionalId)
                .ToList();

            var profesionalesSeleccionados = profesionalIds
                .OrderBy(profesionalId => profesionalId)
                .ToList();

            if (!profesionalesConPrestacion.SequenceEqual(
                profesionalesSeleccionados))
            {
                throw new ApplicationException(
                    "Revisá las prestaciones seleccionadas. " +
                    "Cada prestación debe corresponder a su profesional."
                );
            }

            var relacionesProfesionalPrestacionActualizacion =
                await context.ProfesionalTipoPrestaciones
                    .Where(relacion =>
                        profesionalIds.Contains(relacion.ProfesionalId) &&
                        tipoPrestacionIds.Contains(relacion.TipoPrestacionId) &&
                        relacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                        relacion.Profesional.EstadoRegistro ==
                            EnumEstadoRegistro.activo &&
                        relacion.TipoPrestacion.EstadoRegistro ==
                            EnumEstadoRegistro.activo
                    )
                    .Select(relacion => new
                    {
                        relacion.ProfesionalId,
                        relacion.TipoPrestacionId
                    })
                    .ToListAsync();

            var relacionesValidasActualizacion =
                relacionesProfesionalPrestacionActualizacion
                    .Select(relacion => (
                        relacion.ProfesionalId,
                        relacion.TipoPrestacionId
                    ))
                    .ToHashSet();

            var seleccionesHistoricas = profesionalPrestaciones
                .Select(seleccion => (seleccion.ProfesionalId, seleccion.TipoPrestacionId))
                .Where(seleccion => !relacionesValidasActualizacion.Contains(seleccion))
                .ToHashSet();

            await using var transaccionPropia = context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" &&
                context.Database.CurrentTransaction is null
                    ? await context.Database.BeginTransactionAsync()
                    : null;
            if (!dto.ModificarTodaLaSerie)
                await BloquearAsistenciasTurno(id);
            IQueryable<Turno> consultaTurno = context.Turnos
                .Include(t => t.TurnoProfesionales)
                .Include(t => t.TurnoPacientes)
                .Include(t => t.TurnoTipoPrestaciones);
            if (dto.ModificarTodaLaSerie)
                consultaTurno = consultaTurno.AsNoTracking();
            var turno = await consultaTurno.FirstOrDefaultAsync(t => t.Id == id &&
                t.EstadoRegistro == EnumEstadoRegistro.activo);

            if (turno is null)
            {
                return false;
            }

            ValidarPrestacionesHistoricas(turno, seleccionesHistoricas);

            var tipoTurnoId = tipoTurno.Id;
            var duracionMinutos = tipoTurno.DuracionMinutos;

            if (dto.ModificarTodaLaSerie)
            {
                var resultado = await ActualizarTodaLaSerie(
                    turno,
                    dto,
                    profesionalIds,
                    pacienteIds,
                    profesionalPrestaciones,
                    seleccionesHistoricas,
                    tipoTurnoId,
                    duracionMinutos
                );
                if (transaccionPropia is not null) await transaccionPropia.CommitAsync();
                return resultado;
            }

            await ValidarTurnosSinLiquidacion(new[] { turno.Id });

            var fecha = DateOnly.FromDateTime(dto.Fecha);

            var fechaInicioUtc = DateTime.SpecifyKind(
                fecha.ToDateTime(dto.Hora),
                DateTimeKind.Utc
            );

            if (fechaInicioUtc.Date < HoraActualAgenda().Date)
            {
                throw new ApplicationException(
                    "No podés mover un turno a una fecha pasada. " +
                    "Elegí la fecha de hoy o una fecha futura."
                );
            }

            var fechaFinUtc =
                fechaInicioUtc.AddMinutes(duracionMinutos);

            var conflictoConsultorio =
                dto.EstadoTurno != EnumEstadoTurno.cancelado
                    ? await context.Turnos
                        .Where(otroTurno =>
                            otroTurno.Id != id &&
                            otroTurno.EstadoRegistro ==
                                EnumEstadoRegistro.activo &&
                            otroTurno.EstadoTurno !=
                                EnumEstadoTurno.cancelado &&
                            otroTurno.TipoConsultorioId ==
                                dto.TipoConsultorioId &&
                            otroTurno.FechaInicio < fechaFinUtc &&
                            otroTurno.FechaFin > fechaInicioUtc
                        )
                        .Select(otroTurno => new
                        {
                            otroTurno.FechaInicio,
                            otroTurno.FechaFin,

                            NombreConsultorio =
                                otroTurno.TipoConsultorios != null
                                    ? otroTurno.TipoConsultorios.Tipo
                                    : "Consultorio"
                        })
                        .FirstOrDefaultAsync()
                    : null;

            if (conflictoConsultorio is not null)
            {
                var inicioConflicto = conflictoConsultorio.FechaInicio;
                var finConflicto = conflictoConsultorio.FechaFin;

                throw new ApplicationException(
                    $"El consultorio \"{conflictoConsultorio.NombreConsultorio}\" " +
                    $"ya está ocupado el {inicioConflicto:dd/MM/yyyy} " +
                    $"de {inicioConflicto:HH:mm} a {finConflicto:HH:mm}."
                );
            }

            var conflictoProfesional =
                dto.EstadoTurno != EnumEstadoTurno.cancelado
                    ? await context.Turnos
                        .Where(otroTurno =>
                            otroTurno.Id != id &&
                            otroTurno.EstadoRegistro ==
                                EnumEstadoRegistro.activo &&
                            otroTurno.EstadoTurno !=
                                EnumEstadoTurno.cancelado &&
                            otroTurno.FechaInicio < fechaFinUtc &&
                            otroTurno.FechaFin > fechaInicioUtc &&
                            otroTurno.TurnoProfesionales.Any(relacion =>
                                profesionalIds.Contains(
                                    relacion.ProfesionalId
                                )
                            )
                        )
                        .Select(otroTurno => new
                        {
                            otroTurno.FechaInicio,
                            otroTurno.FechaFin,

                            NombreProfesional = otroTurno.TurnoProfesionales
                                .Where(relacion =>
                                    profesionalIds.Contains(
                                        relacion.ProfesionalId
                                    )
                                )
                                .Select(relacion =>
                                    relacion.Profesionales != null
                                        ? relacion.Profesionales.Nombre
                                        : null
                                )
                                .FirstOrDefault()
                        })
                        .FirstOrDefaultAsync()
                    : null;

            if (conflictoProfesional is not null)
            {
                var inicioConflicto = conflictoProfesional.FechaInicio;
                var finConflicto = conflictoProfesional.FechaFin;

                var nombreProfesional =
                    conflictoProfesional.NombreProfesional
                    ?? "Profesional seleccionado";

                throw new ApplicationException(
                    $"El profesional \"{nombreProfesional}\" " +
                    $"ya tiene un turno el {inicioConflicto:dd/MM/yyyy} " +
                    $"de {inicioConflicto:HH:mm} a {finConflicto:HH:mm}."
                );
            }

            var conflictoPaciente =
                dto.EstadoTurno != EnumEstadoTurno.cancelado
                    ? await context.Turnos
                        .Where(otroTurno =>
                            otroTurno.Id != id &&
                            otroTurno.EstadoRegistro ==
                                EnumEstadoRegistro.activo &&
                            otroTurno.EstadoTurno !=
                                EnumEstadoTurno.cancelado &&
                            otroTurno.FechaInicio < fechaFinUtc &&
                            otroTurno.FechaFin > fechaInicioUtc &&
                            otroTurno.TurnoPacientes.Any(relacion =>
                                pacienteIds.Contains(relacion.PacienteId)
                            )
                        )
                        .Select(otroTurno => new
                        {
                            otroTurno.FechaInicio,
                            otroTurno.FechaFin,

                            NombrePaciente = otroTurno.TurnoPacientes
                                .Where(relacion =>
                                    pacienteIds.Contains(
                                        relacion.PacienteId
                                    )
                                )
                                .Select(relacion =>
                                    relacion.Pacientes != null
                                        ? relacion.Pacientes.Nombre
                                        : null
                                )
                                .FirstOrDefault()
                        })
                        .FirstOrDefaultAsync()
                    : null;

            if (conflictoPaciente is not null)
            {
                var inicioConflicto = conflictoPaciente.FechaInicio;
                var finConflicto = conflictoPaciente.FechaFin;

                var nombrePaciente =
                    conflictoPaciente.NombrePaciente
                    ?? "Paciente seleccionado";

                throw new ApplicationException(
                    $"El paciente \"{nombrePaciente}\" " +
                    $"ya tiene un turno el {inicioConflicto:dd/MM/yyyy} " +
                    $"de {inicioConflicto:HH:mm} a {finConflicto:HH:mm}."
                );
            }

            ValidarEdicionAsistencias(turno, dto.EstadoTurno, fechaInicioUtc, pacienteIds);
            var estadoAnterior = turno.EstadoTurno;
            turno.FechaInicio = fechaInicioUtc;
            turno.FechaFin = fechaFinUtc;
            turno.EstadoTurno = dto.EstadoTurno;
            turno.TipoTurnoId = tipoTurnoId;
            turno.TipoConsultorioId = dto.TipoConsultorioId;

            var obrasSocialesGuardadas = turno.TurnoPacientes
                .ToDictionary(
                    relacion => relacion.PacienteId,
                    relacion => new
                    {
                        relacion.TipoObraSocialId,
                        relacion.NombreObraSocial
                    }
                );

            var asistenciasGuardadas = turno.TurnoPacientes
                .ToDictionary(
                    relacion => relacion.PacienteId,
                    relacion => relacion.Asistencia
                );

            var datosPacientesActuales = await context.Pacientes
                .Where(paciente => pacienteIds.Contains(paciente.Id))
                .Select(paciente => new
                {
                    paciente.Id,
                    paciente.TipoObraSocialId,

                    NombreObraSocial = paciente.TipoObraSociales != null
                        ? paciente.TipoObraSociales.Tipo
                        : null
                })
                .ToDictionaryAsync(paciente => paciente.Id);

            if (datosPacientesActuales.Count != pacienteIds.Count)
            {
                throw new ApplicationException(
                    "Uno de los pacientes seleccionados ya no está disponible. " +
                    "Actualizá la página e intentá nuevamente."
                );
            }

            var nuevosTurnoProfesionales = profesionalIds
                .Select(profesionalId => new TurnoProfesional
                {
                    TurnoId = turno.Id,
                    ProfesionalId = profesionalId
                })
                .ToList();

            var nuevosTurnoPacientes = pacienteIds
                .Select(pacienteId =>
                {
                    var datosActuales = datosPacientesActuales[pacienteId];

                    var teniaObraSocialGuardada =
                        obrasSocialesGuardadas.TryGetValue(
                            pacienteId,
                            out var datosGuardados
                        ) &&
                        (
                            datosGuardados.TipoObraSocialId.HasValue ||
                            !string.IsNullOrWhiteSpace(
                                datosGuardados.NombreObraSocial
                            )
                        );

                    return new TurnoPaciente
                    {
                        TurnoId = turno.Id,
                        PacienteId = pacienteId,

                        Asistencia = AsistenciaAlEditar(estadoAnterior, dto.EstadoTurno,
                            asistenciasGuardadas.GetValueOrDefault(pacienteId)),

                        TipoObraSocialId = teniaObraSocialGuardada
                            ? datosGuardados!.TipoObraSocialId
                            : datosActuales.TipoObraSocialId,

                        NombreObraSocial = teniaObraSocialGuardada
                            ? datosGuardados!.NombreObraSocial
                            : datosActuales.NombreObraSocial,

                        EstadoRegistro = EnumEstadoRegistro.activo
                    };
                })
                .ToList();

            var nuevasTurnoTipoPrestaciones = profesionalPrestaciones
                .Select(seleccion => new TurnoTipoPrestacion
                {
                    TurnoId = turno.Id,
                    ProfesionalId = seleccion.ProfesionalId,
                    TipoPrestacionId = seleccion.TipoPrestacionId,
                    EstadoRegistro = EnumEstadoRegistro.activo
                })
                .ToList();

            SincronizarRelacionesTurno(turno, nuevosTurnoProfesionales, nuevosTurnoPacientes, nuevasTurnoTipoPrestaciones);

            await context.SaveChangesAsync();
            if (transaccionPropia is not null) await transaccionPropia.CommitAsync();

            return true;
        }

        private IQueryable<Turno> ConsultarTurnosQueBloquean(int consultorioId, List<int> profesionalIds, List<int> pacienteIds)
        {
            return context.Turnos
                .Where(turno =>
                    turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                    turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                    (
                        turno.TipoConsultorioId == consultorioId ||
                        turno.TurnoProfesionales.Any(relacion =>
                            profesionalIds.Contains(relacion.ProfesionalId)
                        ) ||
                        turno.TurnoPacientes.Any(relacion =>
                            pacienteIds.Contains(relacion.PacienteId)
                        )
                    )
                );
        }

        public async Task<bool> DeleteTurno(int id)
        {
            await using var transaccionPropia = context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" &&
                context.Database.CurrentTransaction is null
                    ? await context.Database.BeginTransactionAsync()
                    : null;
            await BloquearAsistenciasTurno(id);
            var turno = await context.Turnos
                .FirstOrDefaultAsync(t => t.Id == id && t.EstadoRegistro == EnumEstadoRegistro.activo);

            if (turno is null)
            {
                return false;
            }

            await ValidarTurnosSinLiquidacion(new[] { turno.Id });

            turno.EstadoRegistro = EnumEstadoRegistro.inactivo;

            await context.SaveChangesAsync();
            if (transaccionPropia is not null) await transaccionPropia.CommitAsync();

            return true;
        }

        private static void ValidarPrestacionesHistoricas(
            Turno turno, HashSet<(int ProfesionalId, int TipoPrestacionId)> seleccionesHistoricas)
        {
            if (seleccionesHistoricas.Count == 0)
                return;

            var guardadas = turno.TurnoTipoPrestaciones
                .Where(relacion => relacion.EstadoRegistro == EnumEstadoRegistro.activo)
                .Select(relacion => (relacion.ProfesionalId, relacion.TipoPrestacionId));

            if (!seleccionesHistoricas.IsSubsetOf(guardadas))
                throw new ApplicationException(
                    "La prestación seleccionada no está asignada al profesional o ya no está activa. " +
                    "Solo puede conservarse en los turnos donde ya estaba registrada.");
        }

        private static void ValidarEdicionAsistencias(Turno turno, EnumEstadoTurno estado, DateTime inicio, List<int> pacienteIds)
        {
            if (estado != EnumEstadoTurno.reservado && estado != EnumEstadoTurno.atendido &&
                estado != EnumEstadoTurno.cancelado && estado != EnumEstadoTurno.ausente)
                throw new ApplicationException("Seleccioná un estado válido.");

            var pacientes = turno.TurnoPacientes.Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo).ToList();
            if (pacientes.Any(p => p.Asistencia.HasValue && !pacienteIds.Contains(p.PacienteId)))
                throw new ApplicationException("No podés quitar un paciente con asistencia registrada. Primero cambiala a Sin registrar.");
            if (estado == EnumEstadoTurno.cancelado && pacientes.Any(p => p.Asistencia.HasValue))
                throw new ApplicationException("No podés cancelar este turno mientras tenga asistencias registradas.");
            if (inicio != turno.FechaInicio && inicio > HoraActualAgenda() && pacientes.Any(p => p.Asistencia.HasValue))
                throw new ApplicationException("No podés mover un turno con asistencias registradas a un horario futuro.");
            var incorporaPacientesNuevos = pacienteIds.Any(id =>
                pacientes.All(p => p.PacienteId != id));
            if (estado == EnumEstadoTurno.atendido && pacientes.Count > 0 &&
                !incorporaPacientesNuevos &&
                pacientes.All(p => p.Asistencia == EnumAsistenciaPaciente.ausente))
                throw new ApplicationException(
                    "Todos los pacientes figuran como ausentes. Revisá las asistencias antes de marcar el turno como Completado.");

            if (estado == turno.EstadoTurno)
                return;
            if (estado == EnumEstadoTurno.ausente && pacientes.Any(p => p.Asistencia == EnumAsistenciaPaciente.asistio))
                throw new ApplicationException("Este turno tiene pacientes que asistieron. Confirmá el cambio a Ausente desde el detalle del turno.");
            if ((estado == EnumEstadoTurno.atendido || estado == EnumEstadoTurno.ausente) &&
                pacienteIds.Count > 0 && inicio > HoraActualAgenda())
                throw new ApplicationException("Podés registrar asistencias a partir del horario de inicio del turno.");
        }

        private static EnumAsistenciaPaciente? AsistenciaAlEditar(
            EnumEstadoTurno anterior, EnumEstadoTurno nuevo, EnumAsistenciaPaciente? asistencia)
        {
            if (anterior == nuevo)
                return asistencia;
            return nuevo switch
            {
                EnumEstadoTurno.ausente => EnumAsistenciaPaciente.ausente,
                EnumEstadoTurno.atendido => asistencia ?? EnumAsistenciaPaciente.asistio,
                _ => asistencia
            };
        }

        private void SincronizarRelacionesTurno(Turno turno, List<TurnoProfesional> profesionales,
            List<TurnoPaciente> pacientes, List<TurnoTipoPrestacion> prestaciones)
        {
            var profesionalesExistentes = turno.TurnoProfesionales.ToList();
            var pacientesExistentes = turno.TurnoPacientes.ToList();
            var prestacionesExistentes = turno.TurnoTipoPrestaciones.ToList();

            foreach (var nuevo in profesionales)
            {
                var actual = profesionalesExistentes.FirstOrDefault(p => p.ProfesionalId == nuevo.ProfesionalId &&
                    p.EstadoRegistro == EnumEstadoRegistro.activo);
                if (actual is null) context.Add(nuevo);
                else profesionalesExistentes.Remove(actual);
            }
            foreach (var nuevo in pacientes)
            {
                var actual = pacientesExistentes.FirstOrDefault(p => p.PacienteId == nuevo.PacienteId &&
                    p.EstadoRegistro == EnumEstadoRegistro.activo);
                if (actual is null) context.Add(nuevo);
                else
                {
                    actual.Asistencia = nuevo.Asistencia;
                    actual.TipoObraSocialId = nuevo.TipoObraSocialId;
                    actual.NombreObraSocial = nuevo.NombreObraSocial;
                    pacientesExistentes.Remove(actual);
                }
            }
            foreach (var nuevo in prestaciones)
            {
                var actual = prestacionesExistentes.FirstOrDefault(p => p.ProfesionalId == nuevo.ProfesionalId &&
                    p.TipoPrestacionId == nuevo.TipoPrestacionId && p.EstadoRegistro == EnumEstadoRegistro.activo);
                if (actual is null) context.Add(nuevo);
                else prestacionesExistentes.Remove(actual);
            }
            context.RemoveRange(profesionalesExistentes);
            context.RemoveRange(pacientesExistentes);
            context.RemoveRange(prestacionesExistentes);
        }

        private async Task<bool> ActualizarTodaLaSerie(Turno turnoSeleccionado, TurnoDTO dto, List<int> profesionalIds, List<int> pacienteIds, List<TurnoProfesionalPrestacionDTO> profesionalPrestaciones, HashSet<(int ProfesionalId, int TipoPrestacionId)> seleccionesHistoricas, int tipoTurnoId, int duracionMinutos)
        {
            if (!turnoSeleccionado.SerieTurnoId.HasValue)
            {
                throw new ApplicationException(
                    "Este turno no pertenece a una serie."
                );
            }

            if (duracionMinutos <= 0 || dto.Hora < new TimeOnly(8, 0) ||
                dto.Hora.Ticks % TimeSpan.TicksPerMinute != 0 ||
                dto.Hora.ToTimeSpan() + TimeSpan.FromMinutes(duracionMinutos) > TimeSpan.FromHours(20))
                throw new ApplicationException("Elegí un horario que permita iniciar desde las 08:00 y finalizar a las 20:00 como máximo.");

            var serieTurnoId = turnoSeleccionado.SerieTurnoId.Value;

            var fechaTurnoSeleccionado = turnoSeleccionado.FechaInicio.Date;

            var fechaActual = HoraActualAgenda().Date;

            if (fechaTurnoSeleccionado < fechaActual)
            {
                throw new ApplicationException(
                    "No se puede modificar una serie desde un turno pasado. " +
                    "Seleccioná un turno de hoy o una fecha futura."
                );
            }

            var fechaInicioAlcance = DateTime.SpecifyKind(
                fechaTurnoSeleccionado,
                DateTimeKind.Utc
            );

            await using var transaccion = context.Database.CurrentTransaction is null
                ? await context.Database.BeginTransactionAsync()
                : null;

            var idsSerie = await context.Turnos
                .Where(t => t.SerieTurnoId == serieTurnoId &&
                    t.EstadoRegistro == EnumEstadoRegistro.activo &&
                    t.FechaInicio >= fechaInicioAlcance)
                .Select(t => t.Id).OrderBy(id => id).ToListAsync();
            foreach (var id in idsSerie)
                await BloquearAsistenciasTurno(id);

            var turnosSerie = await context.Turnos
                .Include(turno => turno.TurnoProfesionales)
                .Include(turno => turno.TurnoPacientes)
                .Include(turno => turno.TurnoTipoPrestaciones)
                .Where(turno =>
                    idsSerie.Contains(turno.Id) && turno.SerieTurnoId == serieTurnoId &&
                    turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                    turno.FechaInicio >= fechaInicioAlcance)
                .OrderBy(turno => turno.FechaInicio)
                .ToListAsync();

            if (turnosSerie.Count == 0)
            {
                throw new ApplicationException(
                    "No hay turnos futuros de esta serie para actualizar."
                );
            }

            await ValidarTurnosSinLiquidacion(turnosSerie.Select(t => t.Id));

            foreach (var turno in turnosSerie)
                ValidarPrestacionesHistoricas(turno, seleccionesHistoricas);

            var turnoIds = turnosSerie
                .Select(turno => turno.Id)
                .ToList();

            // Se conserva la fecha original y se aplica la nueva hora.
            var estadosAnteriores = turnosSerie.ToDictionary(t => t.Id, t => t.EstadoTurno);
            var nuevasFechasInicio = turnosSerie
                .Select(turno =>
                    DateTime.SpecifyKind(
                        DateOnly.FromDateTime(turno.FechaInicio)
                            .ToDateTime(dto.Hora),
                        DateTimeKind.Utc
                    )
                )
                .ToList();

            for (var i = 0; i < turnosSerie.Count; i++)
                ValidarEdicionAsistencias(turnosSerie[i], dto.EstadoTurno, nuevasFechasInicio[i], pacienteIds);

            if (dto.EstadoTurno != EnumEstadoTurno.cancelado)
            {
                var primeraFechaInicio = nuevasFechasInicio.Min();

                var ultimaFechaFin = nuevasFechasInicio
                    .Max()
                    .AddMinutes(duracionMinutos);

                var turnosDelConsultorio = await context.Turnos
                    .Where(turno =>
                        !turnoIds.Contains(turno.Id) &&
                        turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                        turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                        turno.TipoConsultorioId == dto.TipoConsultorioId &&
                        turno.FechaInicio < ultimaFechaFin &&
                        turno.FechaFin > primeraFechaInicio
                    )
                    .Select(turno => new
                    {
                        turno.FechaInicio,
                        turno.FechaFin,

                        NombreConsultorio = turno.TipoConsultorios != null
                            ? turno.TipoConsultorios.Tipo
                            : "Consultorio"
                    })
                    .ToListAsync();

                var conflictosConsultorio = turnosDelConsultorio
                    .Where(turnoExistente =>
                        nuevasFechasInicio.Any(nuevaFechaInicio =>
                            turnoExistente.FechaInicio <
                                nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                            turnoExistente.FechaFin > nuevaFechaInicio
                        )
                    )
                    .OrderBy(conflicto => conflicto.FechaInicio)
                    .ToList();

                if (conflictosConsultorio.Count > 0)
                {
                    var nombreConsultorio =
                        conflictosConsultorio[0].NombreConsultorio;

                    var horariosTexto = string.Join(
                        ", ",
                        conflictosConsultorio.Select(conflicto =>
                            $"{conflicto.FechaInicio:dd/MM/yyyy} " +
                            $"de {conflicto.FechaInicio:HH:mm} " +
                            $"a {conflicto.FechaFin:HH:mm}"
                        )
                    );

                    throw new ApplicationException(
                        $"El consultorio \"{nombreConsultorio}\" " +
                        "impide actualizar los turnos futuros de la serie " +
                        "porque ya está ocupado en estos horarios: " +
                        $"{horariosTexto}."
                    );
                }

                var turnosDeProfesionales = await context.Turnos
                    .Where(turno =>
                        !turnoIds.Contains(turno.Id) &&
                        turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                        turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                        turno.FechaInicio < ultimaFechaFin &&
                        turno.FechaFin > primeraFechaInicio
                    )
                    .SelectMany(
                        turno => turno.TurnoProfesionales
                            .Where(relacion =>
                                profesionalIds.Contains(
                                    relacion.ProfesionalId
                                )
                            ),
                        (turno, relacion) => new
                        {
                            turno.FechaInicio,
                            turno.FechaFin,

                            NombreProfesional =
                                relacion.Profesionales != null
                                    ? relacion.Profesionales.Nombre
                                    : "Profesional"
                        }
                    )
                    .ToListAsync();

                var conflictosProfesionales = turnosDeProfesionales
                    .Where(turnoExistente =>
                        nuevasFechasInicio.Any(nuevaFechaInicio =>
                            turnoExistente.FechaInicio <
                                nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                            turnoExistente.FechaFin > nuevaFechaInicio
                        )
                    )
                    .OrderBy(conflicto => conflicto.FechaInicio)
                    .ToList();

                if (conflictosProfesionales.Count > 0)
                {
                    var conflictosTexto = string.Join(
                        ", ",
                        conflictosProfesionales.Select(conflicto =>
                            $"\"{conflicto.NombreProfesional}\" " +
                            $"el {conflicto.FechaInicio:dd/MM/yyyy} " +
                            $"de {conflicto.FechaInicio:HH:mm} " +
                            $"a {conflicto.FechaFin:HH:mm}"
                        )
                    );

                    var inicioMensaje = conflictosProfesionales.Count == 1
                        ? "El profesional"
                        : "Los profesionales";

                    var verbo = conflictosProfesionales.Count == 1
                        ? "ya tiene"
                        : "ya tienen";

                    var bloqueo = conflictosProfesionales.Count == 1
                        ? "no permite"
                        : "no permiten";

                    throw new ApplicationException(
                        $"{inicioMensaje} {conflictosTexto} " +
                        $"{verbo} un turno y {bloqueo} actualizar " +
                        "los turnos futuros de la serie."
                    );
                }

                var turnosDePacientes = await context.Turnos
                    .Where(turno =>
                        !turnoIds.Contains(turno.Id) &&
                        turno.EstadoRegistro == EnumEstadoRegistro.activo &&
                        turno.EstadoTurno != EnumEstadoTurno.cancelado &&
                        turno.FechaInicio < ultimaFechaFin &&
                        turno.FechaFin > primeraFechaInicio
                    )
                    .SelectMany(
                        turno => turno.TurnoPacientes
                            .Where(relacion =>
                                pacienteIds.Contains(relacion.PacienteId)
                            ),
                        (turno, relacion) => new
                        {
                            turno.FechaInicio,
                            turno.FechaFin,

                            NombrePaciente = relacion.Pacientes != null
                                ? relacion.Pacientes.Nombre
                                : "Paciente"
                        }
                    )
                    .ToListAsync();

                var conflictosPacientes = turnosDePacientes
                    .Where(turnoExistente =>
                        nuevasFechasInicio.Any(nuevaFechaInicio =>
                            turnoExistente.FechaInicio <
                                nuevaFechaInicio.AddMinutes(duracionMinutos) &&
                            turnoExistente.FechaFin > nuevaFechaInicio
                        )
                    )
                    .OrderBy(conflicto => conflicto.FechaInicio)
                    .ToList();

                if (conflictosPacientes.Count > 0)
                {
                    var conflictosTexto = string.Join(
                        ", ",
                        conflictosPacientes.Select(conflicto =>
                            $"\"{conflicto.NombrePaciente}\" " +
                            $"el {conflicto.FechaInicio:dd/MM/yyyy} " +
                            $"de {conflicto.FechaInicio:HH:mm} " +
                            $"a {conflicto.FechaFin:HH:mm}"
                        )
                    );

                    var inicioMensaje = conflictosPacientes.Count == 1
                        ? "El paciente"
                        : "Los pacientes";

                    var verbo = conflictosPacientes.Count == 1
                        ? "ya tiene"
                        : "ya tienen";

                    var bloqueo = conflictosPacientes.Count == 1
                        ? "no permite"
                        : "no permiten";

                    throw new ApplicationException(
                        $"{inicioMensaje} {conflictosTexto} " +
                        $"{verbo} un turno y {bloqueo} actualizar " +
                        "los turnos futuros de la serie."
                    );
                }
            }

            var obrasSocialesGuardadas = turnosSerie
                .SelectMany(turno =>
                    turno.TurnoPacientes.Select(relacion => new
                    {
                        TurnoId = turno.Id,
                        relacion.PacienteId,
                        relacion.TipoObraSocialId,
                        relacion.NombreObraSocial
                    })
                )
                .ToDictionary(
                    item => (item.TurnoId, item.PacienteId),
                    item => new
                    {
                        item.TipoObraSocialId,
                        item.NombreObraSocial
                    }
                );

            var asistenciasGuardadas = turnosSerie
                .SelectMany(turno =>
                    turno.TurnoPacientes.Select(relacion => new
                    {
                        TurnoId = turno.Id,
                        relacion.PacienteId,
                        relacion.Asistencia
                    })
                )
                .ToDictionary(
                    item => (item.TurnoId, item.PacienteId),
                    item => item.Asistencia
                );

            var datosPacientesActuales = await context.Pacientes
                .Where(paciente => pacienteIds.Contains(paciente.Id))
                .Select(paciente => new
                {
                    paciente.Id,
                    paciente.TipoObraSocialId,

                    NombreObraSocial = paciente.TipoObraSociales != null
                        ? paciente.TipoObraSociales.Tipo
                        : null
                })
                .ToDictionaryAsync(paciente => paciente.Id);

            if (datosPacientesActuales.Count != pacienteIds.Count)
            {
                throw new ApplicationException(
                    "Uno de los pacientes seleccionados ya no está disponible. " +
                    "Actualizá la página e intentá nuevamente."
                );
            }

            try
            {
                foreach (var turno in turnosSerie)
                {
                    var fechaTurno = DateOnly.FromDateTime(
                        turno.FechaInicio
                    );

                    var nuevaFechaInicio = DateTime.SpecifyKind(
                        fechaTurno.ToDateTime(dto.Hora),
                        DateTimeKind.Utc
                    );

                    turno.FechaInicio = nuevaFechaInicio;
                    turno.FechaFin =
                        nuevaFechaInicio.AddMinutes(duracionMinutos);

                    turno.EstadoTurno = dto.EstadoTurno;
                    turno.TipoTurnoId = tipoTurnoId;
                    turno.TipoConsultorioId = dto.TipoConsultorioId;

                }

                var nuevasRelacionesProfesionales = turnosSerie
                    .SelectMany(turno =>
                        profesionalIds.Select(profesionalId =>
                            new TurnoProfesional
                            {
                                TurnoId = turno.Id,
                                ProfesionalId = profesionalId
                            }
                        )
                    )
                    .ToList();

                var nuevasRelacionesPacientes = turnosSerie
                    .SelectMany(turno =>
                        pacienteIds.Select(pacienteId =>
                        {
                            var datosActuales =
                                datosPacientesActuales[pacienteId];

                            var teniaObraSocialGuardada =
                                obrasSocialesGuardadas.TryGetValue(
                                    (turno.Id, pacienteId),
                                    out var datosGuardados
                                ) &&
                                (
                                    datosGuardados.TipoObraSocialId.HasValue ||
                                    !string.IsNullOrWhiteSpace(
                                        datosGuardados.NombreObraSocial
                                    )
                                );

                            return new TurnoPaciente
                            {
                                TurnoId = turno.Id,
                                PacienteId = pacienteId,

                                Asistencia = AsistenciaAlEditar(estadosAnteriores[turno.Id], dto.EstadoTurno,
                                    asistenciasGuardadas.GetValueOrDefault((turno.Id, pacienteId))),

                                TipoObraSocialId = teniaObraSocialGuardada
                                    ? datosGuardados!.TipoObraSocialId
                                    : datosActuales.TipoObraSocialId,

                                NombreObraSocial = teniaObraSocialGuardada
                                    ? datosGuardados!.NombreObraSocial
                                    : datosActuales.NombreObraSocial,

                                EstadoRegistro = EnumEstadoRegistro.activo
                            };
                        })
                    )
                    .ToList();

                var nuevasRelacionesPrestaciones = turnosSerie
                    .SelectMany(turno =>
                        profesionalPrestaciones.Select(seleccion =>
                            new TurnoTipoPrestacion
                            {
                                TurnoId = turno.Id,
                                ProfesionalId = seleccion.ProfesionalId,
                                TipoPrestacionId = seleccion.TipoPrestacionId,
                                EstadoRegistro = EnumEstadoRegistro.activo
                            }
                        )
                    )
                    .ToList();

                foreach (var turno in turnosSerie)
                    SincronizarRelacionesTurno(turno,
                        nuevasRelacionesProfesionales.Where(p => p.TurnoId == turno.Id).ToList(),
                        nuevasRelacionesPacientes.Where(p => p.TurnoId == turno.Id).ToList(),
                        nuevasRelacionesPrestaciones.Where(p => p.TurnoId == turno.Id).ToList());

                await context.SaveChangesAsync();
                if (transaccion is not null) await transaccion.CommitAsync();

                return true;
            }
            catch
            {
                if (transaccion is not null) await transaccion.RollbackAsync();
                throw;
            }
        }

        public Task<bool> CambiarEstadoTurno(int id, EnumEstadoTurno estado) =>
            CambiarEstadoTurno(id, estado, false);

        public async Task<bool> CambiarEstadoTurno(int id, EnumEstadoTurno estado, bool confirmarSobrescritura)
        {
            if (estado != EnumEstadoTurno.reservado &&
                estado != EnumEstadoTurno.atendido &&
                estado != EnumEstadoTurno.cancelado &&
                estado != EnumEstadoTurno.ausente)
            {
                throw new ApplicationException(
                    "Seleccioná un estado válido."
                );
            }

            await using var transaccionPropia = context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" &&
                context.Database.CurrentTransaction is null
                    ? await context.Database.BeginTransactionAsync()
                    : null;
            await BloquearAsistenciasTurno(id);
            var turno = await context.Turnos
                .Include(t => t.TurnoProfesionales)
                .Include(t => t.TurnoPacientes)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.EstadoRegistro == EnumEstadoRegistro.activo
                );

            if (turno is null)
            {
                return false;
            }

            if (turno.EstadoTurno == EnumEstadoTurno.cancelado &&
                estado != EnumEstadoTurno.cancelado)
            {
                var profesionalIds = turno.TurnoProfesionales
                    .Select(relacion => relacion.ProfesionalId)
                    .ToList();

                var pacienteIds = turno.TurnoPacientes
                    .Select(relacion => relacion.PacienteId)
                    .ToList();

                var existeConflicto = await context.Turnos
                    .AnyAsync(otro =>
                        otro.Id != turno.Id &&
                        otro.EstadoRegistro == EnumEstadoRegistro.activo &&
                        otro.EstadoTurno != EnumEstadoTurno.cancelado &&
                        otro.FechaInicio < turno.FechaFin &&
                        otro.FechaFin > turno.FechaInicio &&
                        (
                            otro.TipoConsultorioId == turno.TipoConsultorioId ||
                            otro.TurnoProfesionales.Any(relacion =>
                                profesionalIds.Contains(
                                    relacion.ProfesionalId
                                )
                            ) ||
                            otro.TurnoPacientes.Any(relacion =>
                                pacienteIds.Contains(relacion.PacienteId)
                            )
                        )
                    );

                if (existeConflicto)
                {
                    throw new ApplicationException(
                        "No se puede reactivar el turno porque el consultorio, " +
                        "un profesional o un paciente ya tiene otro turno " +
                        "en ese horario."
                    );
                }
            }

            if (estado != turno.EstadoTurno &&
                (estado == EnumEstadoTurno.cancelado || estado == EnumEstadoTurno.reservado))
                await ValidarTurnosSinLiquidacion(new[] { turno.Id });

            var pacientesActivos = turno.TurnoPacientes
                .Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo)
                .ToList();

            if (estado == EnumEstadoTurno.cancelado &&
                pacientesActivos.Any(p => p.Asistencia.HasValue))
            {
                throw new ApplicationException(
                    "No podés cancelar este turno mientras tenga asistencias registradas.");
            }

            if (estado == EnumEstadoTurno.atendido && pacientesActivos.Count > 0 &&
                pacientesActivos.All(p => p.Asistencia == EnumAsistenciaPaciente.ausente))
            {
                throw new ApplicationException(
                    "Todos los pacientes figuran como ausentes. Revisá las asistencias antes de marcar el turno como Completado.");
            }

            if (estado == EnumEstadoTurno.ausente && !confirmarSobrescritura &&
                pacientesActivos.Any(p => p.Asistencia == EnumAsistenciaPaciente.asistio))
            {
                throw new ApplicationException(
                    "Este turno tiene pacientes que asistieron. Confirmá la modificación de sus asistencias antes de marcarlo como Ausente.");
            }

            if ((estado == EnumEstadoTurno.atendido || estado == EnumEstadoTurno.ausente) &&
                pacientesActivos.Any(p => !p.Asistencia.HasValue) &&
                turno.FechaInicio > HoraActualAgenda())
            {
                throw new ApplicationException(
                    "Podés registrar asistencias a partir del horario de inicio del turno.");
            }

            if (estado != turno.EstadoTurno && pacientesActivos.Count == 0)
                await ValidarTurnosSinLiquidacion(new[] { turno.Id });
            var protegidos = await PacientesProtegidosPorLiquidacion(turno);
            if (pacientesActivos.Any(p => protegidos.Contains(p.PacienteId) &&
                ((estado == EnumEstadoTurno.ausente && p.Asistencia != EnumAsistenciaPaciente.ausente) ||
                 (estado == EnumEstadoTurno.atendido && !p.Asistencia.HasValue) ||
                 estado == EnumEstadoTurno.cancelado)))
                throw new ApplicationException("El cambio de estado afecta pacientes liquidados. Primero corregí la liquidación.");

            turno.EstadoTurno = estado;

            foreach (var paciente in pacientesActivos)
            {
                if (estado == EnumEstadoTurno.ausente)
                    paciente.Asistencia = EnumAsistenciaPaciente.ausente;
                else if (estado == EnumEstadoTurno.atendido && !paciente.Asistencia.HasValue)
                    paciente.Asistencia = EnumAsistenciaPaciente.asistio;
            }

            await context.SaveChangesAsync();
            if (transaccionPropia is not null) await transaccionPropia.CommitAsync();

            return true;
        }


        public async Task<int> CancelarTurnos(int turnoId, bool cancelarSiguientes)
        {
            await using var transaccion =
                await context.Database.BeginTransactionAsync();

            try
            {
                var turnoSeleccionado = await context.Turnos.AsNoTracking()
                    .FirstOrDefaultAsync(t =>
                        t.Id == turnoId &&
                        t.EstadoRegistro == EnumEstadoRegistro.activo);

                if (turnoSeleccionado is null)
                {
                    throw new ApplicationException(
                        "No encontramos el turno seleccionado.");
                }

                if (cancelarSiguientes &&
                    !turnoSeleccionado.SerieTurnoId.HasValue)
                {
                    throw new ApplicationException(
                        "Este turno no pertenece a una serie recurrente.");
                }

                List<Turno> turnosACancelar;

                if (cancelarSiguientes)
                {
                    turnosACancelar = await context.Turnos.AsNoTracking()
                        .Where(t =>
                            t.SerieTurnoId ==
                                turnoSeleccionado.SerieTurnoId &&
                            t.EstadoRegistro ==
                                EnumEstadoRegistro.activo &&
                            t.FechaInicio >=
                                turnoSeleccionado.FechaInicio &&
                            t.EstadoTurno ==
                                EnumEstadoTurno.reservado)
                        .OrderBy(t => t.FechaInicio)
                        .ToListAsync();
                }
                else
                {
                    turnosACancelar = turnoSeleccionado.EstadoTurno ==
                        EnumEstadoTurno.reservado
                            ? new List<Turno> { turnoSeleccionado }
                            : new List<Turno>();
                }

                if (turnosACancelar.Count == 0)
                {
                    throw new ApplicationException(
                        "No hay turnos reservados para cancelar.");
                }

                var idsACancelar = turnosACancelar.Select(t => t.Id).OrderBy(id => id).ToList();
                foreach (var id in idsACancelar)
                    await BloquearAsistenciasTurno(id);

                var turnosBloqueados = await context.Turnos
                    .Where(t => idsACancelar.Contains(t.Id) &&
                        t.EstadoRegistro == EnumEstadoRegistro.activo &&
                        t.EstadoTurno == EnumEstadoTurno.reservado)
                    .ToListAsync();
                if (turnosBloqueados.Count != idsACancelar.Count ||
                    turnosBloqueados.Any(t => !turnosACancelar.Any(original => original.Id == t.Id &&
                        original.FechaInicio == t.FechaInicio && original.SerieTurnoId == t.SerieTurnoId)))
                    throw new ApplicationException("Los turnos cambiaron. Volvé a abrir el detalle antes de cancelar.");
                turnosACancelar = turnosBloqueados;

                await ValidarTurnosSinLiquidacion(idsACancelar);
                var turnoConAsistencia = await context.Turnos
                    .Where(t => idsACancelar.Contains(t.Id) &&
                        t.TurnoPacientes.Any(p =>
                            p.EstadoRegistro == EnumEstadoRegistro.activo &&
                            p.Asistencia.HasValue))
                    .OrderBy(t => t.FechaInicio)
                    .Select(t => new { t.FechaInicio })
                    .FirstOrDefaultAsync();

                if (turnoConAsistencia is not null)
                {
                    throw new ApplicationException(
                        $"No podés cancelar el turno del {turnoConAsistencia.FechaInicio:dd/MM/yyyy HH:mm} " +
                        "porque tiene asistencias registradas. Cambialas a Sin registrar antes de cancelar. " +
                        "No se canceló ningún turno.");
                }

                foreach (var turno in turnosACancelar)
                {
                    turno.EstadoTurno = EnumEstadoTurno.cancelado;
                }

                await context.SaveChangesAsync();
                await transaccion.CommitAsync();

                return turnosACancelar.Count;
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        }

        private async Task ValidarTurnosSinLiquidacion(IEnumerable<int> ids)
        {
            var turnoIds = ids.Distinct().ToList();
            var protegido = await context.Turnos
                .Where(t => turnoIds.Contains(t.Id) &&
                    ((t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo) ||
                     (t.DetalleLiquidacion != null &&
                      t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                      t.DetalleLiquidacion.Liquidaciones != null &&
                      t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo) ||
                     context.DetalleLiquidacionTurnos.Any(dt => dt.TurnoId == t.Id &&
                        dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                        dt.DetalleLiquidacion != null &&
                        dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                        dt.DetalleLiquidacion.Liquidaciones != null &&
                        dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo)))
                .OrderBy(t => t.FechaInicio)
                .Select(t => new { t.FechaInicio })
                .FirstOrDefaultAsync();

            if (protegido is not null)
                throw new ApplicationException(
                    $"El turno del {protegido.FechaInicio:dd/MM/yyyy HH:mm} tiene una liquidación activa. " +
                    "Primero corregí la liquidación. No se modificó ningún turno.");
        }

        private async Task<HashSet<int>> PacientesProtegidosPorLiquidacion(Turno turno)
        {
            var vinculos = await context.DetalleLiquidacionTurnos.AsNoTracking()
                .Where(dt => dt.TurnoId == turno.Id &&
                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                    dt.DetalleLiquidacion != null &&
                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                    dt.DetalleLiquidacion.Liquidaciones != null &&
                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo)
                .Select(dt => dt.PacienteId).ToListAsync();

            var legadoActivo = await context.Turnos.AnyAsync(t => t.Id == turno.Id &&
                ((t.Liquidacion != null && t.Liquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                    !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.Liquidacion.ProfesionalId)) ||
                 (t.DetalleLiquidacion != null &&
                    t.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                    t.DetalleLiquidacion.Liquidaciones != null &&
                    t.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                    !context.DetalleLiquidacionTurnos.Any(dt =>
                                    dt.TurnoId == t.Id &&
                                    dt.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion != null &&
                                    dt.DetalleLiquidacion.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones != null &&
                                    dt.DetalleLiquidacion.Liquidaciones.EstadoRegistro == EnumEstadoRegistro.activo &&
                                    dt.DetalleLiquidacion.Liquidaciones.ProfesionalId == t.DetalleLiquidacion.Liquidaciones.ProfesionalId))));

            return legadoActivo || vinculos.Any(p => !p.HasValue)
                ? turno.TurnoPacientes.Select(p => p.PacienteId).ToHashSet()
                : vinculos.Where(p => p.HasValue).Select(p => p.GetValueOrDefault()).ToHashSet();
        }

        private async Task BloquearAsistenciasTurno(int turnoId)
        {
            if (context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM \"Turnos\" WHERE \"Id\" = {turnoId} FOR UPDATE");
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM \"TurnoPaciente\" WHERE \"TurnoId\" = {turnoId} FOR UPDATE");
            }
        }

        public async Task<bool> RegistrarAsistenciasPendientes(int turnoId, int[] pacientesEsperados)
        {
            await using var transaccionPropia = context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" &&
                context.Database.CurrentTransaction is null
                    ? await context.Database.BeginTransactionAsync()
                    : null;
            await BloquearAsistenciasTurno(turnoId);
            var turno = await context.Turnos.Include(t => t.TurnoPacientes)
                .FirstOrDefaultAsync(t => t.Id == turnoId && t.EstadoRegistro == EnumEstadoRegistro.activo);
            if (turno is null) return false;
            if (turno.EstadoTurno == EnumEstadoTurno.cancelado)
                throw new ApplicationException("No podés registrar asistencias en un turno cancelado.");
            if (turno.FechaInicio > HoraActualAgenda())
                throw new ApplicationException("Podés registrar asistencias a partir del horario de inicio del turno.");

            var pacientes = turno.TurnoPacientes.Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo).ToList();
            var pendientes = pacientes.Where(p => !p.Asistencia.HasValue).ToList();
            if (pacientes.Count < 2 || pendientes.Count == 0 ||
                !pendientes.Select(p => p.PacienteId).OrderBy(id => id).SequenceEqual(pacientesEsperados.OrderBy(id => id)))
                throw new ApplicationException("Las asistencias pendientes cambiaron. Volvé a abrir el detalle y revisalas antes de confirmar.");

            var protegidos = await PacientesProtegidosPorLiquidacion(turno);
            if (pendientes.Any(p => protegidos.Contains(p.PacienteId)))
                throw new ApplicationException("Hay asistencias pendientes protegidas por una liquidación. No se modificó ninguna asistencia.");

            foreach (var paciente in pendientes)
                paciente.Asistencia = EnumAsistenciaPaciente.asistio;
            turno.EstadoTurno = ReglasTurno.EstadoSegunAsistencias(
                turno.EstadoTurno, pacientes.Select(p => p.Asistencia).ToList());
            await context.SaveChangesAsync();
            if (transaccionPropia is not null) await transaccionPropia.CommitAsync();
            return true;
        }

        public async Task<bool> CambiarAsistenciaPaciente(int turnoId, int pacienteId, EnumAsistenciaPaciente? asistencia)
        {
            if (asistencia.HasValue &&
                asistencia.Value != EnumAsistenciaPaciente.asistio &&
                asistencia.Value != EnumAsistenciaPaciente.ausente)
            {
                throw new ApplicationException(
                    "Seleccioná una asistencia válida."
                );
            }

            await using var transaccionPropia = context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" &&
                context.Database.CurrentTransaction is null
                    ? await context.Database.BeginTransactionAsync()
                    : null;
            await BloquearAsistenciasTurno(turnoId);
            var turno = await context.Turnos
                .Include(t => t.TurnoPacientes)
                .FirstOrDefaultAsync(t => t.Id == turnoId &&
                    t.EstadoRegistro == EnumEstadoRegistro.activo);

            if (turno is null)
                return false;

            var pacientes = turno.TurnoPacientes
                .Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo).ToList();
            var relacion = pacientes.FirstOrDefault(p => p.PacienteId == pacienteId);
            if (relacion is null)
                return false;

            if (turno.EstadoTurno == EnumEstadoTurno.cancelado)
                throw new ApplicationException("No podés registrar asistencias en un turno cancelado.");

            if (turno.FechaInicio > HoraActualAgenda())
                throw new ApplicationException("Podés registrar asistencias a partir del horario de inicio del turno.");

            if (relacion.Asistencia == asistencia)
                return true;

            if ((await PacientesProtegidosPorLiquidacion(turno)).Contains(pacienteId))
                throw new ApplicationException("No podés modificar esta asistencia porque el paciente está liquidado. Primero corregí la liquidación.");

            relacion.Asistencia = asistencia;
            turno.EstadoTurno = ReglasTurno.EstadoSegunAsistencias(
                turno.EstadoTurno, pacientes.Select(p => p.Asistencia).ToList());

            await context.SaveChangesAsync();
            if (transaccionPropia is not null) await transaccionPropia.CommitAsync();

            return true;
        }

    }
}