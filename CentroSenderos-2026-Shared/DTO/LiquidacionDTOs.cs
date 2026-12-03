using System;
using System.Collections.Generic;
using CentroSenderos_2026_Shared.Enum;

namespace CentroSenderos_2026_Shared.DTO
{
    public class LiquidacionResumenDTO
    {
        public int Id { get; set; }
        public string NumeroLiquidacion { get; set; } = string.Empty;
        public int ProfesionalId { get; set; }
        public string ProfesionalNombreCompleto { get; set; } = string.Empty;
        public int? SocioId { get; set; }
        public string? UsuarioResponsable { get; set; }
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public decimal TotalFacturacion { get; set; }
        public decimal TotalRetencion { get; set; }
        public decimal TotalSaldo { get; set; }
        public decimal TotalAbonado { get; set; }
        public decimal CobroProfesional { get; set; }
        public EnumEstadoPagoLiquidacion EstadoPago { get; set; }
        public int CantidadDetalles { get; set; }
        public List<string> Modalidades { get; set; } = new();
        public Dictionary<string, decimal> FacturacionPorModalidad { get; set; } = new();
        public bool Anulada { get; set; } = false;
        public string? AnuladoPor { get; set; }
        public DateTime? FechaAnulacion { get; set; }
    }

    public class LiquidacionListadoDTO : LiquidacionResumenDTO { }

    public class LiquidacionDTO
    {
        public int Id { get; set; }
        public string NumeroLiquidacion { get; set; } = string.Empty;
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public int ProfesionalId { get; set; }
        public string ProfesionalNombreCompleto { get; set; } = string.Empty;
        public int? SocioId { get; set; }
        public string SocioNombre { get; set; } = string.Empty;
        public string? UsuarioResponsable { get; set; }
        public EnumEstadoPagoLiquidacion EstadoPago { get; set; }
        public decimal TotalFacturacion { get; set; }
        public decimal TotalRetencion { get; set; }
        public decimal TotalSaldo { get; set; }
        public string? Observaciones { get; set; }
        public bool Anulada { get; set; } = false;
        public string? AnuladoPor { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public string? MotivoAnulacion { get; set; }
        public List<DetalleLiquidacionDTO> Detalles { get; set; } = new();
    }

    public class LiquidacionDetalleDTO : LiquidacionDTO { }

    public class DetalleLiquidacionDTO
    {
        public int Id { get; set; }
        public int LiquidacionId { get; set; }
        public int TipoModalidadId { get; set; }
        public string TipoModalidadNombre { get; set; } = string.Empty;
        public int? TipoPrestacionId { get; set; }
        public string? TipoPrestacionNombre { get; set; }
        public int? TipoObraSocialId { get; set; }
        public string? TipoObraSocialNombre { get; set; }
        public int? PacienteId { get; set; }
        public string? PacienteNombreCompleto { get; set; }
        public string? PacienteNombre { get => PacienteNombreCompleto; set => PacienteNombreCompleto = value; }
        public decimal MontoUnitario { get; set; }
        public int Cantidad { get; set; }
        public decimal? MontoModuloCompleto { get; set; }
        public int? CantidadModuloCompleto { get; set; }
        public decimal? MontoMedioModulo { get; set; }
        public int? CantidadMedioModulo { get; set; }
        public decimal MontoFacturacion { get; set; }
        public decimal Porcentaje { get; set; }
        public decimal Retencion { get; set; }
        public decimal Saldo { get; set; }
        public EnumEstadoPagoLiquidacion EstadoPago { get; set; }
        public string? Observaciones { get; set; }
        public int? TipoModalidadIdOriginal { get; set; }
        public int? TipoPrestacionIdOriginal { get; set; }
        public string? TipoPrestacionNombreOriginal { get; set; }
        public int? TipoObraSocialIdOriginal { get; set; }
        public string? TipoObraSocialNombreOriginal { get; set; }
        public int? PacienteIdOriginal { get; set; }
        public string? PacienteNombreOriginal { get; set; }
        public decimal? MontoUnitarioOriginal { get; set; }
        public int? CantidadOriginal { get; set; }
        public decimal? MontoModuloCompletoOriginal { get; set; }
        public int? CantidadModuloCompletoOriginal { get; set; }
        public decimal? MontoMedioModuloOriginal { get; set; }
        public int? CantidadMedioModuloOriginal { get; set; }
        public decimal? PorcentajeOriginal { get; set; }
        public bool ValoresModificadosManualmente { get; set; } = false;
        public bool SinCoincidenciaAgenda { get; set; } = false;
        public string? ResumenCambiosManuales { get; set; }
        public decimal SesionesCobradas { get; set; } = 0;
        public int CantidadTurnosAsignados { get; set; }
        public decimal RetencionCentroPesos { get => Retencion; set => Retencion = value; }
        public decimal MontoTotal { get => MontoFacturacion; set => MontoFacturacion = value; }
        public decimal PorcentajeRetencionCentro { get => Porcentaje; set => Porcentaje = value; }
        public decimal MontoCobroProfesional => MontoFacturacion - Retencion;
        public decimal MontoAbonado => Retencion - Saldo;
        public decimal SaldoPendiente { get => Saldo; set => Saldo = value; }
        public int CantidadSesiones { get => Cantidad; set => Cantidad = value; }
        public string ModalidadAtencion { get => TipoModalidadNombre; set => TipoModalidadNombre = value; }
        public string ObraSocialNombre { get => TipoObraSocialNombre ?? "Particular"; set => TipoObraSocialNombre = value; }
        public string TipoTurnoNombre { get => TipoPrestacionNombre ?? ""; set => TipoPrestacionNombre = value; }
        public List<TurnoLiquidacionItemDTO> TurnosAsociados { get; set; } = new();
    }

