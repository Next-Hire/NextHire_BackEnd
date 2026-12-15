using System.Net.Http.Json;
using System.Text.Json;
using NextHire_API.Domains;
using NextHire_API.DTOs.AvaliacaoAgenteDTO;
using NextHire_API.DTOs.QuestaoDTO;
using NextHire_API.Exceptions;

namespace NextHire_API.Applications.Services;

/// <summary>
/// Cliente do Next Agent: consome diretamente o LM Studio (API compatível OpenAI)
/// para gerar questões da vaga. NÃO usar gateway do OpenClaw como intermediário
/// (harness de tools induz o modelo de 7B a invocar a operação como ferramenta).
/// Os system prompts vêm dos arquivos versionados em Config/NextAgent/ (pacote
/// de integração do agente), com fallback embutido. A requisição usa response_format
/// json_schema (grammar estruturada): garante JSON parseável e a quantidade exata
/// de questões; a validação abaixo cobre alternativas, gabarito e duplicatas,
/// repetindo a chamada até 3 vezes (modelo estocástico).
/// </summary>
public class V0NextAgentServiceV0
{
    private readonly HttpClient _http;

    private const string Modelo = "qwen2.5-7b-instruct";
    // private const string Modelo = "phi-4-mini-instruct";
    private const int MaxTentativas = 3;

