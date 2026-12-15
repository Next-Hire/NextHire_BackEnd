using System.Text.Json;
using NextHire_API.Domains;
using NextHire_API.DTOs.AvaliacaoAgenteDTO;
using NextHire_API.DTOs.QuestaoDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Services;

/// <summary>
/// Avaliação de candidaturas pelo Next Agent (operação evaluation_user):
/// monta o payload a partir da vaga, das respostas do candidato e do currículo,
/// valida o retorno do agente e persiste nota + comentários no banco.
/// </summary>
public class AvaliacaoAgenteService
{
    private readonly NextAgentService _agente;
    private readonly QuestaoService _questaoService;
    private readonly IQuestaoRepository _questaoRepository;
    private readonly ICurriculoVagaRepository _curriculoVagaRepository;
    private readonly IAvaliacaoAgenteRepository _repository;

    public AvaliacaoAgenteService(
        NextAgentService agente,
        QuestaoService questaoService,
        IQuestaoRepository questaoRepository,
        ICurriculoVagaRepository curriculoVagaRepository,
        IAvaliacaoAgenteRepository repository)
    {
        _agente = agente;
        _questaoService = questaoService;
        _questaoRepository = questaoRepository;
        _curriculoVagaRepository = curriculoVagaRepository;
        _repository = repository;
    }

    /// <summary>
    /// Gera a avaliação do agente para a candidatura (candidato x vaga) e persiste
    /// nota geral + comentários sobre as respostas e sobre o currículo.
    /// </summary>
    public async Task<ListarAvaliacaoAgenteDto> AvaliarCandidatura(int vagaId, int candidatoId)
    {
        if (vagaId <= 0)
            throw new DomainException("Informe um ID de vaga válido.");

        if (candidatoId <= 0)
            throw new DomainException("Informe um ID de candidato válido.");

        var vaga = await _questaoRepository.BuscarVagaParaAgente(vagaId);
        
        var candidaturas = await _curriculoVagaRepository.ListarCandidatosPorVagaId(vagaId);
        var candidatura = candidaturas.FirstOrDefault(c => c.Curriculo.CandidatoId == candidatoId)
            ?? throw new DomainException("O candidato informado não possui candidatura para esta vaga.");
        
        var existente = await _repository.BuscarPorCandidatoEVaga(candidatoId, vagaId);
        if (existente != null)
            return ParaDto(existente);

        var respostas = await ObterRespostas(candidatoId, vagaId);

        var payload = new AvaliacaoCandidaturaPayloadDto
        {
            Vaga = new AvaliacaoVagaPayloadDto
            {
                Title = vaga.Titulo,
                Language = DeserializarIdiomas(vaga.IdiomasDesejados).FirstOrDefault() ?? "pt-BR",
                ExperienceLevel = DerivarNivelExperiencia(vaga.TempoExperienciaDesejado),
                TechnicalSkills = vaga.HabilidadeVaga?.Select(v => v.Habilidade.Nome).ToList() ?? new List<string>()
            },
            Candidato = new AvaliacaoCandidatoPayloadDto
            {
                Nome = candidatura.Curriculo.Candidato.Nome,
                Email = candidatura.Curriculo.Candidato.Email
            },
            Respostas = respostas.Select(MontarRespostaPayload).ToList(),
            Curriculo = NormalizarCurriculo(candidatura.Curriculo.CurriculoConvertido)
        };

        var avaliacao = await _agente.AvaliarCandidatura(payload);

        // Sem respostas não há evidência para comentar: o modelo pequeno tende a
        // "inventar" dissertativas. Nesse caso o comentário é factual e determinístico.
        if (respostas.Count == 0)
            avaliacao.comentario_respostas =
                "O candidato ainda não respondeu nenhuma questão desta vaga; esta avaliação considera apenas o currículo.";

        var salva = await _repository.Salvar(new AvaliacaoAgente
        {
            VagaId = vagaId,
            CandidatoId = candidatoId,
            NotaGeral = Math.Clamp(avaliacao.nota_geral, 0, 100),
            ComentarioRespostas = avaliacao.comentario_respostas.Trim(),
            ComentarioCurriculo = avaliacao.comentario_curriculo.Trim()
        });

        var dto = ParaDto(salva);
        dto.nomeCandidato ??= candidatura.Curriculo.Candidato.Nome;

        return dto;
    }

