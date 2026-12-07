using System.Text.Json.Serialization;

namespace NextHire_API.DTOs.CurriculoAWS
{
    public class CurriculoDTO
    {
        public string ArquivoKey { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string ResumoProfissional { get; set; } = string.Empty;
        public List<string> Habilidades { get; set; } = new();
        public List<EscolaridadeDTO> Escolaridade { get; set; } = new();
        public List<ExperienciaDTO> Experiencias { get; set; } = new();

        [JsonPropertyName("certificacoes")]
        public List<CertificacoesDTO> Certicacoes { get; set; } = new();

        [JsonPropertyName("cursosExtras")]
        public List<CursoDTO> Cursos { get; set; } = new();

        public List<IdiomaCurriculoDTO> Idiomas { get; set; } = new();
        public List<ContatoCurriculoDTO> Contatos { get; set; } = new();
    }

    public class CertificacoesDTO
    {
        public string nomeCertificacao { get; set; } = string.Empty;
        public string nomeEntidade { get; set; } = string.Empty;
        public string dataTirada { get; set; } = string.Empty;
        public string dataExpira { get; set; } = string.Empty;
        public string descricaoCertificacao { get; set; } = string.Empty;
    }

    public class IdiomaCurriculoDTO
    {
        public string idioma { get; set; } = string.Empty;
        public string nivel { get; set; } = string.Empty;
    }

    public class ContatoCurriculoDTO
    {
        public string tipo { get; set; } = string.Empty;
        public string valor { get; set; } = string.Empty;
    }
}