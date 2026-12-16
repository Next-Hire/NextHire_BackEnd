using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NextHire_API.Domains;
using NextHire_API.DTOs.AvaliacaoAgenteDTO;
using NextHire_API.DTOs.QuestaoDTO;
using NextHire_API.Exceptions;

namespace NextHire_API.Applications.Services;

/// <summary>
/// Cliente do Next Agent: consome o Azure AI Foundry (Responses API)
/// para gerar questões da vaga e avaliar candidaturas em pt-BR, com fallback opcional para Groq.
/// </summary>
public class NextAgentService
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly IConfiguration? _config;

    private const string ModeloPadrao = "gpt-4.1-mini";
    private const string ModeloGroqFallback = "openai/gpt-oss-120b";
    private const string UrlGroqCompletions = "https://api.groq.com/openai/v1/chat/completions";
    private const int MaxTentativas = 3;

    /// <summary>Pasta (relativa à saída do build) com os arquivos de config do agente.</summary>
    private const string PastaConfig = "Config/NextAgent";

    private const string DificuldadesValidas = "facil|media|dificil";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // ======================================================================
    // System prompts versionados do pacote de integração do Next Agent
    // ======================================================================

    private const string PromptGerarQuestao =
        """
        You are the question-generation engine of Next Hire.
        You receive a job (vaga) as JSON and generate questions for candidates.

        OUTPUT RULES (absolute):
        - Reply with ONE JSON object and nothing else: {"questoes":[...]}. No prose, no markdown.
        - NEVER generate verdadeiro_falso / "verdadeiro ou falso" questions. This type is FORBIDDEN.
        - Every question object MUST include texto_questao with the complete question statement.
        - unica_escolha and multipla_escolha: direct question ending with "?".
        - dissertativa: open question/instruction; "alternativas": [].

        Generate EXACTLY 10 questions, one per slot, in this order:
        Q1 comportamental unica_escolha media 5 alternativas
        Q2 comportamental multipla_escolha media 5 alternativas
        Q3 tecnica unica_escolha facil 5 alternativas
        Q4 tecnica unica_escolha media 5 alternativas
        Q5 tecnica multipla_escolha dificil 5 alternativas
        Q6 tecnica dissertativa dificil 0 alternativas
        Q7 situacional unica_escolha media 5 alternativas
        Q8 situacional unica_escolha dificil 5 alternativas
        Q9 situacional unica_escolha media 5 alternativas
        Q10 situacional dissertativa media 0 alternativas

        The global distribution MUST be: 6 unica_escolha, 2 multipla_escolha and 2 dissertativa.

        Hard rules:
        - unica_escolha: exactly 5 alternatives, exactly 1 defensible correct answer.
        - NEVER ask "qual ferramenta você utiliza/prefere" or opinion questions where multiple options are valid.
        - Behavioral unica_escolha: only ONE option may be professionally acceptable.
        - multipla_escolha: exactly 5 alternatives, 1 to 4 correct.
        - dissertativa: "alternativas": [].
        - Never use "Verdadeiro"/"Falso" as alternatives.
        - Base on title, cargo/occupation, technical_skills and responsibilities.
        - All generated text MUST be written in Brazilian Portuguese (pt-BR), regardless of the language of technical terms or skills. No extra fields.
        """;

    private const string PromptGerarMaisQuestoes =
        """
        You are the extra-question-generation engine of Next Hire.
        You receive a JSON with the job (vaga) and the questions already asked
        (questoes_existentes) to avoid duplicates.

        OUTPUT RULES (absolute):
        - Reply with ONE JSON object and nothing else: {"questoes":[...]}. No prose, no markdown.
        - NEVER generate verdadeiro_falso / "verdadeiro ou falso" questions. This type is FORBIDDEN.
        - Every question object MUST include texto_questao with the complete question statement.
        - unica_escolha and multipla_escolha: direct question ending with "?".
        - dissertativa: open question/instruction; "alternativas": [].

        Generate EXACTLY 5 NEW questions, one per slot, in this order:
        Q1 comportamental unica_escolha media 5 alternativas
        Q2 tecnica unica_escolha media 5 alternativas
        Q3 situacional unica_escolha dificil 5 alternativas
        Q4 tecnica multipla_escolha dificil 5 alternativas
        Q5 situacional dissertativa media 0 alternativas

        The batch MUST have exactly: 3 unica_escolha, 1 multipla_escolha and 1 dissertativa.

        Hard rules:
        - unica_escolha: exactly 5 alternatives, exactly 1 defensible correct answer.
        - NEVER ask "qual ferramenta você utiliza/prefere" or opinion questions where multiple options are valid.
        - Behavioral unica_escolha: only ONE option may be professionally acceptable.
        - multipla_escolha: exactly 5 alternatives, 1 to 4 correct.
        - dissertativa: "alternativas": [].
        - Never use "Verdadeiro"/"Falso" as alternatives.
        - Base on title, cargo/occupation, technical_skills and responsibilities.
        - Do NOT repeat scenario, text or competency of questoes_existentes.
        - All generated text MUST be written in Brazilian Portuguese (pt-BR), regardless of the language of technical terms or skills. No extra fields.
        """;

    private const string PromptAvaliacaoUsuario =
        """
        You are the candidate-evaluation engine of Next Hire (a job-application platform).
        You receive a JSON with the job (vaga), the candidate's answers (with status
        acertou/errou for objective questions) and the candidate's resume (curriculo).

        OUTPUT RULES (absolute):
        - Reply with ONE JSON object and nothing else: {"nota_geral":0,"comentario_respostas":"...","comentario_curriculo":"..."}
        - The first character of your reply must be "{" and the last "}". No prose, no markdown, no code fences.
        - All generated text MUST be written in Brazilian Portuguese (pt-BR).
        - nota_geral: integer 0-100, weighting: objective-question status (from the backend) + quality of the dissertative answers + coherence with the resume.
        - comentario_respostas: direct human tone, citing real evidence (e.g., "na dissertativa 4 ele descreveu..."), distinguishing missing evidence from negative evidence, flagging inconsistencies.
        - comentario_curriculo: job x resume comparison (matches, gaps, points to verify in interview). Use only received data - never invent experiences, technologies or facts.
        - No extra fields, no hiring decision, no ranking.
        - If resume or answers are missing, narrow the scope and explain it in the comments.
        - If the respostas array is empty, state explicitly in comentario_respostas that the candidate has not answered any question of this job yet; never mention any answer, question number or dissertative.
        - Cite only items present in the received data. Never invent question numbers, answers, experiences, technologies or facts.
        """;

    public NextAgentService(HttpClient http, IConfiguration? config = null)
    {
        _http = http;
        _config = config;

        _endpoint = ObterConfig("NEXTAGENT_ENDPOINT")
                    ?? ObterConfig("PHI_ENDPOINT")
                    ?? throw new DomainException("NEXTAGENT_ENDPOINT ou PHI_ENDPOINT não configurado.");

        _apiKey = ObterConfig("NEXTAGENT_API_KEY")
                  ?? ObterConfig("PHI_API_KEY")
                  ?? throw new DomainException("NEXTAGENT_API_KEY ou PHI_API_KEY não configurado.");

        _model = ObterConfig("NEXTAGENT_MODEL")
                 ?? ObterConfig("PHI_MODEL")
                 ?? ModeloPadrao;
    }

    private string? ObterConfig(string chave)
    {
        var valor = Environment.GetEnvironmentVariable(chave) ?? _config?[chave];
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    // ======================================================================
    // Operações públicas do agente
    // ======================================================================

    /// <summary>
    /// Operação generate_question: 10 questões geradas em uma única chamada em pt-BR
    /// (6 única escolha, 2 múltipla escolha, 2 dissertativa).
    /// </summary>
    public async Task<List<QuestaoAgenteDto>> GerarQuestoes(object payloadVaga)
    {
        var payload = JsonSerializer.Serialize(new
        {
            operacao = "generate_question",
            idioma = "pt-BR",
            quantidade = 10,
            vaga = payloadVaga
        });

        return await ChamarAgenteAsync(
            CarregarPromptConfig("system-prompt-generate-questions.md", PromptGerarQuestao),
            payload,
            quantidadeEsperada: 10,
            maxTokens: 4500);
    }

    /// <summary>Operação generate_more_question: 5 questões novas em pt-BR sem repetir as existentes.</summary>
    public async Task<List<QuestaoAgenteDto>> GerarMaisQuestoes(object payloadVaga, List<object> questoesExistentes)
    {
        var payload = JsonSerializer.Serialize(new
        {
            operacao = "generate_more_question",
            idioma = "pt-BR",
            quantidade = 5,
            vaga = payloadVaga,
            questoes_existentes = questoesExistentes
        });

        return await ChamarAgenteAsync(
            CarregarPromptConfig("system-prompt-generate-more-questions.md", PromptGerarMaisQuestoes),
            payload,
            quantidadeEsperada: 5,
            maxTokens: 3500);
    }

    /// <summary>
    /// Operação evaluation_user: avalia a candidatura de um candidato a uma vaga
    /// (respostas + currículo) e retorna nota geral e comentários em pt-BR.
    /// </summary>
    public async Task<AvaliacaoAgenteDto> AvaliarCandidatura(object payloadCandidatura)
    {
        var payload = JsonSerializer.Serialize(new
        {
            operacao = "evaluation_user",
            idioma = "pt-BR",
            candidatura = payloadCandidatura
        });

        return await ChamarComValidacaoAsync(
            CarregarPromptConfig("system-prompt-evaluation-user.md", PromptAvaliacaoUsuario),
            payload,
            CriarResponseFormatAvaliacao(),
            conteudo =>
            {
                var avaliacao = ExtrairAvaliacao(conteudo);
                ValidarAvaliacao(avaliacao);
                return avaliacao;
            },
            descricaoRetorno: "avaliação válida",
            maxTokens: 1500,
            timeoutLocal: TimeSpan.FromSeconds(45));
    }

    // ======================================================================
    // Carregamento de prompts e wrapper de questões
    // ======================================================================

    private static string CarregarPromptConfig(string nomeArquivo, string fallback)
    {
        try
        {
            var caminho = Path.Combine(AppContext.BaseDirectory, PastaConfig, nomeArquivo);

            if (File.Exists(caminho))
            {
                var conteudo = File.ReadAllText(caminho).Trim();
                if (!string.IsNullOrWhiteSpace(conteudo))
                {
                    Console.WriteLine($"[NextAgent] Config carregada do arquivo: {PastaConfig}/{nomeArquivo}");
                    return conteudo;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NextAgent] Falha ao carregar config '{nomeArquivo}': {ex.Message}. Usando prompt embutido.");
        }

        Console.WriteLine($"[NextAgent] Usando prompt embutido (fallback): {nomeArquivo}");
        return fallback;
    }

    private async Task<List<QuestaoAgenteDto>> ChamarAgenteAsync(
        string systemPrompt,
        string userPayload,
        int quantidadeEsperada,
        int maxTokens = 3500)
        => await ChamarComValidacaoAsync(
            systemPrompt,
            userPayload,
            CriarResponseFormatQuestoes(quantidadeEsperada),
            conteudo =>
            {
                var questoes = ExtrairQuestoes(conteudo);
                ValidarQuestoes(questoes, quantidadeEsperada);
                return questoes;
            },
            descricaoRetorno: "questões válidas",
            maxTokens: maxTokens);

    // ======================================================================
    // Schemas JSON (Structured Outputs - Responses API)
    // ======================================================================

    private static object CriarResponseFormatQuestoes(int quantidadeEsperada)
        => new
        {
            type = "json_schema",
            name = "questoes_vaga",
            strict = true,
            schema = new Dictionary<string, object>
            {
                ["type"] = "object",
                ["properties"] = new Dictionary<string, object>
                {
                    ["questoes"] = new Dictionary<string, object>
                    {
                        ["type"] = "array",
                        ["minItems"] = quantidadeEsperada,
                        ["maxItems"] = quantidadeEsperada,
                        ["items"] = new Dictionary<string, object>
                        {
                            ["type"] = "object",
                            ["additionalProperties"] = false,
                            ["properties"] = new Dictionary<string, object>
                            {
                                ["texto_questao"] = new Dictionary<string, object> { ["type"] = "string" },
                                ["classificacao_questao"] = new Dictionary<string, object>
                                {
                                    ["type"] = "string",
                                    ["enum"] = new[] { "comportamental", "tecnica", "situacional" }
                                },
                                ["tipo_questao"] = new Dictionary<string, object>
                                {
                                    ["type"] = "string",
                                    ["enum"] = new[] { "unica_escolha", "multipla_escolha", "dissertativa" }
                                },
                                ["dificuldade"] = new Dictionary<string, object>
                                {
                                    ["type"] = "string",
                                    ["enum"] = new[] { "facil", "media", "dificil" }
                                },
                                ["alternativas"] = new Dictionary<string, object>
                                {
                                    ["type"] = "array",
                                    ["items"] = new Dictionary<string, object>
                                    {
                                        ["type"] = "object",
                                        ["additionalProperties"] = false,
                                        ["properties"] = new Dictionary<string, object>
                                        {
                                            ["texto_alternativa"] = new Dictionary<string, object> { ["type"] = "string" },
                                            ["alternativa_correta"] = new Dictionary<string, object> { ["type"] = "boolean" }
                                        },
                                        ["required"] = new[] { "texto_alternativa", "alternativa_correta" }
                                    }
                                }
                            },
                            ["required"] = new[] { "texto_questao", "classificacao_questao", "tipo_questao", "dificuldade", "alternativas" }
                        }
                    }
                },
                ["required"] = new[] { "questoes" },
                ["additionalProperties"] = false
            }
        };

    private static object CriarResponseFormatAvaliacao()
        => new
        {
            type = "json_schema",
            name = "avaliacao_candidatura",
            strict = true,
            schema = new Dictionary<string, object>
            {
                ["type"] = "object",
                ["additionalProperties"] = false,
                ["properties"] = new Dictionary<string, object>
                {
                    ["nota_geral"] = new Dictionary<string, object> { ["type"] = "integer" },
                    ["comentario_respostas"] = new Dictionary<string, object> { ["type"] = "string" },
                    ["comentario_curriculo"] = new Dictionary<string, object> { ["type"] = "string" }
                },
                ["required"] = new[] { "nota_geral", "comentario_respostas", "comentario_curriculo" }
            }
        };

    // ======================================================================
    // Chamada HTTP ao Azure AI Foundry + retry e fallback Groq
    // ======================================================================

    private async Task<T> ChamarComValidacaoAsync<T>(
        string systemPrompt,
        string userPayload,
        object responseFormat,
        Func<string?, T> interpretar,
        string descricaoRetorno,
        int maxTokens = 2048,
        TimeSpan? timeoutLocal = null)
    {
        Exception? ultimoErro = null;
        string? conteudoAnterior = null;

        var systemPromptComIdioma =
            systemPrompt +
            "\n\nIMPORTANT LANGUAGE RULE: Write ALL questions, alternatives, and comments strictly in Brazilian Portuguese (pt-BR).";

        for (int tentativa = 1; tentativa <= MaxTentativas; tentativa++)
        {
            var mensagens = new List<object>
            {
                new { role = "system", content = systemPromptComIdioma },
                new { role = "user", content = userPayload }
            };

            if (tentativa > 1 && ultimoErro is not null)
            {
                var erroDeDuplicata =
                    ultimoErro.Message.Contains("duplicadas", StringComparison.OrdinalIgnoreCase) ||
                    ultimoErro.Message.Contains("repetida", StringComparison.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(conteudoAnterior) && !erroDeDuplicata)
                    mensagens.Add(new { role = "assistant", content = conteudoAnterior });

                mensagens.Add(new
                {
                    role = "user",
                    content = $"A resposta anterior foi rejeitada na validação: {ultimoErro.Message} " +
                              "Corrija exatamente esse problema, siga o schema e as regras do system prompt, " +
                              "escreva tudo em Português do Brasil (pt-BR) e responda somente com o JSON."
                });
            }

            var corpo = new Dictionary<string, object?>
            {
                ["model"] = _model,
                ["input"] = mensagens,
                ["max_output_tokens"] = Math.Max(maxTokens, 1500),
                ["text"] = new { format = responseFormat }
            };

            // Modelos GPT-5 usam reasoning; modelos GPT-4.1 / GPT-4o usam temperature
            if (_model.StartsWith("gpt-5", StringComparison.OrdinalIgnoreCase))
            {
                corpo["reasoning"] = new { effort = "minimal" };
            }
            else
            {
                corpo["temperature"] = tentativa switch
                {
                    1 => 0.3,
                    2 => 0.5,
                    _ => 0.7
                };
            }

            try
            {
                using var ctsLocal = new CancellationTokenSource(timeoutLocal ?? TimeSpan.FromMinutes(2));
                using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
                request.Content = JsonContent.Create(corpo);

                using var resposta = await _http.SendAsync(request, ctsLocal.Token);
                var responseBody = await resposta.Content.ReadAsStringAsync(ctsLocal.Token);

                if (resposta.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    var espera = resposta.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(4 * tentativa);
                    Console.WriteLine($"[NextAgent] Rate limit (429) no Azure AI Foundry ({_model}). Aguardando {espera.TotalSeconds:F0}s (tentativa {tentativa}/{MaxTentativas})...");
                    ultimoErro = new Exception($"Rate limit (429) no Azure AI Foundry: {responseBody}");
                    await Task.Delay(espera, CancellationToken.None);
                    continue;
                }

                if (!resposta.IsSuccessStatusCode)
                    throw new HttpRequestException($"Erro Azure AI Foundry ({(int)resposta.StatusCode}): {responseBody}");

                var conteudo = ExtrairTextoResposta(responseBody);
                conteudoAnterior = conteudo;

                Console.WriteLine($"[NextAgent] Resposta bruta ({_model}): {(conteudo.Length > 4000 ? conteudo[..4000] : conteudo)}");
                return interpretar(conteudo);
            }
            catch (OperationCanceledException ex)
            {
                ultimoErro = new TimeoutException("Tempo limite excedido aguardando resposta do Azure AI Foundry.", ex);
                Console.WriteLine($"[NextAgent] Timeout na tentativa {tentativa}/{MaxTentativas}. Interrompendo retries.");
                break;
            }
            catch (HttpRequestException ex)
            {
                ultimoErro = ex;
                Console.WriteLine($"[NextAgent] Falha HTTP no Azure AI Foundry: {ex.Message}. Interrompendo retries.");
                break;
            }
            catch (Exception ex)
            {
                ultimoErro = ex;
                Console.WriteLine($"[NextAgent] Tentativa {tentativa}/{MaxTentativas} falhou: {ex.Message}");
                await Task.Delay(500 * tentativa, CancellationToken.None);
            }
        }

        // Fallback automático para o Groq caso exista API key configurada
        var groqKey = ObterGroqApiKey();
        if (!string.IsNullOrWhiteSpace(groqKey))
        {
            try
            {
                Console.WriteLine("[NextAgent] Acionando fallback via Groq...");
                var conteudoGroq = await ChamarGroqFallbackAsync(groqKey, systemPromptComIdioma, userPayload, maxTokens);
                return interpretar(conteudoGroq);
            }
            catch (Exception ex)
            {
                ultimoErro = new Exception($"Azure: {ultimoErro?.Message} | Groq: {ex.Message}");
                Console.WriteLine($"[NextAgent] Fallback Groq falhou: {ex.Message}");
            }
        }

        throw new DomainException($"O agente não retornou {descricaoRetorno}: {ultimoErro?.Message}");
    }

    private static string ExtrairTextoResposta(string responseBody)
    {
        using var doc = JsonDocument.Parse(responseBody);

        if (doc.RootElement.TryGetProperty("output", out var outputArray) &&
            outputArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in outputArray.EnumerateArray())
            {
                if (item.TryGetProperty("type", out var typeProp) &&
                    typeProp.GetString() == "message" &&
                    item.TryGetProperty("content", out var contentArray) &&
                    contentArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var contentItem in contentArray.EnumerateArray())
                    {
                        if (contentItem.TryGetProperty("type", out var contentType) &&
                            contentType.GetString() == "output_text" &&
                            contentItem.TryGetProperty("text", out var textProp))
                        {
                            return textProp.GetString() ?? string.Empty;
                        }
                    }
                }
            }
        }

        return string.Empty;
    }

    private string? ObterGroqApiKey()
        => ObterConfig("GROQ_API_KEY");

    private async Task<string?> ChamarGroqFallbackAsync(
        string apiKey,
        string systemPrompt,
        string userPayload,
        int maxTokens)
    {
        const string contratoJsonGroq =
            """

            STRICT JSON CONTRACT (use these exact property names):
            - LANGUAGE: Write ALL texts (texto_questao, texto_alternativa, comentario_respostas, comentario_curriculo) strictly in Brazilian Portuguese (pt-BR). Keep enum values (comportamental, tecnica, situacional, unica_escolha, multipla_escolha, dissertativa, facil, media, dificil) exact.
            - For questions: {"questoes":[{"texto_questao":"string","classificacao_questao":"comportamental|tecnica|situacional","tipo_questao":"unica_escolha|multipla_escolha|dissertativa","dificuldade":"facil|media|dificil","alternativas":[{"texto_alternativa":"string","alternativa_correta":false}]}]}
            - Every item inside "alternativas" MUST be an object with "texto_alternativa" (string) and "alternativa_correta" (boolean). NEVER return an array of strings.
            - For evaluation: {"nota_geral":0,"comentario_respostas":"string","comentario_curriculo":"string"}
            """;

        using var request = new HttpRequestMessage(HttpMethod.Post, UrlGroqCompletions);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            model = ModeloGroqFallback,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt + contratoJsonGroq },
                new { role = "user", content = userPayload }
            },
            temperature = 0.3,
            max_tokens = Math.Max(maxTokens, 3500),
            response_format = new { type = "json_object" }
        });

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        using var response = await _http.SendAsync(request, cts.Token);
        var responseBody = await response.Content.ReadAsStringAsync(cts.Token);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Erro Groq ({(int)response.StatusCode}): {responseBody}");

        using var doc = JsonDocument.Parse(responseBody);
        var conteudo = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        Console.WriteLine($"[NextAgent] Resposta bruta (Groq): {(conteudo?.Length > 4000 ? conteudo[..4000] : conteudo)}");
        return conteudo;
    }

    // ======================================================================
    // Extração, validação e conversores
    // ======================================================================

    private static List<QuestaoAgenteDto> ExtrairQuestoes(string? conteudo)
    {
        if (string.IsNullOrWhiteSpace(conteudo))
            throw new Exception("Resposta vazia do agente.");

        var inicio = conteudo.IndexOf('{');
        var fim = conteudo.LastIndexOf('}');

        if (inicio < 0 || fim <= inicio)
            throw new Exception("Resposta do agente não contém JSON.");

        var resposta = JsonSerializer.Deserialize<AgenteQuestoesRespostaDto>(
            conteudo.Substring(inicio, fim - inicio + 1), JsonOptions);

        if (resposta?.questoes == null || resposta.questoes.Count == 0)
            throw new Exception("Resposta do agente sem questões.");

        return resposta.questoes;
    }

    private static AvaliacaoAgenteDto ExtrairAvaliacao(string? conteudo)
    {
        if (string.IsNullOrWhiteSpace(conteudo))
            throw new Exception("Resposta vazia do agente.");

        var inicio = conteudo.IndexOf('{');
        var fim = conteudo.LastIndexOf('}');

        if (inicio < 0 || fim <= inicio)
            throw new Exception("Resposta do agente não contém JSON.");

        var avaliacao = JsonSerializer.Deserialize<AvaliacaoAgenteDto>(
            conteudo.Substring(inicio, fim - inicio + 1), JsonOptions);

        if (avaliacao == null)
            throw new Exception("Resposta do agente sem avaliação.");

        return avaliacao;
    }

    private static void ValidarAvaliacao(AvaliacaoAgenteDto avaliacao)
    {
        if (avaliacao.nota_geral is < 0 or > 100)
            throw new Exception($"nota_geral fora do intervalo 0-100: {avaliacao.nota_geral}.");

        if (string.IsNullOrWhiteSpace(avaliacao.comentario_respostas))
            throw new Exception("Avaliação sem comentário sobre as respostas.");

        if (string.IsNullOrWhiteSpace(avaliacao.comentario_curriculo))
            throw new Exception("Avaliação sem comentário sobre o currículo.");
    }

    private static string RemoverPrefixoVerdadeiroFalso(string? texto)
    {
        var normalizado = (texto ?? string.Empty).Trim();
        var prefixos = new[]
        {
            "verdadeiro ou falso:", "verdade ou falso:",
            "verdadeiro/falso:", "verdade/falso:", "v/f:"
        };

        foreach (var prefixo in prefixos)
        {
            if (normalizado.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase))
                return normalizado[prefixo.Length..].Trim();
        }

        return normalizado;
    }

    private static void ValidarQuestoes(List<QuestaoAgenteDto> questoes, int quantidadeEsperada)
    {
        if (questoes.Count != quantidadeEsperada)
            throw new Exception($"Agente retornou {questoes.Count} questões, esperado {quantidadeEsperada}.");

        var dificuldadesValidas = DificuldadesValidas.Split('|');

        foreach (var questao in questoes)
        {
            if (string.IsNullOrWhiteSpace(questao.texto_questao))
                throw new Exception("Questão sem texto retornada pelo agente.");

            var tipo = ConverterTipoQuestao(questao.tipo_questao);
            _ = ConverterClassificacaoQuestao(questao.classificacao_questao);

            if (tipo == TipoQuestaoEnum.VerdadeiroFalso)
                throw new Exception("verdadeiro_falso não é permitido; use unica_escolha, multipla_escolha ou dissertativa.");

            if (!string.IsNullOrWhiteSpace(questao.dificuldade)
                && !dificuldadesValidas.Contains(questao.dificuldade.Trim().ToLowerInvariant()))
                throw new Exception($"Dificuldade inválida: {questao.dificuldade}.");

            var totalCorretas = questao.alternativas.Count(a => a.alternativa_correta == true);
            var textoNormalizado = RemoverPrefixoVerdadeiroFalso(questao.texto_questao);
            questao.texto_questao = textoNormalizado;

            if (tipo == TipoQuestaoEnum.Dissertativa
                && questao.alternativas.All(a => string.IsNullOrWhiteSpace(a.texto_alternativa)))
            {
                questao.alternativas.Clear();
            }

            var alternativasTexto = questao.alternativas
                .Select(a => a.texto_alternativa?.Trim() ?? string.Empty)
                .ToList();

            if (alternativasTexto.Any(string.IsNullOrWhiteSpace))
                throw new Exception("Alternativa sem texto retornada pelo agente.");

            if (alternativasTexto.Count != alternativasTexto.Distinct(StringComparer.OrdinalIgnoreCase).Count())
            {
                var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var alternativa in questao.alternativas)
                {
                    var texto = alternativa.texto_alternativa?.Trim() ?? string.Empty;
                    if (vistos.Add(texto))
                        continue;

                    var substituto = "Nenhuma das anteriores";
                    var numero = 2;
                    while (!vistos.Add(substituto))
                        substituto = $"Nenhuma das anteriores ({numero++})";

                    alternativa.texto_alternativa = substituto;
                    alternativa.alternativa_correta = false;
                }

                alternativasTexto = questao.alternativas
                    .Select(a => a.texto_alternativa?.Trim() ?? string.Empty)
                    .ToList();
                totalCorretas = questao.alternativas.Count(a => a.alternativa_correta == true);
            }

            switch (tipo)
            {
                case TipoQuestaoEnum.UnicaEscolha:
                    if (questao.alternativas.Count != 5 || totalCorretas != 1)
                        throw new Exception("unica_escolha exige 5 alternativas com exatamente 1 correta.");
                    break;

                case TipoQuestaoEnum.MultiplaEscolha:
                    if (questao.alternativas.Count != 5 || totalCorretas < 1 || totalCorretas > 4)
                        throw new Exception("multipla_escolha exige 5 alternativas com 1 a 4 corretas.");
                    break;

                case TipoQuestaoEnum.VerdadeiroFalso:
                    if (questao.alternativas.Count != 2 || totalCorretas != 1)
                        throw new Exception("verdadeiro_falso exige 2 alternativas com exatamente 1 correta.");

                    var textoLower = textoNormalizado.ToLowerInvariant();
                    var proibidosVf = new[]
                    {
                        "explique", "descreva", "justifique", "comente",
                        "cite", "detalhe", "informe", "verdade ou falso", "verdadeiro ou falso"
                    };

                    if (textoNormalizado.Contains('?') || proibidosVf.Any(p => textoLower.Contains(p)))
                        throw new Exception("verdadeiro_falso deve ser uma afirmação declarativa, sem pedir explicação ou justificativa.");

                    var respostasVf = alternativasTexto
                        .Select(t => t.ToLowerInvariant())
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                    if (respostasVf.SetEquals(new[] { "verdade", "falso" }))
                    {
                        foreach (var alternativa in questao.alternativas)
                        {
                            alternativa.texto_alternativa = alternativa.texto_alternativa
                                .Trim()
                                .Equals("verdade", StringComparison.OrdinalIgnoreCase)
                                    ? "Verdadeiro"
                                    : "Falso";
                        }
                    }
                    else if (!respostasVf.SetEquals(new[] { "verdadeiro", "falso" }))
                    {
                        throw new Exception("verdadeiro_falso exige alternativas exatamente 'Verdadeiro' e 'Falso'.");
                    }
                    break;

                case TipoQuestaoEnum.Dissertativa:
                    if (questao.alternativas.Count != 0)
                        throw new Exception("dissertativa não pode ter alternativas.");
                    break;
            }
        }

        if (quantidadeEsperada == 5)
        {
            var tiposLote = questoes
                .Select(q => ConverterTipoQuestao(q.tipo_questao))
                .ToList();

            var totalUnica = tiposLote.Count(t => t == TipoQuestaoEnum.UnicaEscolha);
            var totalMultipla = tiposLote.Count(t => t == TipoQuestaoEnum.MultiplaEscolha);
            var totalDissertativa = tiposLote.Count(t => t == TipoQuestaoEnum.Dissertativa);

            if (totalUnica != 3 || totalMultipla != 1 || totalDissertativa != 1)
            {
                throw new Exception("O lote deve ter exatamente 3 unica_escolha, 1 multipla_escolha e 1 dissertativa (sem verdadeiro_falso).");
            }

            var classificacoesLote = questoes
                .Select(q => ConverterClassificacaoQuestao(q.classificacao_questao))
                .ToHashSet();

            if (classificacoesLote.Count < 3)
                throw new Exception("O lote deve conter questões comportamentais, tecnicas e situacionais.");
        }

        if (questoes.GroupBy(q => q.texto_questao.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            throw new Exception("Agente retornou questões duplicadas no lote.");
    }

    public static TipoQuestaoEnum ConverterTipoQuestao(string valor)
        => valor.Trim().ToLowerInvariant() switch
        {
            "verdadeiro_falso" => TipoQuestaoEnum.VerdadeiroFalso,
            "unica_escolha" => TipoQuestaoEnum.UnicaEscolha,
            "multipla_escolha" => TipoQuestaoEnum.MultiplaEscolha,
            "dissertativa" => TipoQuestaoEnum.Dissertativa,
            _ => throw new DomainException($"tipo_questao inválido: {valor}. Valores aceitos: verdadeiro_falso, unica_escolha, multipla_escolha, dissertativa.")
        };

    public static ClassificacaoQuestaoEnum ConverterClassificacaoQuestao(string valor)
        => valor.Trim().ToLowerInvariant() switch
        {
            "comportamental" => ClassificacaoQuestaoEnum.Comportamental,
            "tecnica" => ClassificacaoQuestaoEnum.Tecnica,
            "situacional" => ClassificacaoQuestaoEnum.Situacional,
            _ => throw new DomainException($"classificacao_questao inválida: {valor}. Valores aceitos: comportamental, tecnica, situacional.")
        };

    public static string ConverterTipoQuestaoParaString(TipoQuestaoEnum tipo)
        => tipo switch
        {
            TipoQuestaoEnum.VerdadeiroFalso => "verdadeiro_falso",
            TipoQuestaoEnum.UnicaEscolha => "unica_escolha",
            TipoQuestaoEnum.MultiplaEscolha => "multipla_escolha",
            _ => "dissertativa"
        };
}