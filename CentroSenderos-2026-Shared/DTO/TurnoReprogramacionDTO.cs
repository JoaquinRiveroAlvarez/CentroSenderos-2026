namespace CentroSenderos_2026_Shared.DTO;

public sealed record TurnoReprogramacionDTO(DateOnly Fecha, TimeOnly Hora, DateTime InicioOriginal,
    int? ConsultorioDestinoId = null, int? ConsultorioOriginalId = null);
