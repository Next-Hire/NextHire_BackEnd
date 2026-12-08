namespace NextHire_API.DTOs.HabilidadeDto
{
    /// <summary>Nível válido de uma habilidade no RBOSF/ESCO.</summary>
    public class RbosfNivelHabilidadeDto
    {
        public short Nivel { get; set; }

        public string? NomeNivel { get; set; }

        public string? DescricaoNivel { get; set; }

        public string? Descritor { get; set; }

        public string? Origem { get; set; }

        public string? Rubrica { get; set; }
    }
}
