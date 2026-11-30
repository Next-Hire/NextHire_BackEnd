using System.ComponentModel.DataAnnotations;
using NextHire_API.DTOs.EmpresaDTOs;

namespace NextHire_API.DTOs.SetorOcupacaoDTOs
{
    public class CriarSetorOcupacaoDTO
    {
        [Required(ErrorMessage = "O nome do setor é obrigatório.")]
        public string nomeSetor { get; set; } = string.Empty;

        public int areaId { get; set; }

        public int empresaId { get; set; }

        public List<int>? gestoresIds { get; set; }
    }

    public class LerSetorOcupacaoDTO
    {
        public int? setorOcupacaoId { get; set; }
        [Required(ErrorMessage = "Nome do setor é obrigatório")]
        public string nomeSetor { get; set; } = string.Empty;


        public int? areaId { get; set; }
        [Required(ErrorMessage = "Nome da área é obrigatório")]
        public string nomeArea { get; set; } = string.Empty;

        public int? empresaId { get; set; }
        [Required(ErrorMessage = "Nome da empresa é obrigatório")]
        public string nomeEmpresa { get; set; } = string.Empty;

        public List<int> gestorIds { get; set; }

        [Required(ErrorMessage = "A lista de gestores é obrigatória")]
        [MinLength(1, ErrorMessage = "Cadastre ao menos um gestor para este setor")]
        public List<string> nomeGestor { get; set; } = new List<string> { string.Empty };
    }

    public class LerSetorOcupacaoDTO2
    {
        public int? setorOcupacaoId { get; set; }
        [Required(ErrorMessage = "Nome do setor é obrigatório")]
        public string nomeSetor { get; set; } = string.Empty;

        public LerEmpresaDTO Empresa { get; set; } = null!;
        public AreaSetorOcupacaoDTO Area { get; set; } = null!;
        public List<GestorSetorOcupacaoDTO> Gestores { get; set; } = new(); // lista vazia btw
    }

    public class AtualizarSetorOcupacaoDTO
    {

        [Required(ErrorMessage = "Nome do setor é obrigatório")]
        public string nomeSetor { get; set; } = string.Empty;

        public int? areaId { get; set; }

        public List<int> gestorIds { get; set; }

    }


    public class AreaSetorOcupacaoDTO
    {
        public int area_ocupacao_id { get; set; }
        public string nome { get; set; } = null!;
        public bool status { get; set; }
    }

    public class GestorSetorOcupacaoDTO
    {
        public int? usuarioId { get; set; }
        public string nome { get; set; }
    }




}
