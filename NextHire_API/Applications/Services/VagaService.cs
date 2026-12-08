using NextHire_API.Applications.Convertions;
using NextHire_API.Applications.Services;
using NextHire_API.Domains;
using NextHire_API.DTOs.VagaDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHireAPI.Applications.Services
{
    public class VagaService
    {
        private readonly IVagaRepository _repository;
        private readonly HabilidadesService _habilidadesService;

        public VagaService(IVagaRepository repository, HabilidadesService habilidadesService)
        {
            _repository = repository;
            _habilidadesService = habilidadesService;
        }

        public async Task<List<ListarVagaDto>> Listar()
        {
            List<Vaga> vagas = await _repository.Listar();

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorEmpresaId(int empresaId)
        {
            if (empresaId <= 0)
                throw new DomainException("Informe um ID de empresa válido.");

            List<Vaga> vagas = await _repository.ListarPorEmpresaId(empresaId);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este ID de empresa.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }
        public async Task<List<ListarVagaDto>> ListarPorSetorId(int setorId)
        {
            if (setorId <= 0)
                throw new DomainException("Informe um ID de setor válido.");

            List<Vaga> vagas = await _repository.ListarPorSetorId(setorId);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este ID de setor.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorTitulo(string titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo))
                throw new DomainException("Informe um título válido.");

            List<Vaga> vagas = await _repository.ListarPorTitulo(titulo);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este título.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorStatus(bool status)
        {
            List<Vaga> vagas = await _repository.ListarPorStatus(status);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este status.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<ListarVagaDto> BuscarPorId(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            return VagaToDTO.VagaToDto(await _repository.BuscarPorId(vagaId)
                ?? throw new DomainException("Vaga não encontrada."));
        }

        public async Task Adicionar(AdicionarVagaDto vaga)
        {
            if (vaga == null)
                throw new DomainException("Informe os dados da vaga.");

            if (string.IsNullOrWhiteSpace(vaga.Titulo))
                throw new DomainException("O título da vaga é obrigatório.");

            if (string.IsNullOrWhiteSpace(vaga.Descricao))
                throw new DomainException("A descrição da vaga é obrigatória.");

            if (vaga.EmpresaId <= 0)
                throw new DomainException("Informe uma empresa válida.");

            if (string.IsNullOrWhiteSpace(vaga.LocalEndereco))
                throw new DomainException("Informe o local/endereço da vaga.");

            if (vaga.Remuneracao <= 0)
                throw new DomainException("Informe a remuneração da vaga (valor maior que zero).");

            //? valida o nível de prioridade e o tipo da vaga (lançam DomainException se forem inválidos)
            VagaToDTO.ConverterNivelPrioridade(vaga.NivelPrioridade);
            VagaToDTO.ConverterTipoVaga(vaga.TipoVaga);
            VagaToDTO.ConverterRegimeContratual(vaga.RegimeContratual ?? "CLT");

            List<HabilidadeVaga> habilidades = await ResolverHabilidades(vaga.Habilidades);

            Vaga novaVaga = VagaToDTO.AdicionarVagaDtoToDomain(vaga);
            novaVaga.HabilidadeVaga = habilidades;

            await _repository.Adicionar(novaVaga);
        }

        public async Task Atualizar(int vagaId, AtualizarVagaDto vaga)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            if (vaga == null)
                throw new DomainException("Informe os dados para atualização.");

            if (vaga.Remuneracao is null or <= 0)
                throw new DomainException("Informe a remuneração da vaga (valor maior que zero).");

            if (string.IsNullOrWhiteSpace(vaga.TipoVaga))
                throw new DomainException("Informe o tipo da vaga.");

            if (string.IsNullOrWhiteSpace(vaga.NivelPrioridade))
                throw new DomainException("Informe o nível de prioridade da vaga.");

            //? valida o nível de prioridade e o tipo da vaga (lançam DomainException se forem inválidos)
            VagaToDTO.ConverterNivelPrioridade(vaga.NivelPrioridade);
            VagaToDTO.ConverterTipoVaga(vaga.TipoVaga);
            VagaToDTO.ConverterRegimeContratual(vaga.RegimeContratual ?? "CLT");

            List<HabilidadeVaga> habilidades = await ResolverHabilidades(vaga.Habilidades);

            Vaga vagaAtualizada = VagaToDTO.AtualizarVagaDtoToDomain(vaga);
            vagaAtualizada.HabilidadeVaga = habilidades;

            await _repository.Atualizar(vagaId, vagaAtualizada);
        }

        /// <summary>
        /// Resolve os códigos de competência para o catálogo local, importando do RBOSF quando necessário.
        /// </summary>
        private async Task<List<HabilidadeVaga>> ResolverHabilidades(List<HabilidadeVagaInputDto>? habilidades, CancellationToken cancellationToken = default)
        {
            if (habilidades == null || habilidades.Count == 0)
                return new List<HabilidadeVaga>();

            Dictionary<string, int> niveisPorCodigo = new(StringComparer.OrdinalIgnoreCase);

            foreach (HabilidadeVagaInputDto item in habilidades)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Codigo))
                    throw new DomainException("Informe o código de todas as competências da vaga.");

                if (item.Nivel < 1 || item.Nivel > 7)
                    throw new DomainException($"Nível inválido para a competência '{item.Codigo}'. Use um valor entre 1 e 7.");

                string codigo = item.Codigo.Trim().ToUpperInvariant();

                if (!niveisPorCodigo.TryAdd(codigo, item.Nivel))
                    throw new DomainException($"A competência '{codigo}' foi informada mais de uma vez.");
            }

            List<HabilidadeVaga> resultado = new();

            foreach ((string codigo, int nivel) in niveisPorCodigo)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Habilidade habilidade = await _habilidadesService.GarantirHabilidadeLocal(codigo, cancellationToken);

                resultado.Add(new HabilidadeVaga
                {
                    HabilidadeId = habilidade.HabilidadeId,
                    NivelHabilidade = nivel
                });
            }

            return resultado;
        }

        public async Task Remover(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            await _repository.Remover(vagaId);
        }
    }
}