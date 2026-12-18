namespace LIBRERIA_M.Client.Models.Panel_de_Control
{
    public class PanelControlResumenDto
    {
        public decimal VentasMes { get; set; }
        public int CantidadVentas { get; set; }

        public decimal DeudasPendientes { get; set; }
        public int ClientesActivos { get; set; }

        public decimal VentasMesAnterior { get; set; }
        public int CantidadVentasMesAnterior { get; set; }

        public int ClientesNuevosMes { get; set; }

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
