namespace NextHire_API.DTOs.HabilidadeDto
{
    /// <summary>Competências sugeridas para um setor da empresa, com base na ocupação do RBOSF.</summary>
    public class CompetenciasPorSetorDto
    {
        public string Setor { get; set; } = null!;

        public RbosfOcupacaoDto? Ocupacao { get; set; }

        public List<RbosfHabilidadeOcupacaoDto> Habilidades { get; set; } = new();
    }
}
