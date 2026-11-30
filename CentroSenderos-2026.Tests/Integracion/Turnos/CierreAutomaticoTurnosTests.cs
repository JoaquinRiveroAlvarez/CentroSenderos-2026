using CentroSenderos_2026.Tests.Infraestructura;
using CentroSenderos_2026_BD;
using CentroSenderos_2026_BD.Datos.Entity;
using CentroSenderos_2026_Shared.Enum;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CentroSenderos_2026.Tests.Integracion.Turnos;

public class CierreAutomaticoTurnosTests
{
    private sealed record TurnoPreparado(
        int Id,
        int[] PacienteIds,
        DateTime Desde,
        DateTime Limite);

    private static async Task<TurnoPreparado> PrepararTurno(ApplicationDbContext db)
    {
        var consultorioId = await db.TipoConsultorios
            .Where(c => c.EstadoRegistro == EnumEstadoRegistro.activo)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        Assert.True(consultorioId > 0,
            "Se necesita un consultorio activo en la base de testing.");

        var pacienteIds = await db.Pacientes
            .Where(p => p.EstadoRegistro == EnumEstadoRegistro.activo)
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .Take(2)
            .ToArrayAsync();

        Assert.True(pacienteIds.Length == 2,
            "Se necesitan dos pacientes activos en la base de testing.");

        var tipo = new TipoTurno
        {
            Tipo = $"TEST-CIERRE-{Guid.NewGuid():N}",
            DuracionMinutos = 30,
            EstadoRegistro = EnumEstadoRegistro.activo
        };

        db.Add(tipo);
        await db.SaveChangesAsync();

        var limite = DateTime.SpecifyKind(
            DateTime.UtcNow.AddHours(-24),
            DateTimeKind.Utc);
        var inicio = DateTime.SpecifyKind(
            limite.AddMinutes(-40),
            DateTimeKind.Utc);

        var turno = new Turno
        {
            TipoTurnoId = tipo.Id,
            TipoConsultorioId = consultorioId,
            FechaInicio = inicio,
            FechaFin = inicio.AddMinutes(30),
            EstadoRegistro = EnumEstadoRegistro.activo,
            EstadoTurno = EnumEstadoTurno.reservado,
            TurnoPacientes = pacienteIds.Select(pacienteId => new TurnoPaciente
            {
                PacienteId = pacienteId,
                EstadoRegistro = EnumEstadoRegistro.activo
            }).ToList()
        };

        db.Add(turno);
        await db.SaveChangesAsync();

        return new TurnoPreparado(
            turno.Id,
            pacienteIds,
            inicio.AddMinutes(-1),
            limite);
    }

    private static Task<int> EjecutarCierre(
        ApplicationDbContext db,
        TurnoPreparado turno) =>
        db.Database.SqlQuery<int>(
            $"SELECT senderos_cerrar_turnos({turno.Desde}, {turno.Limite}) AS \"Value\"")
            .SingleAsync();