    /// <summary>
    /// Gera a avaliação a partir da candidatura recém-registrada (currículo x vaga),
    /// resolvendo o candidato dono do currículo.
    /// </summary>
    public async Task<ListarAvaliacaoAgenteDto> AvaliarCandidaturaPorCurriculo(int curriculoId, int vagaId)
    {
        if (curriculoId <= 0)
            throw new DomainException("Selecione um currículo para prosseguir.");

        if (vagaId <= 0)
            throw new DomainException("Informe um ID de vaga válido.");

        var candidaturas = await _curriculoVagaRepository.ListarCandidatosPorVagaId(vagaId);
        var candidatura = candidaturas?.FirstOrDefault(c => c.CurriculoId == curriculoId)
            ?? throw new DomainException("Candidatura não encontrada para o currículo e vaga informados.");

        return await AvaliarCandidatura(vagaId, candidatura.Curriculo.CandidatoId);
    }
    
    
  //
  
  /// <summary>
  /// Avalia todos os candidatos inscritos na vaga que ainda não possuem
  /// registro na tabela avaliacao_agente.
  /// </summary>
  public async Task<List<ListarAvaliacaoAgenteDto>> AvaliarPendentesPorVaga(int vagaId)
  {
      if (vagaId <= 0)
          throw new DomainException("Informe um ID de vaga válido.");

      var candidaturas = await _curriculoVagaRepository.ListarCandidatosPorVagaId(vagaId);
      if (candidaturas == null || candidaturas.Count == 0)
          return new List<ListarAvaliacaoAgenteDto>();

      var avaliacoesExistentes = await _repository.ListarPorVaga(vagaId) ?? new List<AvaliacaoAgente>();
      var candidatosJaAvaliados = avaliacoesExistentes
          .Select(a => a.CandidatoId)
          .ToHashSet();

      var pendentesIds = candidaturas
          .Where(c => c.Curriculo != null && !candidatosJaAvaliados.Contains(c.Curriculo.CandidatoId))
          .Select(c => c.Curriculo.CandidatoId)
          .Distinct()
          .ToList();

      var novasAvaliacoes = new List<ListarAvaliacaoAgenteDto>();

      foreach (var candidatoId in pendentesIds)
      {
          try
          {
              var avaliacaoDto = await AvaliarCandidatura(vagaId, candidatoId);
              novasAvaliacoes.Add(avaliacaoDto);
          }
          catch (Exception ex)
          {
              // Registra a falha de um candidato sem interromper a avaliação dos demais
              Console.WriteLine($"[AvaliacaoAgente] Falha ao avaliar candidato {candidatoId} na vaga {vagaId}: {ex.Message}");
          }
      }

      return novasAvaliacoes;
  }

    public async Task<ListarAvaliacaoAgenteDto> Buscar(int vagaId, int candidatoId)
    {
        if (vagaId <= 0 || candidatoId <= 0)
            throw new DomainException("Informe IDs de vaga e candidato válidos.");

        var avaliacao = await _repository.BuscarPorCandidatoEVaga(candidatoId, vagaId)
            ?? throw new DomainException("Nenhuma avaliação encontrada para o candidato e vaga informados.");

        return ParaDto(avaliacao);
    }

