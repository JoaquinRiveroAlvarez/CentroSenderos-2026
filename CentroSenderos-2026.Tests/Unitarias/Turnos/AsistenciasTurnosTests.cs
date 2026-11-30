using CentroSenderos_2026_BD;
using CentroSenderos_2026_BD.Datos.Entity;
using CentroSenderos_2026_Repositorio.Repositorios;
using CentroSenderos_2026_Shared.Enum;
using CentroSenderos_2026_Shared.Reglas;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CentroSenderos_2026.Tests.Unitarias.Turnos;

public class AsistenciasTurnosTests
{
    [Theory]
    [InlineData(EnumEstadoTurno.reservado, null, null, EnumEstadoTurno.reservado)]
    [InlineData(EnumEstadoTurno.reservado, EnumAsistenciaPaciente.asistio, null, EnumEstadoTurno.reservado)]
    [InlineData(EnumEstadoTurno.reservado, EnumAsistenciaPaciente.ausente, null, EnumEstadoTurno.reservado)]
    [InlineData(EnumEstadoTurno.reservado, EnumAsistenciaPaciente.ausente, EnumAsistenciaPaciente.ausente, EnumEstadoTurno.ausente)]
    [InlineData(EnumEstadoTurno.reservado, EnumAsistenciaPaciente.asistio, EnumAsistenciaPaciente.ausente, EnumEstadoTurno.atendido)]
    [InlineData(EnumEstadoTurno.ausente, EnumAsistenciaPaciente.asistio, null, EnumEstadoTurno.atendido)]
    [InlineData(EnumEstadoTurno.cancelado, EnumAsistenciaPaciente.asistio, EnumAsistenciaPaciente.asistio, EnumEstadoTurno.cancelado)]
    [InlineData(EnumEstadoTurno.atendido, EnumAsistenciaPaciente.asistio, null, EnumEstadoTurno.atendido)]
    public void EstadoDerivado(EnumEstadoTurno actual, EnumAsistenciaPaciente? primero,
        EnumAsistenciaPaciente? segundo, EnumEstadoTurno esperado)
    {
        Assert.Equal(esperado, ReglasTurno.EstadoSegunAsistencias(actual, new[] { primero, segundo }));
    }

    [Fact]
    public void SinPacientes_ConservaEstado()
    {
        Assert.Equal(EnumEstadoTurno.reservado, ReglasTurno.EstadoSegunAsistencias(
            EnumEstadoTurno.reservado, Array.Empty<EnumAsistenciaPaciente?>()));
    }

    private static async Task<Turno> Preparar(ApplicationDbContext db, bool futuro = false)
    {
        await db.Database.EnsureCreatedAsync();
        var inicio = DateTime.UtcNow.AddDays(futuro ? 2 : -2);
        var obra = new TipoObraSocial { Tipo = "Prueba" };
        var diagnostico = new TipoDiagnostico { Tipo = "Prueba" };
        var turno = new Turno
        {
            EstadoRegistro = EnumEstadoRegistro.activo,
            EstadoTurno = EnumEstadoTurno.reservado,
            FechaInicio = inicio,
            FechaFin = inicio.AddMinutes(40),
            TipoTurnos = new TipoTurno { Tipo = "Grupal", DuracionMinutos = 40 },
            TipoConsultorios = new TipoConsultorio { Tipo = "Sala" }
        };
        for (int i = 1; i <= 2; i++)
            turno.TurnoPacientes.Add(new TurnoPaciente
            {
                EstadoRegistro = EnumEstadoRegistro.activo,
                Pacientes = new Paciente
                {
                    Nombre = $"Paciente {i}", DNI = $"1234567{i}", NumeroAfiliado = i,
                    Telefono = "123", Domicilio = "Calle", TipoObraSociales = obra,
                    TipoDiagnosticos = diagnostico
                }
            });
        db.Turnos.Add(turno);
        await db.SaveChangesAsync();
        return turno;
    }