    private static async Task AgregarLiquidacionActiva(
        ApplicationDbContext db,
        TurnoPreparado turno)
    {
        var detalle = new DetalleLiquidacion
        {
            EstadoRegistro = EnumEstadoRegistro.activo,
            TipoModalidades = new TipoModalidad { Tipo = $"TEST-MODALIDAD-{Guid.NewGuid():N}" },
            Liquidaciones = new Liquidacion
            {
                EstadoRegistro = EnumEstadoRegistro.activo,
                NumeroLiquidacion = $"TEST-LIQ-{Guid.NewGuid().ToString("N")[..16]}",
                FechaDesde = turno.Desde.Date,
                FechaHasta = turno.Limite.Date,
                Profesionales = new Profesional
                {
                    Nombre = "Profesional de prueba",
                    Area = "Salud",
                    Cuit = $"20{DateTime.UtcNow.Ticks % 1_000_000_000:D9}",
                    MP = "1",
                    RNP = "1",
                    Telefono = "123",
                    Email = $"cierre-{Guid.NewGuid():N}@example.test"
                }
            }
        };

        db.DetalleLiquidacionTurnos.Add(new DetalleLiquidacionTurno
        {
            EstadoRegistro = EnumEstadoRegistro.activo,
            TurnoId = turno.Id,
            PacienteId = turno.PacienteIds[0],
            DetalleLiquidacion = detalle
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task CierreAutomatico_SinAsistencias_CierraYRegistraOrigenAutomatico()
    {
        await using var db = BaseDePruebas.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var turno = await PrepararTurno(db);

        var cantidad = await EjecutarCierre(db, turno);

        Assert.True(cantidad > 0,
            "La función no cerró el turno elegible. Verificá que las migraciones de cierre estén aplicadas.");

        var estado = await db.Turnos.AsNoTracking()
            .Where(t => t.Id == turno.Id)
            .Select(t => t.EstadoTurno)
            .SingleAsync();

        var asistencias = await db.Set<TurnoPaciente>().AsNoTracking()
            .Where(p => p.TurnoId == turno.Id)
            .OrderBy(p => p.PacienteId)
            .Select(p => p.Asistencia)
            .ToListAsync();

        var historialAutomatico = await db.Database.SqlQuery<int>(
            $"SELECT count(*)::integer AS \"Value\" FROM \"TurnoAsistenciaHistorial\" WHERE \"TurnoId\" = {turno.Id} AND \"Origen\" = 'Automatico'")
            .SingleAsync();

        Assert.Equal(EnumEstadoTurno.atendido, estado);
        Assert.Equal(2, asistencias.Count);
        Assert.All(asistencias,
            asistencia => Assert.Equal(EnumAsistenciaPaciente.asistio, asistencia));
        Assert.Equal(2, historialAutomatico);
    }

    [Fact]
    public async Task CierreAutomatico_AsistenciaParcialRegistrada_NoCierraElTurno()
    {
        await using var db = BaseDePruebas.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var turno = await PrepararTurno(db);

        var paciente = await db.Set<TurnoPaciente>()
            .SingleAsync(p => p.TurnoId == turno.Id &&
                p.PacienteId == turno.PacienteIds[0]);
        paciente.Asistencia = EnumAsistenciaPaciente.asistio;
        await db.SaveChangesAsync();

        await EjecutarCierre(db, turno);

        var estado = await db.Turnos.AsNoTracking()
            .Where(t => t.Id == turno.Id)
            .Select(t => t.EstadoTurno)
            .SingleAsync();

        var asistencias = await db.Set<TurnoPaciente>().AsNoTracking()
            .Where(p => p.TurnoId == turno.Id)
            .OrderBy(p => p.PacienteId)
            .Select(p => p.Asistencia)
            .ToListAsync();

        Assert.Equal(EnumEstadoTurno.reservado, estado);
        Assert.Equal(EnumAsistenciaPaciente.asistio, asistencias[0]);
        Assert.Null(asistencias[1]);
    }

    [Fact]
    public async Task CierreAutomatico_NoCierraTurnoConLiquidacionActiva()
    {
        await using var db = BaseDePruebas.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var turno = await PrepararTurno(db);
        await AgregarLiquidacionActiva(db, turno);

        await EjecutarCierre(db, turno);

        var estado = await db.Turnos.AsNoTracking()
            .Where(t => t.Id == turno.Id)
            .Select(t => t.EstadoTurno)
            .SingleAsync();

        var asistencias = await db.Set<TurnoPaciente>().AsNoTracking()
            .Where(p => p.TurnoId == turno.Id)
            .Select(p => p.Asistencia)
            .ToListAsync();

        Assert.Equal(EnumEstadoTurno.reservado, estado);
        Assert.All(asistencias, asistencia => Assert.Null(asistencia));
    }

    [Fact]
    public async Task CierreAutomatico_CorreccionManualASinRegistrar_NoSeVuelveAEjecutar()
    {
        await using var db = BaseDePruebas.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var turno = await PrepararTurno(db);

        var cantidad = await EjecutarCierre(db, turno);
        Assert.True(cantidad > 0,
            "No se pudo preparar el cierre automático inicial.");

        var paciente = await db.Set<TurnoPaciente>()
            .SingleAsync(p => p.TurnoId == turno.Id &&
                p.PacienteId == turno.PacienteIds[0]);
        paciente.Asistencia = null;
        await db.SaveChangesAsync();

        await EjecutarCierre(db, turno);

        var estado = await db.Turnos.AsNoTracking()
            .Where(t => t.Id == turno.Id)
            .Select(t => t.EstadoTurno)
            .SingleAsync();

        var asistencias = await db.Set<TurnoPaciente>().AsNoTracking()
            .Where(p => p.TurnoId == turno.Id)
            .OrderBy(p => p.PacienteId)
            .Select(p => p.Asistencia)
            .ToListAsync();

        Assert.Equal(EnumEstadoTurno.atendido, estado);
        Assert.Null(asistencias[0]);
        Assert.Equal(EnumAsistenciaPaciente.asistio, asistencias[1]);
    }
}