    /// <summary>Pasta (relativa à saída do build) com os arquivos de config do agente.</summary>
    private const string PastaConfig = "Config/NextAgent";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private const string DificuldadesValidas = "facil|media|dificil";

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
        - All text in the language of the job. No extra fields.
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
        - All text in the language of the job. No extra fields.
        """;

    private const string PromptAvaliacaoUsuario =
        """
        You are the candidate-evaluation engine of Next Hire (a job-application platform).
        You receive a JSON with the job (vaga), the candidate's answers (with status
        acertou/errou for objective questions) and the candidate's resume (curriculo).

        OUTPUT RULES (absolute):
        - Reply with ONE JSON object and nothing else: {"nota_geral":0,"comentario_respostas":"...","comentario_curriculo":"..."}
        - The first character of your reply must be "{" and the last "}". No prose, no markdown, no code fences.
        - All text in the language of the job ("language" field).
        - nota_geral: integer 0-100, weighting: objective-question status (from the backend) + quality of the dissertative answers + coherence with the resume.
        - comentario_respostas: direct human tone, citing real evidence (e.g., "na dissertativa 4 ele descreveu..."), distinguishing missing evidence from negative evidence, flagging inconsistencies.
        - comentario_curriculo: job x resume comparison (matches, gaps, points to verify in interview). Use only received data - never invent experiences, technologies or facts.
        - No extra fields, no hiring decision, no ranking.
        - If resume or answers are missing, narrow the scope and explain it in the comments.
        - If the respostas array is empty, state explicitly in comentario_respostas that the candidate has not answered any question of this job yet; never mention any answer, question number or dissertative.
        - Cite only items present in the received data. Never invent question numbers, answers, experiences, technologies or facts.
        """;

    public V0NextAgentServiceV0(HttpClient http)
        => _http = http;

    /// <summary>
    /// Operação generate_question: 10 questões geradas por tipo (6 única, 2 múltipla, 2 dissertativa).
    /// Lotes por tipo tornam o formato determinístico mesmo com um modelo local pequeno.
    /// </summary>
    // public async Task<List<QuestaoAgenteDto>> GerarQuestoes(object payloadVaga)
    // {
    //     var todas = new List<QuestaoAgenteDto>();
    //
    //     var unicas = await GerarLotePorTipo(
    //         "unica_escolha", 6,
    //         "Q1 comportamental, Q2 tecnica, Q3 situacional, Q4 comportamental, Q5 tecnica, Q6 situacional",
    //         payloadVaga, todas);
    //     todas.AddRange(unicas);
    //
    //     var multiplas = await GerarLotePorTipo(
    //         "multipla_escolha", 2,
    //         "Q1 tecnica, Q2 situacional",
    //         payloadVaga, todas);
    //     todas.AddRange(multiplas);
    //
    //     var dissertativas = await GerarLotePorTipo(
    //         "dissertativa", 2,
    //         "Q1 comportamental, Q2 tecnica",
    //         payloadVaga, todas);
    //     todas.AddRange(dissertativas);
    //
    //     return todas;
    // }

    public async Task<List<QuestaoAgenteDto>> GerarQuestoes(object payloadVaga)
    {
        var todas = new List<QuestaoAgenteDto>();

        var unicasParte1 = await GerarLotePorTipo(
            "unica_escolha", 3,
            "Q1 comportamental, Q2 tecnica, Q3 situacional",
            payloadVaga, todas);
        todas.AddRange(unicasParte1);

        var unicasParte2 = await GerarLotePorTipo(
            "unica_escolha", 3,
            "Q1 comportamental, Q2 tecnica, Q3 situacional",
            payloadVaga, todas);
        todas.AddRange(unicasParte2);

        var multiplas = await GerarLotePorTipo(
            "multipla_escolha", 2,
            "Q1 tecnica, Q2 situacional",
            payloadVaga, todas);
        todas.AddRange(multiplas);

        var dissertativas = await GerarLotePorTipo(
            "dissertativa", 2,
            "Q1 comportamental, Q2 tecnica",
            payloadVaga, todas);
        todas.AddRange(dissertativas);

        return todas;
    }    
    
    
    
    
    
    
    
    
    
    /// <summary>
    /// Gera um lote homogêneo (um único tipo de questão) para garantir a distribuição
    /// 6/2/2 sem depender do modelo respeitar uma tabela mista.
    /// </summary>
    private async Task<List<QuestaoAgenteDto>> GerarLotePorTipo(
        string tipoEsperado,
        int quantidade,
        string planoClassificacoes,
        object payloadVaga,
        List<QuestaoAgenteDto> jaGeradas)
    {
        var regraTipo = tipoEsperado switch
        {
            "unica_escolha" =>
                "- Each question MUST have exactly 5 alternatives and exactly 1 correct alternative.\n" +
                "- Ask for a verifiable fact/concept. NEVER ask opinion or 'which tool do you use/prefer' questions where multiple options are valid.\n",
            "multipla_escolha" =>
                "- Each question MUST have exactly 5 alternatives and 2 to 4 correct alternatives (select all that apply).\n" +
                "- Wrong alternatives must be clearly incorrect.\n",
            _ =>
                "- Each question MUST be open-ended (dissertativa) with \"alternativas\": [].\n"
        };

        var systemPrompt =
            "You are the question-generation engine of Next Hire.\n" +
            $"Generate EXACTLY {quantidade} NEW questions, ALL with tipo_questao = \"{tipoEsperado}\".\n" +
            $"Classification plan (classificacao_questao): {planoClassificacoes}.\n" +
            "- NEVER generate verdadeiro_falso / verdadeiro ou falso.\n" +
            "- Every question object MUST include texto_questao with the complete statement.\n" +
            "- unica_escolha/multipla_escolha: direct question ending with ?.\n" +
            regraTipo +
            "- Base on title, cargo/occupation, technical_skills and responsibilities.\n" +
            "- Do NOT repeat scenario, text or competency of questoes_existentes.\n" +
            "- All text in the language of the job. No extra fields.\n" +
            "- Reply with ONLY the JSON object.";

        var existentes = jaGeradas
            .Select(q => (object)new
            {
                texto_questao = q.texto_questao,
                classificacao_questao = q.classificacao_questao,
                tipo_questao = q.tipo_questao
            })
            .ToList();

        var payload = JsonSerializer.Serialize(new
        {
            operacao = "generate_more_question",
            quantidade,
            vaga = payloadVaga,
            questoes_existentes = existentes
        });

        return await ChamarComValidacaoAsync(
            systemPrompt,
            payload,
            CriarResponseFormatQuestoes(quantidade),
            conteudo =>
            {
                var questoes = ExtrairQuestoes(conteudo);
                ValidarQuestoes(questoes, quantidade);

                if (questoes.Any(q => ConverterTipoQuestao(q.tipo_questao) != ConverterTipoQuestao(tipoEsperado)))
                    throw new Exception($"Todas as questões devem ser do tipo {tipoEsperado}.");

                var textosAnteriores = jaGeradas
                    .Select(q => q.texto_questao.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (questoes.Any(q => textosAnteriores.Contains(q.texto_questao.Trim())))
                    throw new Exception("Questão repetida em relação aos lotes anteriores; gere questões diferentes.");

                return questoes;
            },
            descricaoRetorno: "questões válidas");
    }

    /// <summary>Operação generate_more_question: 5 questões novas sem repetir as existentes.</summary>
    public async Task<List<QuestaoAgenteDto>> GerarMaisQuestoes(object payloadVaga, List<object> questoesExistentes)
    {
        var payload = JsonSerializer.Serialize(new
        {
            operacao = "generate_more_question",
            quantidade = 5,
            vaga = payloadVaga,
            questoes_existentes = questoesExistentes
        });

        return await ChamarAgenteAsync(
            CarregarPromptConfig("system-prompt-generate-more-questions.md", PromptGerarMaisQuestoes),
            payload, quantidadeEsperada: 5);
    }

    /// <summary>
    /// Operação evaluation_user: avalia a candidatura de um candidato a uma vaga
    /// (respostas + currículo) e retorna nota geral e comentários do agente.
    /// </summary>
    public async Task<AvaliacaoAgenteDto> AvaliarCandidatura(object payloadCandidatura)
    {
        var payload = JsonSerializer.Serialize(new
        {
            operacao = "evaluation_user",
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
            descricaoRetorno: "avaliação válida");
    }

    // ======================================================================
    // Chamada HTTP + validação obrigatória com retry
    // ======================================================================

    /// <summary>
    /// Carrega o system prompt da config versionada do Next Agent
    /// (arquivos .md do pacote de integração, copiados para a saída do build).
    /// Se o arquivo não existir, usa o prompt embutido como fallback.
    /// </summary>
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

    private async Task<List<QuestaoAgenteDto>> ChamarAgenteAsync(string systemPrompt, string userPayload, int quantidadeEsperada)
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
            descricaoRetorno: "questões válidas");

    /// <summary>
    /// Grammar estruturada das operações de geração de questões:
    /// garante JSON parseável e a quantidade exata de questões (minItems/maxItems).
    /// A validação em código cobre o restante (alternativas, gabarito).
    /// </summary>
    private static object CriarResponseFormatQuestoes(int quantidadeEsperada)
        => new
        {
            type = "json_schema",
            json_schema = new
            {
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
            }
        };

    /// <summary>Grammar estruturada da operação evaluation_user.</summary>
    // private static object CriarResponseFormatAvaliacao()
    //     => new
    //     {
    //         type = "json_schema",
    //         json_schema = new
    //         {
    //             name = "avaliacao_candidatura",
    //             strict = true,
    //             schema = new
    //             {
    //                 type = "object",
    //                 properties = new Dictionary<string, object>
    //                 {
    //                     ["nota_geral"] = new Dictionary<string, object>
    //                     {
    //                         ["type"] = "integer",
    //                         ["minimum"] = 0,
    //                         ["maximum"] = 100
    //                     },
    //                     ["comentario_respostas"] = new Dictionary<string, object> { ["type"] = "string" },
    //                     ["comentario_curriculo"] = new Dictionary<string, object> { ["type"] = "string" }
    //                 },
    //                 required = new[] { "nota_geral", "comentario_respostas", "comentario_curriculo" }
    //             }
    //         }
    //     };

    
    
    private static object CriarResponseFormatAvaliacao()
        => new
        {
            type = "json_schema",
            json_schema = new
            {
                name = "avaliacao_candidatura",
                strict = true,
                schema = new
                {
                    type = "object",
                    properties = new Dictionary<string, object>
                    {
                        ["nota_geral"] = new Dictionary<string, object>
                        {
                            ["type"] = "integer",
                            ["minimum"] = 0,
                            ["maximum"] = 100
                        },
                        ["comentario_respostas"] = new Dictionary<string, object>
                        {
                            ["type"] = "string",
                            ["minLength"] = 15
                        },
                        ["comentario_curriculo"] = new Dictionary<string, object>
                        {
                            ["type"] = "string",
                            ["minLength"] = 20
                        }
                    },
                    required = new[] { "nota_geral", "comentario_respostas", "comentario_curriculo" }
                }
            }
        };
    
    
    
    
    
    /// <summary>
    /// Executa a operação no LM Studio com a grammar estruturada informada,
    /// extrai o JSON da resposta e delega a interpretação/validação para quem chamou.
    /// Repete até MaxTentativas (modelo estocástico).
    /// </summary>
    private async Task<T> ChamarComValidacaoAsync<T>(
        string systemPrompt,
        string userPayload,
        object responseFormat,
        Func<string?, T> interpretar,
        string descricaoRetorno)
    {
        Exception? ultimoErro = null;
        string? conteudoAnterior = null;

        for (int tentativa = 1; tentativa <= MaxTentativas; tentativa++)
        {
            var mensagens = new List<object>
            {
                new { role = "system", content = systemPrompt },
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
                              "Corrija exatamente esse problema, siga o schema e as regras do system prompt " +
                              "e responda somente com o JSON."
                });
            }

            var temperatura = tentativa switch
            {
                1 => 0.4,
                2 => 0.65,
                _ => 0.85
            };

            var corpo = new Dictionary<string, object?>
            {
                ["model"] = Modelo,
                ["messages"] = mensagens,
                ["temperature"] = temperatura,
                ["max_tokens"] = 8192,
                ["frequency_penalty"] = 0.4,
                ["presence_penalty"] = 0.3,
                ["stream"] = false,
                ["response_format"] = responseFormat
            };
        
        
        
        // for (int tentativa = 1; tentativa <= MaxTentativas; tentativa++)
        // {
        //     var mensagens = new List<object>
        //     {
        //         new { role = "system", content = systemPrompt },
        //         new { role = "user", content = userPayload }
        //     };
        //
        //     if (tentativa > 1 && ultimoErro is not null)
        //     {
        //         if (!string.IsNullOrWhiteSpace(conteudoAnterior))
        //             mensagens.Add(new { role = "assistant", content = conteudoAnterior });
        //
        //         mensagens.Add(new
        //         {
        //             role = "user",
        //             content = $"A resposta anterior foi rejeitada na validação: {ultimoErro.Message} " +
        //                       "Corrija exatamente esse problema, siga o schema e as regras do system prompt " +
        //                       "e responda somente com o JSON."
        //         });
        //     }
        //
        //     // var corpo = new Dictionary<string, object?>
        //     // {
        //     //     ["model"] = Modelo,
        //     //     ["messages"] = mensagens,
        //     //     ["temperature"] = 0.2,
        //     //     ["max_tokens"] = 8192,
        //     //     ["stream"] = false,
        //     //     ["response_format"] = responseFormat
        //     // };
            
 
            try
            {
                var resposta = await _http.PostAsJsonAsync("/v1/chat/completions", corpo);
                resposta.EnsureSuccessStatusCode();

                var completions = await resposta.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
                var conteudo = completions
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                conteudoAnterior = conteudo;
                Console.WriteLine($"[NextAgent] Resposta bruta: {(conteudo?.Length > 4000 ? conteudo[..4000] : conteudo)}");
                return interpretar(conteudo);
            }
            catch (Exception ex)
            {
                ultimoErro = ex;
                Console.WriteLine($"[NextAgent] Tentativa {tentativa}/{MaxTentativas} falhou: {ex.Message}");
                await Task.Delay(500 * tentativa);
            }
        }

        throw new DomainException($"O agente não retornou {descricaoRetorno} após {MaxTentativas} tentativas: {ultimoErro?.Message}");
    }
    
    
    
    
    
    
    
    
    
    

    /// <summary>Extrai o JSON da resposta (o modelo pode incluir prose ou code fences).</summary>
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

    /// <summary>Extrai o JSON da avaliação (o modelo pode incluir prose ou code fences).</summary>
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

    /// <summary>
    /// Validação obrigatória da avaliação (modelo estocástico):
    /// nota_geral inteiro entre 0 e 100 e os dois comentários preenchidos.
    /// </summary>
    private static void ValidarAvaliacao(AvaliacaoAgenteDto avaliacao)
    {
        if (avaliacao.nota_geral is < 0 or > 100)
            throw new Exception($"nota_geral fora do intervalo 0-100: {avaliacao.nota_geral}.");

        if (string.IsNullOrWhiteSpace(avaliacao.comentario_respostas))
            throw new Exception("Avaliação sem comentário sobre as respostas.");

        if (string.IsNullOrWhiteSpace(avaliacao.comentario_curriculo))
            throw new Exception("Avaliação sem comentário sobre o currículo.");
    }

    /// <summary>
    /// Validação obrigatória (modelo estocástico):
    /// 1. quantidade exata de questões;
    /// 2. nº de alternativas por tipo (unica/multipla = 5, verdadeiro_falso = 2, dissertativa = 0);
    /// 3. classificacao_questao, tipo_questao e dificuldade dentro dos enums;
    /// 4. regras de gabarito (1 correta em unica/vf; 1 a 4 em multipla);
    /// 5. sem textos duplicados no lote.
    /// </summary>
    /// <summary>
    /// O modelo insiste em prefixar V/F com "Verdadeiro ou falso:"; removemos o prefixo
    /// para manter o enunciado como afirmação declarativa (sem perder conteúdo).
    /// </summary>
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
            // dissertativa com alternativas vazias (ex.: [{}]) é um ruído comum do modelo;
            // limpamos em vez de rejeitar o lote inteiro.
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

            // Conta nos itens do lote (um HashSet contaria apenas os tipos distintos).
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

    // ======================================================================
    // Conversão das strings técnicas do agente para os enums do PostgreSQL
    // (Enum.TryParse não resolve: os PgName usam underscore)
    // ======================================================================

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

    /// <summary>Converte o enum do banco para a string técnica do contrato do agente.</summary>
    public static string ConverterTipoQuestaoParaString(TipoQuestaoEnum tipo)
        => tipo switch
        {
            TipoQuestaoEnum.VerdadeiroFalso => "verdadeiro_falso",
            TipoQuestaoEnum.UnicaEscolha => "unica_escolha",
            TipoQuestaoEnum.MultiplaEscolha => "multipla_escolha",
            _ => "dissertativa"
        };
}
