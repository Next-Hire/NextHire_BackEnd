using NextHire_API.Applications.Convertions;
using NextHire_API.Applications.Convertions.DomainToDto;
using NextHire_API.Domains;
using NextHire_API.DTOs.CandidatoVagaDTO;
using NextHire_API.DTOs.VagaDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;
using NextHireAPI.Domains;
using NextHire_API.Applications.Email;
using System.Runtime.CompilerServices;

namespace NextHire_API.Applications.Services
{
    public class CurriculoVagaService
    {
        private readonly ICurriculoVagaRepository _repository;
        private readonly NotificationService _notifications;
        //adicionando ProcessoSeletivo ao cadastrar na vaga

        private readonly IProcessoSeletivoCandidatoRepository _candidatoRepository; 
        private readonly IProcessoSeletivoRepository _processoSeletivoRepository;
        private readonly ICurriculoCandidatoRepository _curriculoRepository;
        private readonly IVagaRepository _vagaRepository;

        public CurriculoVagaService(ICurriculoVagaRepository repository, NotificationService notifications, IProcessoSeletivoCandidatoRepository candidatoRepository, IProcessoSeletivoRepository processoSeletivoRepository,
            ICurriculoCandidatoRepository curriculoRepository,
            IVagaRepository vagaRepository)
        {
            _repository = repository;
            _notifications = notifications;
            _candidatoRepository = candidatoRepository;
            _processoSeletivoRepository = processoSeletivoRepository;
            _curriculoRepository = curriculoRepository;
            _vagaRepository = vagaRepository;
        }

        public async Task<List<ListarCurriculoVagaDto>> ListarTodasAsCandidaturasPorEmpresaId(int empresaId)
        {
            List<CurriculoVaga> candidaturas = await _repository.ListarTodasAsCandidaturasPorEmpresaId(empresaId);
            if (candidaturas == null || candidaturas.Count == 0)
                return new List<ListarCurriculoVagaDto>();

            return candidaturas.Select(c => CurriculoVagaToDTO.CurriculoVagaToDto(c)).ToList();
        }

