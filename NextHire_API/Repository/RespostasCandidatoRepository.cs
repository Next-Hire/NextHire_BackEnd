using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NextHire_API.Contexts;
using NextHire_API.Domains;
using NextHire_API.DTOs.QuestionarioCandidatoDTO;
using NextHire_API.Interfaces;

public class RespostaCandidatoRepository : IRespostasCandidatoRepository
{
    private readonly NextHireContext _context;

    public RespostaCandidatoRepository(NextHireContext context)
    {
        _context = context;
    }

    public async Task<RespostasCandidatoProcessoDTO?> ListarRespostasPorProcessoAsync(
        int candidatoId,
        int processoSeletivoId,
        ClassificacaoQuestaoEnum? classificacao = null)
    {
        var processo = await _context.ProcessoSeletivo
            .AsNoTracking()
            .Where(ps => ps.ProcessoSeletivoId == processoSeletivoId)
            .Select(ps => new
            {
                ps.ProcessoSeletivoId,
                ps.TituloProcesso,
                ps.VagaId,
                TituloVaga = ps.Vaga.Titulo
            })
            .FirstOrDefaultAsync();

        if (processo is null)
            return null;

        var candidato = await _context.Usuario
            .AsNoTracking()
            .Where(u => u.UsuarioId == candidatoId)
            .Select(u => new { u.UsuarioId, u.Nome })
            .FirstOrDefaultAsync();

        if (candidato is null)
            return null;

        var query = _context.CandidatoQuestao
            .AsNoTracking()
            .Where(cq => cq.CandidatoId == candidatoId && cq.Questao.VagaId == processo.VagaId);

        if (classificacao.HasValue)
        {
            query = query.Where(cq => cq.Questao.ClasssificacaoQuestao == classificacao.Value);
        }

        var registros = await query
            .OrderBy(cq => cq.Questao.ClasssificacaoQuestao)
            .ThenBy(cq => cq.QuestaoId)
            .Select(cq => new
            {
                cq.QuestaoId,
                cq.Questao.TextoQuestao,
                Classificacao = cq.Questao.ClasssificacaoQuestao,
                cq.Questao.TipoQuestao,
                cq.RepostaQuestao,
                Alternativas = cq.Questao.Alternativa
                    .OrderBy(a => a.AlternativaId)
                    .Select(a => new AlternativaRespostaDTO
                    {
                        AlternativaId = a.AlternativaId,
                        TextoAlternativa = a.TextoAlternativa,
                        AlternativaCorreta = a.AlternativaCorreta
                    })
                    .ToList()
            })
            .ToListAsync();

        var itens = registros.Select(r => new RespostaCandidatoItemDTO
        {
            QuestaoId = r.QuestaoId,
            TextoQuestao = r.TextoQuestao,
            ClassificacaoQuestao = r.Classificacao,
            ClassificacaoLabel = FormatarClassificacao(r.Classificacao),
            TipoQuestao = r.TipoQuestao,
            TipoQuestaoLabel = FormatarTipoQuestao(r.TipoQuestao),
            RespostaCandidato = ParseJsonSeguro(r.RepostaQuestao),
            Alternativas = r.Alternativas
        }).ToList();

        var grupos = AgruparPorClassificacao(itens);

        return new RespostasCandidatoProcessoDTO
        {
            ProcessoSeletivoId = processo.ProcessoSeletivoId,
            TituloProcesso = processo.TituloProcesso,
            VagaId = processo.VagaId,
            TituloVaga = processo.TituloVaga,
            CandidatoId = candidato.UsuarioId,
            NomeCandidato = candidato.Nome,
            TotalRespondidas = itens.Count,
            ClassificacoesRespondidas = grupos.Select(g => g.ClassificacaoLabel).ToList(),
            Grupos = grupos
        };
    }

