using System;
using CentroSenderos_2026_Shared.Enum;

namespace CentroSenderos_2026_Shared.DTO;

public class TurnoAsistenciaHistorialDTO
{
    public long Id { get; set; }
    public int TurnoId { get; set; }
    public int PacienteId { get; set; }
    public EnumAsistenciaPaciente? AsistenciaAnterior { get; set; }
    public EnumAsistenciaPaciente? AsistenciaNueva { get; set; }
    public string Origen { get; set; } = string.Empty;
    public DateTime FechaUtc { get; set; }
    public string? NombrePaciente { get; set; }
    public string? NombreResponsable { get; set; }
    public string? UsuarioId { get; set; }
}
