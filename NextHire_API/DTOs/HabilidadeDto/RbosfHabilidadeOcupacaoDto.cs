namespace NextHire_API.DTOs.HabilidadeDto
{
    /// <summary>Habilidade vinculada a uma ocupação no RBOSF/ESCO.</summary>
    public class RbosfHabilidadeOcupacaoDto
    {
        public int HabilidadeId { get; set; }

        public string Nome { get; set; } = null!;

        public string? Codigo { get; set; }

        public string? Descricao { get; set; }

        /// <summary>essencial ou opcional.</summary>
        public string? TipoRelacionamento { get; set; }

        /// <summary>hardskill ou softskill.</summary>
        public string? ClassificacaoHabilidade { get; set; }

        /// <summary>Nível SFIA sugerido para a habilidade nesta ocupação.</summary>
        public int NivelHabilidade { get; set; }

        public string? DescricaoNivel { get; set; }

        public short? PesoRelevancia { get; set; }

        public string? Justificativa { get; set; }
    }
}
