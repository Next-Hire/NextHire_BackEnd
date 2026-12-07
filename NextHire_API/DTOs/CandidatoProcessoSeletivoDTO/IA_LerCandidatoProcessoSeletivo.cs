using NextHire_API.Domains;

namespace NextHire_API.DTOs.CandidatoProcessoSeletivoDTO;

public class IA_LerCandidatoProcessoSeletivo
{
    
}


public class PainelProcessoSeletivoDTO
{
    public int processoSeletivoId { get; set; }
    public int vagaId { get; set; }
    public string tituloProcesso { get; set; } = string.Empty;
    public string area { get; set; } = string.Empty;
    public int totalCandidatos { get; set; }
    public List<ItemCandidatoPainelDTO> candidatos { get; set; } = new();
}

public class ItemCandidatoPainelDTO
{
    public int candidatoId { get; set; }
    public string nome { get; set; } = string.Empty;
    public string email { get; set; } = string.Empty;
    public StatusRelacaoEnum statusRelacao { get; set; }
    public string progresso { get; set; } = string.Empty;

    // Percentuais (0 a 100) das questões objetivas por classificação
    public int? softSkills { get; set; }
    public int? hardSkills { get; set; }
    public int? situacao { get; set; }

    // Nota geral do Next Agent: 0..100 no banco e 0.0..10.0 formatada para exibição
    public int? notaGeralPercentual { get; set; }
    public double? notaGeral { get; set; }

    // Pareceres do Next Agent para o botão de comentário/modal
    public bool possuiAvaliacaoAgente { get; set; }
    public string? comentarioRespostas { get; set; }
    public string? comentarioCurriculo { get; set; }
}




// V2 abaixo

public class PainelProcessoSeletivoDTO2
{
    public int processoSeletivoId { get; set; }
    public int vagaId { get; set; }
    public string tituloProcesso { get; set; } = string.Empty;
    public string area { get; set; } = string.Empty;
    public int totalCandidatos { get; set; }
    public List<ItemCandidatoPainelDTO2> candidatos { get; set; } = new();
}

public class ItemCandidatoPainelDTO2
{
    public int candidatoId { get; set; }
    public string nome { get; set; } = string.Empty;
    public string email { get; set; } = string.Empty;
    public StatusRelacaoEnum statusRelacao { get; set; }
    public string progresso { get; set; } = string.Empty;
    public int? softSkills { get; set; }
    public int? hardSkills { get; set; }
    public int? situacao { get; set; }
    public int? notaGeralPercentual { get; set; }
    public double? notaGeral { get; set; }
    public bool possuiAvaliacaoAgente { get; set; }
    public string? comentarioRespostas { get; set; }
    public string? comentarioCurriculo { get; set; }
    public int totalAnotacoes { get; set; }
    public List<AnotacaoPainelDTO2> anotacoes { get; set; } = new();
}

public class AnotacaoPainelDTO2
{
    public int anotacaoId { get; set; }
    public int gestorId { get; set; }
    public string nomeGestor { get; set; } = string.Empty;
    public string conteudo { get; set; } = string.Empty;
}