    private static async Task<DetalleLiquidacionTurno> Liquidar(ApplicationDbContext db, Turno turno, int? pacienteId)
    {
        var vinculo = new DetalleLiquidacionTurno
        {
            EstadoRegistro = EnumEstadoRegistro.activo,
            TurnoId = turno.Id,
            PacienteId = pacienteId,
            DetalleLiquidacion = new DetalleLiquidacion
            {
                EstadoRegistro = EnumEstadoRegistro.activo,
                TipoModalidades = new TipoModalidad { Tipo = "Particular" },
                Liquidaciones = new Liquidacion
                {
                    EstadoRegistro = EnumEstadoRegistro.activo,
                    NumeroLiquidacion = "LIQ-PRUEBA",
                    FechaDesde = turno.FechaInicio.Date,
                    FechaHasta = turno.FechaFin.Date,
                    Profesionales = new Profesional
                    {
                        Nombre = "Profesional", Area = "Salud", Cuit = "20123456786",
                        MP = "1", RNP = "1", Telefono = "123", Email = "prueba@example.test"
                    }
                }
            }
        };
        db.DetalleLiquidacionTurnos.Add(vinculo);
        await db.SaveChangesAsync();
        return vinculo;
    }

    private static ApplicationDbContext Contexto(SqliteConnection conexion) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conexion).Options);

    [Fact]
    public async Task LiquidacionParcial_ProtegeSoloPacienteVinculado_YPermiteCorregirAlLiberar()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = Contexto(conexion);
        var turno = await Preparar(db);
        var a = turno.TurnoPacientes[0];
        var b = turno.TurnoPacientes[1];
        var repo = new TurnoRepositorio(db);
        Assert.True(await repo.CambiarAsistenciaPaciente(turno.Id, a.PacienteId, EnumAsistenciaPaciente.asistio));
        var vinculo = await Liquidar(db, turno, a.PacienteId);
        await Assert.ThrowsAsync<ApplicationException>(() => repo.CambiarAsistenciaPaciente(turno.Id, a.PacienteId, EnumAsistenciaPaciente.ausente));
        Assert.True(await repo.CambiarAsistenciaPaciente(turno.Id, b.PacienteId, EnumAsistenciaPaciente.ausente));
        var detalle = (await repo.SelectPorId(turno.Id))!;
        Assert.True(detalle.PacientesDetalle.Single(p => p.PacienteId == a.PacienteId).AsistenciaProtegida);
        Assert.False(detalle.PacientesDetalle.Single(p => p.PacienteId == b.PacienteId).AsistenciaProtegida);
        await Assert.ThrowsAsync<ApplicationException>(() => repo.CambiarEstadoTurno(turno.Id, EnumEstadoTurno.ausente, true));
        await Assert.ThrowsAsync<ApplicationException>(() => repo.DeleteTurno(turno.Id));
        db.DetalleLiquidacionTurnos.Remove(vinculo);
        await db.SaveChangesAsync();
        Assert.True(await repo.CambiarAsistenciaPaciente(turno.Id, a.PacienteId, EnumAsistenciaPaciente.ausente));
        Assert.Equal(EnumEstadoTurno.ausente, turno.EstadoTurno);
    }

    [Fact]
    public async Task RegistroMasivo_ConPendienteLiquidado_NoModificaNinguno()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = Contexto(conexion);
        var turno = await Preparar(db);
        await Liquidar(db, turno, turno.TurnoPacientes[0].PacienteId);
        var repo = new TurnoRepositorio(db);
        await Assert.ThrowsAsync<ApplicationException>(() => repo.RegistrarAsistenciasPendientes(
            turno.Id, turno.TurnoPacientes.Select(p => p.PacienteId).ToArray()));
        db.ChangeTracker.Clear();
        Assert.All(await db.Turnos.Where(t => t.Id == turno.Id).SelectMany(t => t.TurnoPacientes).ToListAsync(),
            p => Assert.Null(p.Asistencia));
    }

    [Fact]
    public async Task TurnoFuturo_NoPermiteRegistrarAsistencia()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = Contexto(conexion);
        var turno = await Preparar(db, futuro: true);
        await Assert.ThrowsAsync<ApplicationException>(() => new TurnoRepositorio(db)
            .CambiarAsistenciaPaciente(turno.Id, turno.TurnoPacientes[0].PacienteId, EnumAsistenciaPaciente.asistio));
    }

    [Fact]
    public async Task TurnoCancelado_NoPermiteRegistrarAsistencia()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = Contexto(conexion);
        var turno = await Preparar(db);
        turno.EstadoTurno = EnumEstadoTurno.cancelado;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ApplicationException>(() => new TurnoRepositorio(db)
            .CambiarAsistenciaPaciente(turno.Id, turno.TurnoPacientes[0].PacienteId, EnumAsistenciaPaciente.asistio));
    }
}