    // Use dentro do seu método de Ranking atual para anexar as respostas de todos os candidatos em 1 única query
    public async Task<Dictionary<int, List<QuestionarioAgrupadoDTO>>> ListarRespostasAgrupadasDoRankingAsync(
        int processoSeletivoId,
        IEnumerable<int> candidatosIds)
    {
        var ids = candidatosIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, List<QuestionarioAgrupadoDTO>>();

        var vagaId = await _context.ProcessoSeletivo
            .AsNoTracking()
            .Where(ps => ps.ProcessoSeletivoId == processoSeletivoId)
            .Select(ps => (int?)ps.VagaId)
            .FirstOrDefaultAsync();

        if (!vagaId.HasValue)
            return new Dictionary<int, List<QuestionarioAgrupadoDTO>>();

        var registros = await _context.CandidatoQuestao
            .AsNoTracking()
            .Where(cq => cq.Questao.VagaId == vagaId.Value && ids.Contains(cq.CandidatoId))
            .OrderBy(cq => cq.CandidatoId)
            .ThenBy(cq => cq.Questao.ClasssificacaoQuestao)
            .ThenBy(cq => cq.QuestaoId)
            .Select(cq => new
            {
                cq.CandidatoId,
                cq.QuestaoId,
                cq.Questao.TextoQuestao,
                Classificacao = cq.Questao.ClasssificacaoQuestao,
                cq.Questao.TipoQuestao,
                cq.RepostaQuestao,
                Alternativas = cq.Questao.Alternativa
                    .OrderBy(a => a.AlternativaId)
                    .Select(a => new AlternativaRespostaDTO
                    {
                        AlternativaId = a.AlternativaId,
                        TextoAlternativa = a.TextoAlternativa,
                        AlternativaCorreta = a.AlternativaCorreta
                    })
                    .ToList()
            })
            .ToListAsync();

        return registros
            .GroupBy(r => r.CandidatoId)
            .ToDictionary(
                g => g.Key,
                g => AgruparPorClassificacao(g.Select(r => new RespostaCandidatoItemDTO
                {
                    QuestaoId = r.QuestaoId,
                    TextoQuestao = r.TextoQuestao,
                    ClassificacaoQuestao = r.Classificacao,
                    ClassificacaoLabel = FormatarClassificacao(r.Classificacao),
                    TipoQuestao = r.TipoQuestao,
                    TipoQuestaoLabel = FormatarTipoQuestao(r.TipoQuestao),
                    RespostaCandidato = ParseJsonSeguro(r.RepostaQuestao),
                    Alternativas = r.Alternativas
                }).ToList())
            );
    }

    private static List<QuestionarioAgrupadoDTO> AgruparPorClassificacao(
        List<RespostaCandidatoItemDTO> itens) =>
        itens
            .GroupBy(i => i.ClassificacaoQuestao)
            .Select(g => new QuestionarioAgrupadoDTO
            {
                Classificacao = g.Key,
                ClassificacaoLabel = FormatarClassificacao(g.Key),
                TotalRespondidas = g.Count(),
                Respostas = g.ToList()
            })
            .ToList();

    private static string FormatarClassificacao(ClassificacaoQuestaoEnum classificacao) =>
        classificacao.ToString().ToLowerInvariant() switch
        {
            "comportamental" => "Comportamental",
            "tecnica" => "Técnica",
            "situacional" => "Situacional",
            _ => classificacao.ToString()
        };

    private static string FormatarTipoQuestao(TipoQuestaoEnum tipo) =>
        tipo.ToString().ToLowerInvariant() switch
        {
            "verdadeirofalso" or "verdadeiro_falso" => "Verdadeiro ou Falso",
            "unicaescolha" or "unica_escolha" => "Única escolha",
            "multiplaescolha" or "multipla_escolha" => "Múltipla escolha",
            "dissertativa" => "Dissertativa",
            _ => tipo.ToString()
        };

    private static JsonElement? ParseJsonSeguro(object? valor)
    {
        if (valor is null) return null;
        if (valor is JsonDocument doc) return doc.RootElement.Clone();
        if (valor is JsonElement el) return el.Clone();

        if (valor is string str && !string.IsNullOrWhiteSpace(str))
        {
            try
            {
                using var parsed = JsonDocument.Parse(str);
                return parsed.RootElement.Clone();
            }
            catch (JsonException)
            {
                return JsonSerializer.SerializeToElement(str);
            }
        }

        return JsonSerializer.SerializeToElement(valor);
    }
}