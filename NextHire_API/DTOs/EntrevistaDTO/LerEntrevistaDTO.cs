namespace NextHire_API.DTOs.EntrevistaDTO
{
    public class LerEntrevistaDTO
    {
        public int entrevistaId { get; set; }


        public string tituloEntrevista { get; set; } = string.Empty!;

        public DateTime? dataInicio { get; set; }

        public DateTime? dataEncerra { get; set; }

        public bool? statusEntrevista { get; set; }

        public int ProcessoSeletivoId { get; set; }

        public List<CandidatoDTO> ListaCandidatos { get; set; } = new List<CandidatoDTO>();
        
        public int tipoEntrevistaId { get; set; }
        public string nomeTipoEntrevista { get; set; }
        public string? linkEntrevista { get; set; }
        public bool? isOnce { get; set; }

        public List<ComentarioDTO> listaComentarios { get; set; } = new List<ComentarioDTO>();
        public List<GestorDTO> listaGestores { get; set; } = new List<GestorDTO>();
        public List<AnalistaRHDTO> listaAnalistas { get; set; } = new List<AnalistaRHDTO>();

    }

    public class LerEntrevistaDTO_Resumida 
    {
        public int entrevistaId { get; set; }


        public string tituloEntrevista { get; set; } = string.Empty!;

        public DateTime? dataInicio { get; set; }

        public DateTime? dataEncerra { get; set; }
        
        public bool? statusEntrevista { get; set; }

        

        public int ProcessoSeletivoId { get; set; }

        public List<CandidatoDTO_Resumido> ListaCandidatos { get; set; } = new List<CandidatoDTO_Resumido>();

        public int tipoEntrevistaId { get; set; }
        public string nomeTipoEntrevista { get; set; }
        public string? linkEntrevista { get; set; }
        public bool? isOnce { get; set; }

        public GestorDTO entrevistador { get; set; } = new GestorDTO();
        public AnalistaRHDTO analista { get; set; } = new AnalistaRHDTO();
    }

    public class LerEntrevistaDTO_Resumida3
    {
        public int entrevistaId { get; set; }


        public string tituloEntrevista { get; set; } = string.Empty!;

        public DateTime? dataInicio { get; set; }

        public DateTime? dataEncerra { get; set; }

        public bool? statusEntrevista { get; set; }


        public string nomeProcesso { get; set; } = string.Empty;
        public int ProcessoSeletivoId { get; set; }

        public List<CandidatoDTO_Resumido> ListaCandidatos { get; set; } = new List<CandidatoDTO_Resumido>();

        public int tipoEntrevistaId { get; set; }
        public string nomeTipoEntrevista { get; set; }
        public string? linkEntrevista { get; set; }
        public bool? isOnce { get; set; }

        public GestorDTO entrevistador { get; set; } = new GestorDTO();
        public AnalistaRHDTO analista { get; set; } = new AnalistaRHDTO();
    }
    public class CandidatoDTO
    {
        public int candidatoId { get; set; }
        public string nomeCandidato { get; set; } = string.Empty!;
        public string email { get; set; } = string.Empty!;
        public string telefone { get; set; } = string.Empty!;
        public int idade { get; set; }

        public string localizacao { get; set; } = string.Empty!;
        public string descricao { get; set; }   = string.Empty!;

        public List<string> contatos { get; set; } = new List<string>();

    }

    public class CandidatoDTO_Resumido
    {
        public int candidatoId { get; set; }
        public string nomeCandidato { get; set; } = string.Empty!;
        public string email { get; set; } = string.Empty!;
    }


    public class GestorDTO
    {
        public int gestorId { get; set; }
        public string? nomeGestor { get; set; } = string.Empty;
        
        
    }

    public class AnalistaRHDTO
    {
        public int analistaId { get; set; }
        public string nomeAnalistaRh { get; set; }
        
    }

    public class ComentarioDTO
    {
        public int entrevistaId { get; set; }
        
        public int comentarioId { get; set; } 
        // public int candidatoId { get; set; }
        
        public string nomeGestor { get; set; }
        public DateTime? dataComentario { get; set; }
        
        public string? conteudoComentario { get; set; } = string.Empty;
    }
}
