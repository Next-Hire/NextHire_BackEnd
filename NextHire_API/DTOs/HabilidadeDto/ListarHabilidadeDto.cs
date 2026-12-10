namespace NextHire_API.DTOs.HabilidadeDto
{
    public class ListarHabilidadeDto
    {
        public int HabilidadeId { get; set; }
        public string Codigo { get; set; } = null!;
        public string Nome { get; set; } = null!;
    }
    
    public class ListarHabilidadeDto2
    {
        public int HabilidadeId { get; set; }
        public string Codigo { get; set; } = null!;
        public string Nome { get; set; } = null!;
        public string? descricao { get; set; }
    }
}
