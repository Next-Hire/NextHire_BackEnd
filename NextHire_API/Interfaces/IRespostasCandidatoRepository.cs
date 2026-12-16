using NextHire_API.Domains;
using NextHire_API.DTOs.QuestionarioCandidatoDTO;

namespace NextHire_API.Interfaces;

public interface IRespostasCandidatoRepository
{
    Task<RespostasCandidatoProcessoDTO?> ListarRespostasPorProcessoAsync(
        int candidatoId,
        int processoSeletivoId,
        ClassificacaoQuestaoEnum? classificacao = null);

    Task<Dictionary<int, List<QuestionarioAgrupadoDTO>>> ListarRespostasAgrupadasDoRankingAsync(
        int processoSeletivoId,
        IEnumerable<int> candidatosIds);
}