using System.Reflection;
using System.Security.Claims;
using CentroSenderos_2026_BD;
using CentroSenderos_2026_Repositorio.Repositorios;
using CentroSenderos_2026_Server.Controllers;
using CentroSenderos_2026_Shared.DTO;
using CentroSenderos_2026_Shared.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CentroSenderos_2026.Tests.Unitarias.Turnos;

public class TurnoControllerApiTests
{
    private static ApplicationDbContext CrearContexto(SqliteConnection conexion) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .Options);

    private static TurnoController CrearControlador(ApplicationDbContext db)
    {
        var controlador = new TurnoController(
            new TurnoRepositorio(db),
            NullLogger<TurnoController>.Instance,
            db);

        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.Role, "admin") },
                    "Pruebas"))
            }
        };

        return controlador;
    }

    [Fact]
    public void ControladorTurnos_ExponeRutaYPoliticaDeAutorizacion()
    {
        var tipo = typeof(TurnoController);
        var ruta = tipo.GetCustomAttribute<RouteAttribute>();
        var autorizacion = tipo.GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>();

        Assert.Equal("api/turno", ruta?.Template);
        Assert.Equal("EsProfesional", autorizacion?.Policy);
        Assert.NotNull(tipo.GetCustomAttribute<ApiControllerAttribute>());
    }

    [Fact]
    public async Task Api_Post_DTOInvalido_Devuelve400SinCrearTurno()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = CrearContexto(conexion);
        var respuesta = await CrearControlador(db).Post(new TurnoDTO());

        Assert.IsType<BadRequestObjectResult>(respuesta);
    }

    [Fact]
    public async Task Api_Put_DTOInvalido_Devuelve400SinModificarTurno()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = CrearContexto(conexion);
        var respuesta = await CrearControlador(db).Put(-1, new TurnoDTO());

        Assert.IsType<BadRequestObjectResult>(respuesta);
    }

    [Fact]
    public async Task Api_CambiarEstado_EnumInvalido_Devuelve400()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = CrearContexto(conexion);
        var respuesta = await CrearControlador(db).CambiarEstado(
            -1, (EnumEstadoTurno)999);

        Assert.IsType<BadRequestObjectResult>(respuesta);
    }

    [Fact]
    public async Task Api_CambiarAsistencia_EnumInvalido_Devuelve400()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = CrearContexto(conexion);
        var respuesta = await CrearControlador(db).CambiarAsistenciaPaciente(
            -1, -1, new TurnoPacienteAsistenciaDTO
            {
                Asistencia = (EnumAsistenciaPaciente)999
            });

        Assert.IsType<BadRequestObjectResult>(respuesta);
    }

    [Fact]
    public async Task Api_RegistrarAsistenciasPendientes_ListaVacia_Devuelve400()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = CrearContexto(conexion);
        var respuesta = await CrearControlador(db).RegistrarAsistenciasPendientes(
            -1, Array.Empty<int>());

        Assert.IsType<BadRequestObjectResult>(respuesta);
    }
}
