namespace NextHire_API.DTOs.VagaDTO
{
    public class HabilidadeVagaDto
    {
        public int HabilidadeId { get; set; }

        public string Nome { get; set; } = null!;

        public string Codigo { get; set; } = null!;

        public int NivelHabilidade { get; set; }
    }

    public class HabilidadeDTO2
    {
        public int HabilidadeId { get; set; }

        public string Nome { get; set; } = null!;

        public string Codigo { get; set; } = null!;

        public int NivelHabilidade { get; set; }
        
        public string? descricao { get; set; }
    }
}
