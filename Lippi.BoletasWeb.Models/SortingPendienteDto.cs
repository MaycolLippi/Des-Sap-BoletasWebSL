namespace Lippi.BoletasWeb.Models
{
    public class SortingPendienteDto
    {
        public int WebDocEntry { get; set; }
        public int SapDocEntry { get; set; }
        public int Estado_Sorting { get; set; }
        public int Ciclo { get; set; }
        public string Tipo_Pedido { get; set; }
    }
}
