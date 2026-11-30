using System.ComponentModel.DataAnnotations;

namespace NextHire_API.DTOs.EntrevistaDTO
{
    public class CriarEntrevistaDTO
    {
        [Required(ErrorMessage = "O título da entrevista é obrigatório.")]
        public string tituloEntrevista { get; set; } = string.Empty;

        [Required(ErrorMessage = "A data/hora de início é obrigatória.")]
        public DateTime dataInicio { get; set; }

        [Required(ErrorMessage = "A data/hora de encerramento é obrigatória.")]
        public DateTime dataEncerra { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "O processo seletivo é obrigatório.")]
        public int ProcessoSeletivoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "O tipo de entrevista é obrigatório.")]
        public int TipoEntrevistaId { get; set; }

        public string? linkEntrevista { get; set; }

        public List<int> CandidatosIds { get; set; } = new List<int>();
        public string nomeCandidato { get; set; } = string.Empty;
    }

    public class CriarEntrevistaViaVagaDTO
    {
        [Required(ErrorMessage = "O título da entrevista é obrigatório.")]
        public string tituloEntrevista { get; set; } = string.Empty;

        [Required(ErrorMessage = "A data/hora de início é obrigatória.")]
        public DateTime dataInicio { get; set; }

        [Required(ErrorMessage = "A data/hora de encerramento é obrigatória.")]
        public DateTime dataEncerra { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "O processo seletivo é obrigatório.")]
        public int ProcessoSeletivoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "O tipo de entrevista é obrigatório.")]
        public int TipoEntrevistaId { get; set; }

        public string? linkEntrevista { get; set; }

        public List<int> CandidatosIds { get; set; } = new List<int>();
        public string nomeCandidato { get; set; } = string.Empty;
    }

    public class CriarLinkEntrevistaDTO
    {
        [Required(ErrorMessage = "O título da entrevista é obrigatório.")]
        public string titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "A data/hora de início é obrigatória.")]
        public DateTime inicio { get; set; }

        [Required(ErrorMessage = "A data/hora de encerramento é obrigatória.")]
        public DateTime fim { get; set; }
    }
}
