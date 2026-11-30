namespace LIBRERIA_M.Client.Models.Panel_de_Control
{
    public class PanelControlResumenDto
    {
        public decimal VentasMes { get; set; }
        public int CantidadVentas { get; set; }

        // Deuda del MES (ventas del mes con saldo pendiente), igual que en Estadísticas
        public decimal DeudasPendientes { get; set; }
        public int ClientesActivos { get; set; }

        // Datos para comparar con el mes anterior (hasta el mismo día del mes)
        public decimal VentasMesAnterior { get; set; }
        public int CantidadVentasMesAnterior { get; set; }

        // Clientes dados de alta en el mes
        public int ClientesNuevosMes { get; set; }

        // ==========================================
        // VARIACIÓN PORCENTUAL RESPECTO DEL MES ANTERIOR
        // Devuelve null cuando el mes anterior no tiene datos (no se puede calcular un porcentaje).
        // ==========================================
        public decimal? VariacionVentasPct => CalcularVariacion(VentasMes, VentasMesAnterior);

        public decimal? VariacionCantidadVentasPct => CalcularVariacion(CantidadVentas, CantidadVentasMesAnterior);

        private static decimal? CalcularVariacion(decimal actual, decimal anterior)
        {
            if (anterior <= 0)
            {
                return null;
            }

            return Math.Round((actual - anterior) / anterior * 100m, 0, MidpointRounding.AwayFromZero);
        }
    }
}