    public async Task<List<ListarAvaliacaoAgenteDto>> ListarPorVaga(int vagaId)
    {
        if (vagaId <= 0)
            throw new DomainException("Informe um ID de vaga válido.");

        var avaliacoes = await _repository.ListarPorVaga(vagaId);

        if (avaliacoes == null || avaliacoes.Count == 0)
            throw new DomainException("Nenhuma avaliação encontrada para a vaga informada.");

        return avaliacoes.Select(ParaDto).ToList();
    }

    // ======================================================================
    // Helpers
    // ======================================================================

    /// <summary>
    /// Obtém as respostas com gabarito. Se o candidato ainda não respondeu nenhuma
    /// questão da vaga (caso normal logo após se candidatar), retorna lista vazia:
    /// o agente avalia só o currículo e relata a ausência de evidências.
    /// </summary>
    private async Task<List<VerificarQuestaoDto>> ObterRespostas(int candidatoId, int vagaId)
    {
        try
        {
            return await _questaoService.VerificarRespostas(candidatoId, vagaId);
        }
        catch (DomainException)
        {
            return new List<VerificarQuestaoDto>();
        }
    }

    private static AvaliacaoRespostaPayloadDto MontarRespostaPayload(VerificarQuestaoDto resposta)
    {
        var tipo = Enum.TryParse<TipoQuestaoEnum>(resposta.tipoQuestao, out var tipoEnum)
            ? NextAgentService.ConverterTipoQuestaoParaString(tipoEnum)
            : resposta.tipoQuestao;

        return new AvaliacaoRespostaPayloadDto
        {
            QuestaoId = resposta.questaoId,
            TipoQuestao = tipo,
            Status = resposta.acertou.HasValue
                ? (resposta.acertou.Value ? "acertou" : "errou")
                : null,
            Resposta = resposta.acertou.HasValue
                ? null
                : string.Join(" ", resposta.respostasCandidato)
        };
    }

    /// <summary>
    /// Normaliza o currículo que vem do banco como jsonb (pode chegar
    /// double-encoded, com aspas escapadas) para enviar um objeto JSON ao agente.
    /// </summary>
    private static object? NormalizarCurriculo(string? curriculoJsonb)
    {
        if (string.IsNullOrWhiteSpace(curriculoJsonb))
            return null;

        try
        {
            var elemento = JsonSerializer.Deserialize<JsonElement>(curriculoJsonb);

            if (elemento.ValueKind == JsonValueKind.String)
            {
                var interno = elemento.GetString();
                if (!string.IsNullOrWhiteSpace(interno))
                {
                    try
                    {
                        return JsonSerializer.Deserialize<JsonElement>(interno);
                    }
                    catch (JsonException)
                    {
                        return interno;
                    }
                }
            }

            return elemento;
        }
        catch (JsonException)
        {
            return curriculoJsonb;
        }
    }

    private static ListarAvaliacaoAgenteDto ParaDto(AvaliacaoAgente avaliacao)
        => new()
        {
            avaliacaoId = avaliacao.AvaliacaoId,
            vagaId = avaliacao.VagaId,
            candidatoId = avaliacao.CandidatoId,
            nomeCandidato = avaliacao.Candidato?.Nome,
            notaGeral = avaliacao.NotaGeral,
            comentarioRespostas = avaliacao.ComentarioRespostas,
            comentarioCurriculo = avaliacao.ComentarioCurriculo,
            dataAvaliacao = avaliacao.DataAvaliacao
        };

    /// <summary>Deriva o nível de experiência a partir do tempo desejado (em anos).</summary>
    private static string DerivarNivelExperiencia(decimal? tempoExperiencia)
    {
        if (tempoExperiencia is null or <= 1)
            return "Júnior";

        if (tempoExperiencia <= 3)
            return "Pleno";

        return "Sênior";
    }

    private static List<string> DeserializarIdiomas(string? idiomasJson)
    {
        if (string.IsNullOrWhiteSpace(idiomasJson))
            return new List<string>();

        try
        {
            return JsonSerializer.Deserialize<List<string>>(idiomasJson) ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }
}