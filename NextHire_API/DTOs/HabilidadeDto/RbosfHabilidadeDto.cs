namespace NextHire_API.DTOs.HabilidadeDto
{
    public class RbosfHabilidadeDto
    {
        public int HabilidadeId { get; set; }
        public string Nome { get; set; } = null!;
        public string? Codigo { get; set; }
        public string? Descricao { get; set; }
        public string? ClassificacaoHabilidade { get; set; }
        public string? TipoConceito { get; set; }
        public string? TipoRelacionamento { get; set; }
        public short? NivelHabilidade { get; set; }
        public string? DescricaoNivel { get; set; }
        public short? PesoRelevancia { get; set; }
        public List<string>? NomesAlternativos { get; set; }
    }
}
