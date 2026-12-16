using NextHire_API.Applications.Convertions;
using NextHire_API.Domains;
using NextHire_API.DTOs.VagaDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Services;

public class VagaSalvaService
{
    private readonly IVagaSalvaRepository _repository;

    public VagaSalvaService(IVagaSalvaRepository repository)
    {
        _repository = repository;
    }

    public async Task SalvarVaga(int candidatoId, int vagaId)
    {
        if (candidatoId <= 0 || !await _repository.CandidatoExiste(candidatoId))
            throw new DomainException("Candidato não encontrado.");

        if (vagaId <= 0 || !await _repository.VagaExiste(vagaId))
            throw new DomainException("Vaga não encontrada.");

        if (await _repository.VagaJaSalva(candidatoId, vagaId))
            throw new DomainException("Esta vaga já está salva nos seus favoritos.");

        await _repository.SalvarVaga(candidatoId, vagaId);
    }

    public async Task RemoverVagaSalva(int candidatoId, int vagaId)
    {
        if (candidatoId <= 0)
            throw new DomainException("Candidato inválido.");

        if (vagaId <= 0)
            throw new DomainException("Vaga inválida.");

        await _repository.RemoverVagaSalva(candidatoId, vagaId);
    }

    public async Task<List<ListarVagaDto>> ListarVagasSalvasPorCandidatoId(int candidatoId)
    {
        List<Vaga> vagas = await _repository.ListarVagasSalvasPorCandidatoId(candidatoId);
        if (vagas == null || vagas.Count == 0)
            return new List<ListarVagaDto>();

        return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
    }
}