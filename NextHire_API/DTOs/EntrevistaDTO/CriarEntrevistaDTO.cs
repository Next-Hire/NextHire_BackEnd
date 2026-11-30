using System.ComponentModel.DataAnnotations;

namespace NextHire_API.DTOs.EntrevistaDTO
{
    public class CriarEntrevistaDTO
    {
        [Required(ErrorMessage = "O título da entrevista é obrigatório.")]
        public string tituloEntrevista { get; set; } = string.Empty;

        [Required(ErrorMessage = "A data/hora de início é obrigatória.")]
        /// <summary>Início da entrevista (ISO 8601).</summary>
        /// <example>2026-12-02T14:00:00Z</example>
        public DateTime dataInicio { get; set; }

        [Required(ErrorMessage = "A data/hora de encerramento é obrigatória.")]
        /// <summary>Fim da entrevista (ISO 8601).</summary>
        /// <example>2026-12-02T15:00:00Z</example>
        public DateTime dataEncerra { get; set; }

        [Required(ErrorMessage = "O processo seletivo é obrigatório.")]
        public int ProcessoSeletivoId { get; set; }

        [Required(ErrorMessage = "O tipo de entrevista é obrigatório.")]
        public int TipoEntrevistaId { get; set; }

        public string? linkEntrevista { get; set; }

        public List<int> CandidatosIds { get; set; } = new List<int>();
    }
}
