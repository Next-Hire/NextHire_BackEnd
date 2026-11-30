using NextHire_API.Domains;
using NextHire_API.DTOs.EmpresaDTOs;
using NextHire_API.DTOs.SetorOcupacaoDTOs;

namespace NextHire_API.Applications.Convertions.DomainToConversion
{
    public class SetorOcupacaoConvertion
    {
        public static CriarSetorOcupacaoDTO CriarSetorOcupacao(SetorOcupacao setorOcup) 
        {
            return new CriarSetorOcupacaoDTO
            {
                nomeSetor = setorOcup.Nome,
                areaId = setorOcup.AreaOcupacaoId,
                empresaId = setorOcup.EmpresaId,
                gestoresIds = setorOcup.Gestor.Select(g => g.UsuarioId).ToList()
            };
        }

        public static LerSetorOcupacaoDTO listarSetoresOcupacoes(SetorOcupacao setorOcup)
        {
            return new LerSetorOcupacaoDTO
            {
                nomeSetor = setorOcup.Nome,
                areaId = setorOcup.AreaOcupacaoId,
                nomeArea = setorOcup.AreaOcupacao.Nome ?? string.Empty,
                empresaId = setorOcup.EmpresaId,
                nomeEmpresa = setorOcup.Empresa.Nome ?? string.Empty,
                gestorIds = setorOcup.Gestor?.Select(varAux => varAux.UsuarioId).ToList() ?? new List<int>(),
                nomeGestor = setorOcup.Gestor?.Select(varAux => varAux.Nome).ToList() // Listando a colecao dos usuarios
            };
        }


        public static LerSetorOcupacaoDTO2 lerSetoresOcupacoes(SetorOcupacao setorOcup)
        {
            return new LerSetorOcupacaoDTO2
            {
                setorOcupacaoId = setorOcup.SetorOcupacaoId,
                nomeSetor = setorOcup.Nome,
                Empresa = new LerEmpresaDTO
                {
                    EmpresaId = setorOcup.EmpresaId,
                    nome = setorOcup.Empresa.Nome,
                    statusEmpresa = setorOcup.Empresa.StatusEmpresa ?? true
                    
                },
                
                Area = new AreaSetorOcupacaoDTO()
                {
                    area_ocupacao_id = setorOcup.AreaOcupacaoId,
                    nome = setorOcup.AreaOcupacao.Nome,
                    status = true
                    
                },
                
                Gestores = setorOcup.Gestor?.Select(varAux => new GestorSetorOcupacaoDTO
                {
                    usuarioId = varAux.UsuarioId,
                    nome = varAux.Nome
                }).ToList() ?? new List<GestorSetorOcupacaoDTO>()
            };
        }
        
        
        public static AtualizarSetorOcupacaoDTO AtualizarSetorOcupacao(SetorOcupacao setorOcup)
        {
            return new AtualizarSetorOcupacaoDTO
            {
                nomeSetor = setorOcup.Nome,
                areaId = setorOcup.AreaOcupacaoId,    
                gestorIds = setorOcup.Gestor.Select(varAux => varAux.UsuarioId).ToList(),
            };
        }

    }
}
