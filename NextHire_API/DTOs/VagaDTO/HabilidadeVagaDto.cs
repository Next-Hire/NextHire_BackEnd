namespace NextHire_API.DTOs.VagaDTO
{
    /// <summary>Habilidade vinculada a uma vaga, com o nível exigido.</summary>
    public class HabilidadeVagaDto
    {
        public int HabilidadeId { get; set; }

        public string Nome { get; set; } = null!;

        public string Codigo { get; set; } = null!;

        public int NivelHabilidade { get; set; }
    }
}