    public class TurnoPacienteItemLiquidacionDTO
    {
        public int PacienteId { get; set; }
        public string PacienteNombre { get; set; } = string.Empty;
        public int? TipoObraSocialId { get; set; }
        public string? ObraSocialNombre { get; set; }
        public EnumAsistenciaPaciente? Asistencia { get; set; }
    }

    public class TurnoLiquidacionItemDTO
    {
        public int TurnoId { get; set; }
        public int NumeroSesion { get; set; }
        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public string ConsultorioNombre { get; set; } = string.Empty;
        public string TipoTurnoNombre { get; set; } = string.Empty;
        public string TipoTurnoOriginal { get; set; } = string.Empty;
        public string Prestacion { get => TipoTurnoNombre; set => TipoTurnoNombre = value; }
        public EnumEstadoTurno EstadoTurno { get; set; }
        public EnumAsistenciaPaciente? EstadoPaciente { get; set; }
        public List<TurnoPacienteItemLiquidacionDTO> PacientesTurno { get; set; } = new();
        public int? ProfesionalId { get; set; }
        public string? ProfesionalNombre { get; set; }
        public string? ProfesionalNombreCompleto { get => ProfesionalNombre; set => ProfesionalNombre = value; }
        public int? PacienteId { get; set; }
        public string? PacienteNombre { get; set; }
        public string? PacienteNombreCompleto { get => PacienteNombre; set => PacienteNombre = value; }
        public int? TipoPrestacionId { get; set; }
        public string? TipoPrestacionNombre { get; set; }
        public int? TipoObraSocialId { get; set; }
        public int? ObraSocialId { get => TipoObraSocialId; set => TipoObraSocialId = value; }
        public string? TipoObraSocialNombre { get; set; }
        public string? ObraSocialNombre { get => TipoObraSocialNombre; set => TipoObraSocialNombre = value; }
        public string ObraSocial { get => TipoObraSocialNombre ?? "Particular"; set => TipoObraSocialNombre = value; }
        public int TipoModalidadId { get; set; } = 1;
        public bool EsModuloCompleto { get; set; } = false;
        public bool EsMedioModulo { get; set; } = false;
        public decimal MontoSugerido { get; set; }
        public decimal MontoSesion { get => MontoSugerido; set => MontoSugerido = value; }
        public decimal Monto { get => MontoSugerido; set => MontoSugerido = value; }
        public decimal PorcentajeRetencion { get; set; } = 20;
        public int? LiquidacionId { get; set; }
        public string? NumeroLiquidacion { get; set; }
    }

