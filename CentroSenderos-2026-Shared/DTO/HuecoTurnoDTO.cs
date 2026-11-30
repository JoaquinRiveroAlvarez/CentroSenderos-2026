namespace CentroSenderos_2026_Shared.DTO;

public sealed record HuecoTurnoDTO(DateOnly Fecha, TimeOnly Hora, TimeOnly HoraFin, int ConsultorioId, string Consultorio);
