using System.Text.Json.Serialization;

namespace NextHire_API.DTOs.AvaliacaoAgenteDTO;

// ============================================================
// Contrato de ENTRADA enviado ao Next Agent (evaluation_user)
// ============================================================

public class AvaliacaoCandidaturaPayloadDto
{
    [JsonPropertyName("vaga")]
    public AvaliacaoVagaPayloadDto Vaga { get; set; } = new();

    [JsonPropertyName("candidato")]
    public AvaliacaoCandidatoPayloadDto Candidato { get; set; } = new();

    [JsonPropertyName("respostas")]
    public List<AvaliacaoRespostaPayloadDto> Respostas { get; set; } = new();

    [JsonPropertyName("curriculo")]
    public object? Curriculo { get; set; }
}

public class AvaliacaoVagaPayloadDto
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("language")]
    public string Language { get; set; } = "pt-BR";

    [JsonPropertyName("experience_level")]
    public string ExperienceLevel { get; set; } = string.Empty;

    [JsonPropertyName("technical_skills")]
    public List<string> TechnicalSkills { get; set; } = new();
}

public class AvaliacaoCandidatoPayloadDto
{
    [JsonPropertyName("nome")]
    public string Nome { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}

public class AvaliacaoRespostaPayloadDto
{
    [JsonPropertyName("questao_id")]
    public int QuestaoId { get; set; }

    [JsonPropertyName("tipo_questao")]
    public string TipoQuestao { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("resposta")]
    public string? Resposta { get; set; }
}

// ============================================================
// Contrato de SAÍDA do Next Agent (LM Studio) — evaluation_user
// Schema: {"nota_geral":0,"comentario_respostas":"...","comentario_curriculo":"..."}
// ============================================================

public class AvaliacaoAgenteDto
{
    /// <summary>Nota geral da candidatura (0 a 100).</summary>
    [JsonPropertyName("nota_geral")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int nota_geral { get; set; }

    /// <summary>Comentário do agente sobre as respostas dadas na vaga.</summary>
    [JsonPropertyName("comentario_respostas")]
    public string comentario_respostas { get; set; } = string.Empty;

    /// <summary>Comentário do agente comparando o currículo com a vaga.</summary>
    [JsonPropertyName("comentario_curriculo")]
    public string comentario_curriculo { get; set; } = string.Empty;
}

// ============================================================
// DTO de leitura (persistido no banco)
// ============================================================

public class ListarAvaliacaoAgenteDto
{
    public int avaliacaoId { get; set; }

    public int vagaId { get; set; }

    public int candidatoId { get; set; }

    public string? nomeCandidato { get; set; }

    public int notaGeral { get; set; }

    public int? softSkills { get; set; }

    public int? hardSkills { get; set; }

    public int? situacao { get; set; }

    public string comentarioRespostas { get; set; } = string.Empty;

    public string comentarioCurriculo { get; set; } = string.Empty;

    public DateTime? dataAvaliacao { get; set; }
}