    public class GuardarLiquidacionDTO
    {
        public int Id { get; set; }
        public string? NumeroLiquidacion { get; set; }
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public int ProfesionalId { get; set; }
        public int? SocioId { get; set; }
        public string? UsuarioResponsable { get; set; }
        public EnumEstadoPagoLiquidacion EstadoPago { get; set; } = EnumEstadoPagoLiquidacion.Pendiente;
        public string? Observaciones { get; set; }
        public List<GuardarDetalleLiquidacionDTO> Detalles { get; set; } = new();
    }

    public class GuardarDetalleLiquidacionDTO
    {
        public int Id { get; set; }
        public int TipoModalidadId { get; set; }
        public string TipoModalidadNombre { get; set; } = string.Empty;
        public int? TipoPrestacionId { get; set; }
        public string? TipoPrestacionNombre { get; set; }
        public int? TipoObraSocialId { get; set; }
        public string? TipoObraSocialNombre { get; set; }
        public int? PacienteId { get; set; }
        public string? PacienteNombreCompleto { get; set; }
        public string? PacienteNombre { get => PacienteNombreCompleto; set => PacienteNombreCompleto = value; }
        public decimal MontoUnitario { get; set; }
        public int Cantidad { get; set; }
        public decimal? MontoModuloCompleto { get; set; }
        public int? CantidadModuloCompleto { get; set; }
        public decimal? MontoMedioModulo { get; set; }
        public int? CantidadMedioModulo { get; set; }
        public decimal MontoFacturacion { get; set; }
        public decimal Porcentaje { get; set; }
        public decimal Retencion { get; set; }
        public decimal Saldo { get; set; }
        public EnumEstadoPagoLiquidacion EstadoPago { get; set; }
        public string? Observaciones { get; set; }
        public int? TipoModalidadIdOriginal { get; set; }
        public int? TipoPrestacionIdOriginal { get; set; }
        public string? TipoPrestacionNombreOriginal { get; set; }
        public int? TipoObraSocialIdOriginal { get; set; }
        public string? TipoObraSocialNombreOriginal { get; set; }
        public int? PacienteIdOriginal { get; set; }
        public string? PacienteNombreOriginal { get; set; }
        public decimal? MontoUnitarioOriginal { get; set; }
        public int? CantidadOriginal { get; set; }
        public decimal? MontoModuloCompletoOriginal { get; set; }
        public int? CantidadModuloCompletoOriginal { get; set; }
        public decimal? MontoMedioModuloOriginal { get; set; }
        public int? CantidadMedioModuloOriginal { get; set; }
        public decimal? PorcentajeOriginal { get; set; }
        public bool ValoresModificadosManualmente { get; set; } = false;
        public bool SinCoincidenciaAgenda { get; set; } = false;
        public string? ResumenCambiosManuales { get; set; }
        public decimal SesionesCobradas { get; set; } = 0;
        public List<int> TurnosIds { get; set; } = new();
        public List<TurnoLiquidacionItemDTO> TurnosAsociados { get; set; } = new();
    }

    public class ValidarDetalleManualRequestDTO
    {
        public int LiquidacionId { get; set; }
        public int ProfesionalId { get; set; }
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public int TipoModalidadId { get; set; }
        public int? PacienteId { get; set; }
        public int? TipoPrestacionId { get; set; }
        public int? TipoObraSocialId { get; set; }
        public List<int> TurnosYaEnLiquidacionActual { get; set; } = new();
    }

    public class ValidarDetalleManualResponseDTO
    {
        public string EstadoCoincidencia { get; set; } = "SinCoincidencia";
        public bool BloquearAgregado { get; set; } = false;
        public string Mensaje { get; set; } = string.Empty;
        public List<int> TurnosIdsCoincidentes { get; set; } = new();
        public List<TurnoLiquidacionItemDTO> TurnosCoincidentes { get; set; } = new();
        public int CantidadTurnosAgenda { get; set; }
        public int CantidadModulosCompletosAgenda { get; set; }
        public int CantidadMediosModulosAgenda { get; set; }
        public decimal? MontoSugeridoAgenda { get; set; }
        public decimal? PorcentajeRetencionAgenda { get; set; }
    }

