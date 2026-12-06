namespace NextHire_API.DTOs.HabilidadeDto
{
    public class RbosfOcupacaoDto
    {
        public int OcupacaoId { get; set; }
        public string Titulo { get; set; } = null!;
        public string? Descricao { get; set; }
        public string? StatusOcupacao { get; set; }
        public short? PesoRelevancia { get; set; }
        public string? NomeGrupoOcupacao { get; set; }
        public int? GrupoOcupacaoId { get; set; }
        public List<string>? NomesAlternativos { get; set; }
    }

    public class CompetenciasPorSetorDto
    {
        public string Setor { get; set; } = null!;
        public RbosfOcupacaoDto? Ocupacao { get; set; }
        public List<RbosfHabilidadeDto> Habilidades { get; set; } = new();
    }
}
