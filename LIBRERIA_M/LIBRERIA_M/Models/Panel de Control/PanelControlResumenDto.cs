namespace LIBRERIA_M.Models.Panel_de_Control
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
    }
}
