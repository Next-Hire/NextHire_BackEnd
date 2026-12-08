using System.Text.Json;
using NextHire_API.Domains;

namespace NextHire_API.DTOs.QuestionarioCandidatoDTO;

public class AlternativaRespostaDTOPS
{
    public int AlternativaId { get; set; }
    public string TextoAlternativa { get; set; } = string.Empty;
    public bool AlternativaCorreta { get; set; }
}

public class RespostaCandidatoItemDTOPS
{
    public int QuestaoId { get; set; }
    public string TextoQuestao { get; set; } = string.Empty;
    public ClassificacaoQuestaoEnum ClassificacaoQuestao { get; set; }
    public string ClassificacaoLabel { get; set; } = string.Empty;
    public TipoQuestaoEnum TipoQuestao { get; set; }
    public string TipoQuestaoLabel { get; set; } = string.Empty;
    public JsonElement? RespostaCandidato { get; set; }
    public List<AlternativaRespostaDTO> Alternativas { get; set; } = new();
}

public class QuestionarioAgrupadoDTOPS
{
    public ClassificacaoQuestaoEnum Classificacao { get; set; }
    public string ClassificacaoLabel { get; set; } = string.Empty;
    public int TotalRespondidas { get; set; }
    public List<RespostaCandidatoItemDTO> Respostas { get; set; } = new();
}

public class RespostasCandidatoProcessoDTOPS
{
    public int ProcessoSeletivoId { get; set; }
    public string TituloProcesso { get; set; } = string.Empty;
    public int VagaId { get; set; }
    public string TituloVaga { get; set; } = string.Empty;
    public int CandidatoId { get; set; }
    public string NomeCandidato { get; set; } = string.Empty;
    public int TotalRespondidas { get; set; }
    public List<string> ClassificacoesRespondidas { get; set; } = new();
    public List<QuestionarioAgrupadoDTO> Grupos { get; set; } = new();
}