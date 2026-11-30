namespace CentroSenderos_2026_Shared.DTO;

public class TurnoFiltrosDTO
{
    public List<TurnoFiltroOpcionDTO> Tipos { get; set; } = new();
    public List<TurnoFiltroOpcionDTO> Profesionales { get; set; } = new();
    public List<TurnoFiltroOpcionDTO> Pacientes { get; set; } = new();
    public List<TurnoFiltroOpcionDTO> Areas { get; set; } = new();
    public List<TurnoFiltroOpcionDTO> Prestaciones { get; set; } = new();
}

public class TurnoFiltroOpcionDTO
{
    public string Valor { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
