using CentroSenderos_2026_BD.Datos.Entity;
using CentroSenderos_2026_Shared.DTO;
using CentroSenderos_2026_Shared.Enum;
using Modelado2025_1Repositorio.Repositorios;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CentroSenderos_2026_Repositorio.Repositorios
{
    public interface ILiquidacionRepositorio : IRepositorio<Liquidacion>
    {
        Task<List<LiquidacionResumenDTO>> ObtenerResumenLiquidaciones(DateTime? fechaDesde, DateTime? fechaHasta, int? profesionalId);
        Task<LiquidacionDTO?> ObtenerPorIdCompleto(int id);
        Task<LiquidacionDTO?> ObtenerPorNumero(string numeroLiquidacion);
        Task<List<TurnoLiquidacionItemDTO>> ObtenerTurnosPorDetalleId(int detalleLiquidacionId);
        Task<List<TurnoLiquidacionItemDTO>> ObtenerTurnosPorIds(List<int> turnoIds, int? pacienteId = null, int? profesionalId = null);
        Task<List<TurnoLiquidacionItemDTO>> ObtenerTurnosPendientes(int? profesionalId, DateTime? fechaDesde, DateTime? fechaHasta);
        Task<ValidarDetalleManualResponseDTO> ValidarDetalleManualContraAgenda(ValidarDetalleManualRequestDTO request);
        Task<int> GuardarLiquidacionCompleta(GuardarLiquidacionDTO dto);
        Task<bool> ActualizarEstadoPagoLiquidacion(int liquidacionId, EnumEstadoPagoLiquidacion nuevoEstado);
        Task<bool> ActualizarEstadoPagoDetalle(int detalleId, EnumEstadoPagoLiquidacion nuevoEstado);
        Task<bool> AnularLiquidacion(int id, string? anuladoPor = null);
        Task<bool> EliminarLiquidacion(int id);

        // Historial de Pagos y Cobros
        Task<List<PagoLiquidacionHistorialDTO>> ObtenerHistorialPagos(int liquidacionId);
        Task<bool> RegistrarCobro(RegistrarCobroLiquidacionDTO dto);
        Task<bool> AnularCobro(AnularPagoLiquidacionDTO dto);
        Task<bool> ModificarCobro(ModificarPagoLiquidacionDTO dto);

        // Resolución de nombre completo de socio/profesional a partir de cuenta
        Task<UsuarioActualLiquidacionDTO> ObtenerUsuarioActualAsync(string? emailOUsuario);
        Task<string> ResolverNombreSocioAsync(string? emailOUsuario);
        Task<string> ResolverFirmaUsuarioAsync(string? emailOUsuario);
    }
}