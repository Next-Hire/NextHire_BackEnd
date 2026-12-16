namespace NextHire_API.Domains;

public partial class VagaSalva
{
    public int CandidatoId { get; set; }
    public int VagaId { get; set; }
    public DateTime DataSalva { get; set; }

    public virtual Usuario Candidato { get; set; } = null!;
    public virtual Vaga Vaga { get; set; } = null!;
    
}