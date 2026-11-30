using CentroSenderos_2026_BD.Datos.Entity;
using CentroSenderos_2026_Shared.DTO;
using Modelado2025_1Repositorio.Repositorios;
using CentroSenderos_2026_Shared.Enum;

namespace CentroSenderos_2026_Repositorio.Repositorios
{
    public interface ITurnoRepositorio : IRepositorio<Turno>
    {
        Task<TurnoDTO?> SelectPorId(int id); // Para edición
        Task<List<TurnoListadoDTO>> SelectListaTurnos(); // Para listados
        async Task<List<TurnoListadoDTO>> SelectListaTurnos(int[]? idsPermitidos)
        {
            var turnos = await SelectListaTurnos();
            if (idsPermitidos is null) return turnos;
            var permitidos = new HashSet<int>(idsPermitidos);
            return turnos.FindAll(t => permitidos.Contains(t.Id));
        }
        Task<int> InsertarTurno(TurnoDTO dto);
        Task<List<HuecoTurnoDTO>> BuscarProximosHuecos(DateOnly fecha, int tipoTurnoId,
            List<int> profesionalIds, List<int> pacienteIds, int consultorioId, int? turnoIdExcluir = null, string? franja = null, TimeOnly? horaReferencia = null);
        Task<List<HuecoTurnoDTO>> BuscarHuecosReprogramacion(int id, DateOnly fecha, int? consultorioDestinoId, string? franja = null, TimeOnly? horaReferencia = null);
        Task<List<HorarioTurnoDTO>> HorariosReprogramacion(int id, DateOnly fecha, TimeOnly? hora = null, int? consultorioDestinoId = null);
        Task<DateTime?> ReprogramarTurno(int id, TurnoReprogramacionDTO cambio);
        Task<bool> ActualizarTurno(int id, TurnoDTO dto);
        //Task<List<TimeOnly>> HorariosDisponibles(
        //     DateOnly fecha,
        //     int tipoTurnoId,
        //     int consultorioId,
        //     List<int>? profesionalIds = null,
        //     List<int>? pacienteIds = null,
        //     int? turnoIdExcluir = null
        // );
        Task<List<TimeOnly>> HorariosDisponibles(DateOnly fecha, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null, int intervaloMinutos = 5);
        Task<List<HorarioTurnoDTO>> HorariosConOcupacion(DateOnly fecha, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null, int intervaloMinutos = 5, TimeOnly? hora = null, bool soloFuturos = false);
        Task<List<HorarioTurnoDTO>> HorariosSerie(int turnoId, int tipoTurnoId, int consultorioId,
            List<int> profesionalIds, List<int> pacienteIds, int intervaloMinutos, TimeOnly? hora) =>
            throw new System.NotSupportedException();
        Task<bool> EsHorarioDisponible(DateOnly fecha, TimeOnly hora, int tipoTurnoId, int consultorioId, List<int>? profesionalIds = null, List<int>? pacienteIds = null, int? turnoIdExcluir = null);
        Task<bool> DeleteTurno(int id);
        Task<bool> CambiarEstadoTurno(int id,CentroSenderos_2026_Shared.Enum.EnumEstadoTurno estado);
        Task<bool> CambiarEstadoTurno(int id, EnumEstadoTurno estado, bool confirmarSobrescritura) =>
            confirmarSobrescritura ? throw new System.NotSupportedException() : CambiarEstadoTurno(id, estado);
        Task<int> CancelarTurnos(int turnoId,bool cancelarSiguientes);
        Task<bool> RegistrarAsistenciasPendientes(int turnoId, int[] pacientesEsperados) =>
            throw new System.NotSupportedException();
        Task<bool> CambiarAsistenciaPaciente(int turnoId,int pacienteId,EnumAsistenciaPaciente? asistencia);
    }
}
