namespace NextHire_API.DTOs.HabilidadeDto
{
    /// <summary>Ocupação retornada pela API do RBOSF/ESCO.</summary>
    public class RbosfOcupacaoDto
    {
        public int OcupacaoId { get; set; }

        public string Titulo { get; set; } = null!;

        public string? Descricao { get; set; }

        public string? StatusOcupacao { get; set; }

        public short? PesoRelevancia { get; set; }

        public List<string>? NomesAlternativos { get; set; }

        public string? NomeGrupoOcupacao { get; set; }

        public int GrupoOcupacaoId { get; set; }
    }
}
