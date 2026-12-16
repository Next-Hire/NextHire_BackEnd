using NextHire_API.Domains;
using NextHire_API.DTOs.CandidatoProcessoSeletivoDTO;

namespace NextHire_API.Applications.Convertions.DomainToDTO;

public class CandidatoProcessoSeletivoToDTO
{
    public static LerCandidatoProcessoDTO LerDTO(CandidatoProcessoSeletivo candProcesso)
        => new LerCandidatoProcessoDTO
        {
            processoSeletivoId = candProcesso.ProcessoSeletivoId,
            nomeProcesso = candProcesso.ProcessoSeletivo?.TituloProcesso ?? string.Empty,
            candidatoId = candProcesso.CandidatoId,
            nomeCandidato = candProcesso.Candidato?.Nome ?? string.Empty,
            StatusRelacao = candProcesso.StatusRelacao,
        };

    public static PainelProcessoSeletivoDTO LerPainel(
        ProcessoSeletivo processo,
        List<CandidatoProcessoSeletivo> relacoes,
        int totalCandidatos)
    {
        var candidatos = relacoes
            .Select(LerItemPainel)
            .OrderByDescending(c => c.notaGeral ?? -1)
            .ThenBy(c => c.nome)
            .ToList();

        return new PainelProcessoSeletivoDTO
        {
            processoSeletivoId = processo.ProcessoSeletivoId,
            vagaId = processo.VagaId,
            tituloProcesso = processo.Vaga?.Titulo ?? processo.TituloProcesso,
            area = processo.Vaga?.Setor?.AreaOcupacao?.Nome ?? string.Empty,
            totalCandidatos = totalCandidatos,
            candidatos = candidatos
        };
    }

    private static ItemCandidatoPainelDTO LerItemPainel(CandidatoProcessoSeletivo relacao)
    {
        var candidato = relacao.Candidato;
        var avaliacao = candidato.AvaliacaoAgente
            .OrderByDescending(a => a.DataAvaliacao)
            .FirstOrDefault();

        // Se no DbContext a navegação de Candidato for EntrevistaNavigation, troque aqui também
        var temEntrevista = candidato.Entrevista.Any(e => e.StatusEntrevista == true);
        var respostas = candidato.CandidatoQuestao.ToList();

        return new ItemCandidatoPainelDTO
        {
            candidatoId = relacao.CandidatoId,
            nome = candidato.Nome,
            email = candidato.Email,
            statusRelacao = relacao.StatusRelacao,
            progresso = DefinirProgresso(
                relacao.StatusRelacao,
                temEntrevista,
                avaliacao is not null,
                respostas.Count > 0),
            softSkills = CalcularPercentual(respostas, ClassificacaoQuestaoEnum.Comportamental),
            hardSkills = CalcularPercentual(respostas, ClassificacaoQuestaoEnum.Tecnica),
            situacao = CalcularPercentual(respostas, ClassificacaoQuestaoEnum.Situacional),
            notaGeralPercentual = avaliacao?.NotaGeral,
            notaGeral = avaliacao is not null ? Math.Round(avaliacao.NotaGeral / 10.0, 1) : null,
            possuiAvaliacaoAgente = avaliacao is not null,
            comentarioRespostas = avaliacao?.ComentarioRespostas,
            comentarioCurriculo = avaliacao?.ComentarioCurriculo
        };
    }

    private static int? CalcularPercentual(
        List<CandidatoQuestao> respostas,
        ClassificacaoQuestaoEnum classificacao)
    {
        var objetivas = respostas
            .Where(r => r.Questao.ClasssificacaoQuestao == classificacao
                     && r.Questao.TipoQuestao != TipoQuestaoEnum.Dissertativa)
            .ToList();

        if (objetivas.Count == 0)
            return null;

        var corrigidas = objetivas
            .Select(CandidatoQuestaoToDto.LerComGabarito)
            .Where(dto => dto.acertou.HasValue)
            .ToList();

        if (corrigidas.Count == 0)
            return null;

        var acertos = corrigidas.Count(dto => dto.acertou == true);
        return (int)Math.Round((double)acertos / corrigidas.Count * 100);
    }

    private static string DefinirProgresso(
        StatusRelacaoEnum statusRelacao,
        bool temEntrevista,
        bool possuiAvaliacaoIa,
        bool respondeuQuestoes)
    {
        if (statusRelacao == StatusRelacaoEnum.Avanca && !temEntrevista) return "Aprovado";
        if (statusRelacao == StatusRelacaoEnum.NaoAvanca) return "Não Avança";
        if (temEntrevista) return "Entrevista Agendada";
        if (possuiAvaliacaoIa) return "Análise de IA";
        if (respondeuQuestoes) return "Teste Técnico";
        return "Inscrito";
    }
}