    public class CobroMetodoPagoDTO
    {
        public int Id { get; set; }
        public MetodoDePago MetodoPago { get; set; } = MetodoDePago.Efectivo;
        public string MetodoPagoNombre { get; set; } = "Efectivo";
        public decimal Monto { get; set; }
        public string? CuentaOrigen { get; set; }
        public string? NumeroComprobante { get; set; }
    }

    public class CobroSesionImputacionDTO
    {
        public int TurnoId { get; set; }
        public int NumeroSesion { get; set; }
        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public string ConsultorioNombre { get; set; } = string.Empty;
        public decimal PorcentajeCobrado { get; set; } = 100m;
        public decimal MontoCobrado { get; set; }
    }

    public class CobroDetalleImputacionDTO
    {
        public int DetalleLiquidacionId { get; set; }
        public decimal MontoImputado { get; set; }
        public decimal MontoACobrar { get => MontoImputado; set => MontoImputado = value; }
        public decimal CantidadSesionesCobradas { get; set; } = 1;
        public decimal CantidadSesiones { get => CantidadSesionesCobradas; set => CantidadSesionesCobradas = value; }
        public string? PacienteNombre { get; set; }
        public string? PrestacionNombre { get; set; }
        public string? ModalidadNombre { get; set; }
        public string? Nota { get; set; }
        public List<CobroSesionImputacionDTO> SesionesImputadas { get; set; } = new();
    }

    public class RegistrarCobroLiquidacionDTO
    {
        public int LiquidacionId { get; set; }
        public DateTime FechaPago { get; set; } = DateTime.UtcNow;
        public string? RegistradoPor { get; set; }
        public string? Observaciones { get; set; }
        public List<CobroMetodoPagoDTO> Metodos { get; set; } = new();
        public List<CobroMetodoPagoDTO> MetodosPago { get => Metodos; set => Metodos = value; }
        public List<CobroDetalleImputacionDTO> Imputaciones { get; set; } = new();
    }

    public class PagoLiquidacionHistorialDTO
    {
        public int Id { get; set; }
        public int LiquidacionId { get; set; }
        public DateTime FechaPago { get; set; }
        public decimal MontoTotal { get; set; }
        public string? Observaciones { get; set; }
        public string? RegistradoPor { get; set; }
        public bool Anulado { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public string? AnuladoPor { get; set; }
        public string? MotivoAnulacion { get; set; }
        public string? Motivo { get => MotivoAnulacion; set => MotivoAnulacion = value; }
        public bool Modificado { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public string? ModificadoPor { get; set; }
        public string? MotivoModificacion { get; set; }
        public int? PagoOriginalId { get; set; }
        public List<CobroMetodoPagoDTO> Metodos { get; set; } = new();
        public List<CobroMetodoPagoDTO> MetodosPago { get => Metodos; set => Metodos = value; }
        public List<CobroDetalleImputacionDTO> Imputaciones { get; set; } = new();
    }

    public class AnularPagoLiquidacionDTO
    {
        public int PagoId { get; set; }
        public int PagoLiquidacionId { get => PagoId; set => PagoId = value; }
        public string AnuladoPor { get; set; } = "";
        public string Motivo { get; set; } = "";
        public string MotivoAnulacion { get => Motivo; set => Motivo = value; }
        public string ClaveAutorizacion { get; set; } = "";
    }

    public class ModificarPagoLiquidacionDTO
    {
        public int PagoId { get; set; }
        public int LiquidacionId { get; set; }
        public string ModificadoPor { get; set; } = "";
        public string Motivo { get; set; } = "";
        public string ClaveAutorizacion { get; set; } = "";
        public string? Observaciones { get; set; }
        public List<CobroMetodoPagoDTO> Metodos { get; set; } = new();
        public List<CobroDetalleImputacionDTO> Imputaciones { get; set; } = new();
    }

    public class AnularLiquidacionDTO
    {
        public string ClaveAutorizacion { get; set; } = string.Empty;
    }

    public class AnularLiquidacionResponseDTO
    {
        public string AnuladoPor { get; set; } = string.Empty;
        public DateTime FechaAnulacion { get; set; }
    }

    public class UsuarioActualLiquidacionDTO
    {
        public string Email { get; set; } = "";
        public string NombreMostrar { get; set; } = "";
        public int? ProfesionalId { get; set; }
        public int? SocioId { get; set; }
    }
}