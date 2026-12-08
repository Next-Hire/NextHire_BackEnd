namespace NextHire_API.DTOs.VagaDTO
{
    /// <summary>Competência enviada no cadastro/edição da vaga, identificada pelo código do RBOSF.</summary>
    public class HabilidadeVagaInputDto
    {
        public string Codigo { get; set; } = null!;

        public int Nivel { get; set; }
    }
}