        public async Task<List<ListarCurriculoVagaDto>> ListarCandidatosPorVagaId(int vagaId)
        {
            List<CurriculoVaga> candidaturas = await _repository.ListarCandidatosPorVagaId(vagaId);
            if (candidaturas == null || candidaturas.Count == 0)
                return new List<ListarCurriculoVagaDto>();

            return candidaturas.Select(c => CurriculoVagaToDTO.CurriculoVagaToDto(c)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarVagaPorCandidatoId(int candidatoId)
        {
            List<Vaga> vagas = await _repository.ListarVagasPorCandidatoId(candidatoId);
            if (vagas == null || vagas.Count == 0)
                return new List<ListarVagaDto>();

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        // public async Task EfetuarCandidatura(int curriculoId, int vagaId)
        // {
        //     if (curriculoId <= 0)
        //         throw new DomainException("Selecione um curriculo para prosseguir");
        //
        //     if (vagaId <= 0)
        //         throw new DomainException("Vaga não encontrada");
        //     bool curriculoExiste = await _repository.curriculoExiste(curriculoId);
        //     if (!curriculoExiste)
        //         throw new DomainException(
        //             "Curriculo não encontrado. Cadastre seu curriculo para efetuar a sua candidatura");
        //     //TODO Validar possiveis nulos para a query
        //     await _repository.CadastrarCurriculoVaga(curriculoId, vagaId);
        //
        //     try { await _notifications.CandidaturaRecebida(curriculoId, vagaId); }
        //     catch (Exception) { }
        // }
        
        // public async Task EfetuarCandidatura(int curriculoId, int vagaId)
        // {
        //     if (curriculoId <= 0)
        //         throw new DomainException("Selecione um curriculo para prosseguir");
        //
        //     if (vagaId <= 0)
        //         throw new DomainException("Vaga não encontrada");
        //
        //     // Busca o currículo para obter o CandidatoId (ajuste o nome da propriedade se for UsuarioId)
        //     var curriculo = await _curriculoRepository.BuscarCurriculoPorId(curriculoId)
        //                     ?? throw new DomainException("Curriculo não encontrado. Cadastre seu curriculo para efetuar a sua candidatura");
        //
        //     await _repository.CadastrarCurriculoVaga(curriculoId, vagaId);
        //
        //     // --- ENCAIXE DO PROCESSO SELETIVO ---
        //     var processo = await _processoSeletivoRepository.BuscarProcessoSeletivoPorId(vagaId);
        //
        //     if (processo == null)
        //     {
        //         var vaga = await _vagaRepository.BuscarPorId(vagaId)
        //                    ?? throw new DomainException("Vaga não encontrada.");
        //
        //         processo = await _processoSeletivoRepository.AdicionarProcessoSeletivo(new ProcessoSeletivo
        //         {
        //             VagaId = vagaId,
        //             TituloProcesso = $"Processo Seletivo - {vaga.Titulo}",
        //             DataAbertura = DateOnly.FromDateTime(DateTime.UtcNow),
        //             StatusProcessoSeletivo = true
        //         });
        //     }
        //
        //     var jaVinculado = await _candidatoRepository.BuscarPorId(curriculo.CandidatoId, processo.ProcessoSeletivoId);
        //
        //     if (jaVinculado == null)
        //     {
        //         await _candidatoRepository.AdicionarCandidatoProcesso(new CandidatoProcessoSeletivo
        //         {
        //             CandidatoId = curriculo.CandidatoId,
        //             ProcessoSeletivoId = processo.ProcessoSeletivoId,
        //             StatusRelacao = StatusRelacaoEnum.Considera
        //         });
        //     }
        //     // ------------------------------------
        //
        //     try { await _notifications.CandidaturaRecebida(curriculoId, vagaId); }
        //     catch (Exception) { }
        // }
        
        public async Task EfetuarCandidatura(int curriculoId, int vagaId)
    {
        if (curriculoId <= 0)
            throw new DomainException("Selecione um curriculo para prosseguir");

        if (vagaId <= 0)
            throw new DomainException("Vaga não encontrada");

        var curriculo = await _curriculoRepository.BuscarCurriculoPorId(curriculoId)
            ?? throw new DomainException("Curriculo não encontrado. Cadastre seu curriculo para efetuar a sua candidatura");

        var vaga = await _vagaRepository.BuscarPorId(vagaId)
            ?? throw new DomainException("Vaga não encontrada.");

        bool jaEmCurriculoVaga = false;
        try
        {
            var inscritosVaga = await _repository.ListarCandidatosPorVagaId(vagaId);
            jaEmCurriculoVaga = inscritosVaga.Any(c => c.CurriculoId == curriculoId);
        }
        catch (DomainException)
        {
            jaEmCurriculoVaga = false;
        }

        if (!jaEmCurriculoVaga)
        {
            await _repository.CadastrarCurriculoVaga(curriculoId, vagaId);
        }
        // 2. Busca ou cria o Processo Seletivo da vaga
        var processo = await _processoSeletivoRepository.BuscarPorVagaId(vagaId);

        if (processo == null)
        {
            await _processoSeletivoRepository.AdicionarProcessoSeletivo(new ProcessoSeletivo
            {
                VagaId = vagaId,
                TituloProcesso = $"Processo Seletivo - {vaga.Titulo}",
                DataAbertura = DateOnly.FromDateTime(DateTime.UtcNow),
                StatusProcessoSeletivo = true
            });

            // Rebusca pelo VagaId para garantir o ProcessoSeletivoId gerado pelo banco
            processo = await _processoSeletivoRepository.BuscarPorVagaId(vagaId)
                ?? throw new DomainException("Não foi possível criar o processo seletivo da vaga.");
        }

        // 3. Vincula ao processo seletivo (recuperando inscrições que ficaram pela metade)
        var vinculoExistente = await _candidatoRepository.BuscarPorId(curriculo.CandidatoId, processo.ProcessoSeletivoId);

        if (vinculoExistente != null)
            throw new DomainException("Você já está candidatado a esta vaga.");

        await _candidatoRepository.AdicionarCandidatoProcesso(new CandidatoProcessoSeletivo
        {
            CandidatoId = curriculo.CandidatoId,
            ProcessoSeletivoId = processo.ProcessoSeletivoId,
            StatusRelacao = StatusRelacaoEnum.Considera
        });

        try { await _notifications.CandidaturaRecebida(curriculoId, vagaId); }
        catch (Exception) { }
    }

        public async Task CancelarCandidatura(int curriculoId, int vagaId)
        {
            if (curriculoId <= 0)
                throw new DomainException("Selecione um curriculo para prosseguir");

            if (vagaId <= 0)
                throw new DomainException("Vaga não encontrada");

            try { await _notifications.CandidaturaCancelada(curriculoId, vagaId); }
            catch (Exception) { }

            await _repository.Remover(curriculoId, vagaId);
        }
    }
}
