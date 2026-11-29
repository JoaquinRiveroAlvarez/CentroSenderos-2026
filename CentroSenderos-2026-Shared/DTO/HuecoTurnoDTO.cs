namespace CentroSenderos_2026_Shared.DTO;

public sealed record HuecoTurnoDTO(DateOnly Fecha, TimeOnly Hora, int ConsultorioId, string Consultorio);
