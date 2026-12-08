using NextHire_API.Domains;
using System.Reflection.Metadata.Ecma335;

namespace NextHire_API.Interfaces
{
    public interface ICurriculoVagaRepository
    {
        public Task<List<CurriculoVaga>> ListarTodasAsCandidaturasPorEmpresaId(int empresaId);
        public Task<List<CurriculoVaga>> ListarCandidatosPorVagaId(int vagaId);

        public Task<List<Vaga>> ListarVagasPorCandidatoId(int curriculoId);

        public Task<List<Vaga>> ListarVagasSalvasPorCandidatoId(int candidatoId);

        public Task CadastrarCurriculoVaga(int curriculoId, int vagaId);

        public Task SalvarVaga(int curriculoId, int vagaId);

        public Task RemoverVagaSalva(int curriculoId, int vagaId);

        public Task Remover(int curriculoId, int vagaId);
    }
}
