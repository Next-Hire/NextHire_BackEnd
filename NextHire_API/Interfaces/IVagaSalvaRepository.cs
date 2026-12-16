using NextHire_API.Domains;

namespace NextHire_API.Interfaces;

public interface IVagaSalvaRepository
{
    public Task<bool> CandidatoExiste(int candidatoId);
    public Task<bool> VagaExiste(int vagaId);
    public Task<bool> VagaJaSalva(int candidatoId, int vagaId);
    public Task SalvarVaga(int candidatoId, int vagaId);
    public Task RemoverVagaSalva(int candidatoId, int vagaId);
    public Task<List<Vaga>> ListarVagasSalvasPorCandidatoId(int candidatoId);
}