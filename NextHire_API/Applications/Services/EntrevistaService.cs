using NextHire_API.Applications.Convertions.DomainToDto;
using NextHire_API.Applications.S3;
using NextHire_API.Domains;
using NextHire_API.DTOs.EntrevistaDTO;
using NextHire_API.DTOs.TipoEntrevistaDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;
using NextHireAPI.Interfaces;
using NextHire_API.Applications.Email;

namespace NextHire_API.Applications.Services;

public class EntrevistaService
{
    private readonly IEntrevistaRepository _rep;
    // private readonly IProcessoSeletivoRepository _ProcessoRep;
    private readonly IUsuarioRepository _usuarioRep;
    private readonly NotificationService _notifications;

    //private readonly IGoogleCalendarRepository _googleRep;
    private readonly ITipoEntrevistaRepository _tipoRep;
    public EntrevistaService(IEntrevistaRepository rep, IUsuarioRepository usuarioRep, ITipoEntrevistaRepository tipoRep, NotificationService notifications)//, IGoogleCalendarRepository googleRep)
    {
        _rep = rep;
        // _ProcessoRep = ProcessoRep;
        _usuarioRep = usuarioRep;
        _notifications = notifications;
        //_googleRep = googleRep;
        _tipoRep = tipoRep;
    }


    public async Task<List<LerEntrevistaDTO>> Listar()
    {
        List<Entrevista> e = await _rep.Listar();
        if (e == null)
            throw new DomainException("Nenhuma entrevista encontrada");

        return e.Select(varAux => EntrevistaToDTO.LerDTO(varAux)).ToList();

    }

    //public async Task<string> GerarLink(string titulo, DateTime inicio, DateTime fim)
    //{
    //    if (fim <= inicio)
    //        throw new DomainException("A data/hora de encerramento deve ser posterior à de início.");

    //    return await _googleRep.gerarURL(titulo, inicio, fim);

    //}

    public async Task<List<LerEntrevistaDTO>> BuscarPorTipoEntrevista(string nome)
    {
        TipoEntrevista entrQuery = await _tipoRep.BuscarPorTipo(nome);
        if (entrQuery == null)
            throw new DomainException("Tipo entrevista não encontrado");

        List<Entrevista> lerEntrQuery = await _rep.ListarPorTipo(nome);

        return lerEntrQuery.Select(varAux => EntrevistaToDTO.LerDTO(varAux)).ToList();
    }

    // public async Task<List<LerEntrevistaDTO>> ListarPorTipoEntrevista(string nome)
    // {
    //
    // }

    /*
     $ adicionar em dto vaga => cargo
bash: adicionar: command not found

54930515831@D08S30-1362969 MINGW64 ~/Desktop/teste/NextHire_BackEnd/NextHire_API (fix/develop/context)
$ adicionar em dto tipo entrevista id em entrevista
bash: adicionar: command not found

54930515831@D08S30-1362969 MINGW64 ~/Desktop/teste/NextHire_BackEnd/NextHire_API (fix/develop/context)
$ adicionar em dto is_oauth em usuario dto
bash: adicionar: command not found

54930515831@D08S30-1362969 MINGW64 ~/Desktop/teste/NextHire_BackEnd/NextHire_API (fix/develop/context)
$ wqwq\d






     */

    public async Task<List<LerEntrevistaDTO>> EntrevistasHoje()
    {
        DateTime hoje = DateTime.Today;


        List<Entrevista> e = await _rep.EntrevistasHoje(hoje);

        return e.Select(varAux => EntrevistaToDTO.LerDTO(varAux)).ToList();
    }


    public async Task<List<LerEntrevistaDTO>> BuscarPorCandidato(int candidatoId)
    {
        if (candidatoId <= 0)
            throw new DomainException("ID do candidato inválido.");

        List<Entrevista> entrevistas = await _rep.BuscarPorCandidato(candidatoId);

        return entrevistas.Select(e => EntrevistaToDTO.LerDTO(e)).ToList();
    }

    public async Task<LerEntrevistaDTO> BuscarPorId(int id)
    {
        if (id <= 0)
            throw new DomainException("ID da entrevista inválido.");

        Entrevista? entrevista = await _rep.BuscarPorId(id);
        if (entrevista == null)
            throw new DomainException("Entrevista não encontrada.");

        return EntrevistaToDTO.LerDTO(entrevista);
    }

    public async Task<LerEntrevistaDTO> AdicionarEntrevista(CriarEntrevistaDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.tituloEntrevista))
            throw new DomainException("O título da entrevista é obrigatório.");

        if (dto.dataEncerra <= dto.dataInicio)
            throw new DomainException("A data/hora de encerramento deve ser posterior à data/hora de início.");

        if (dto.ProcessoSeletivoId <= 0)
            throw new DomainException("Processo seletivo inválido.");

        if (dto.TipoEntrevistaId <= 0)
            throw new DomainException("Tipo de entrevista inválido.");

        List<Usuario> candidatosQuery = await _usuarioRep.ListarCandidatos();
        List<int> candidatosQueryIds = candidatosQuery.Select(c => c.UsuarioId).ToList();

        List<int> idsUnicos = dto.CandidatosIds?.Distinct().ToList() ?? new List<int>();

        bool existemIdsInvalidos = idsUnicos.Except(candidatosQueryIds).Any();
        if (existemIdsInvalidos)
            throw new DomainException("Um ou mais candidatos informados não foram encontrados.");

        DateTime inicio = DateTime.SpecifyKind(dto.dataInicio, DateTimeKind.Unspecified);
        DateTime fim = DateTime.SpecifyKind(dto.dataEncerra, DateTimeKind.Unspecified);

        Entrevista novaEntrevista = new Entrevista
        {
            NomeEntrevista = dto.tituloEntrevista.Trim(),
            HorarioInicio = inicio,
            HorarioFim = fim,
            ProcessoSeletivoId = dto.ProcessoSeletivoId,
            TipoEntrevistaId = dto.TipoEntrevistaId,
            EntrevistaLink = string.IsNullOrWhiteSpace(dto.linkEntrevista) ? null : dto.linkEntrevista.Trim(),
            IsOnlyOne = idsUnicos.Count <= 1,
            StatusEntrevista = true
        };

        Entrevista entrevistaSalva = await _rep.AdicionarEntrevista(novaEntrevista, idsUnicos);

        try { await _notifications.EntrevistaConfirmada(entrevistaSalva.EntrevistaId); }
        catch (Exception) { }

        return EntrevistaToDTO.LerDTO(entrevistaSalva);
    }
    
    public async Task<LerEntrevistaDTO> AtualizarCandidatoNaEntrevista(int entrevistaId, int candidatoId)
    {
        if (entrevistaId <= 0 || candidatoId <= 0)
            throw new DomainException("IDs de entrevista e candidato devem ser válidos.");

        Entrevista? entrevistaAtualizada = await _rep.AtualizarCandidatoNaEntrevista(entrevistaId, candidatoId);
        if (entrevistaAtualizada == null)
            throw new DomainException("Entrevista ou candidato não encontrado.");

        return EntrevistaToDTO.LerDTO(entrevistaAtualizada);
    }

    public async Task<LerEntrevistaDTO> AtualizarDataDaEntrevista(int entrevistaId, DateTime? dataInicio, DateTime? dataFinal, string linkEntrevista)
    {
        if (entrevistaId <= 0)
            throw new DomainException("ID da entrevista inválido.");

        if (!dataInicio.HasValue && !dataFinal.HasValue)
            throw new DomainException("Informe ao menos a data de início ou a data final.");

        Entrevista entrevistaExistente = await _rep.BuscarPorId(entrevistaId)
                                         ?? throw new DomainException("Entrevista não encontrada.");

        // normalizacao de Datas
        DateTime? inicio = dataInicio.HasValue
            ? DateTime.SpecifyKind(dataInicio.Value, DateTimeKind.Unspecified)
            : null;

        DateTime? fim = dataFinal.HasValue
            ? DateTime.SpecifyKind(dataFinal.Value, DateTimeKind.Unspecified)
            : null;


        // validacao dos horarios
        DateTime inicioEfetivo = inicio ?? (DateTime)entrevistaExistente.HorarioInicio;
        DateTime fimEfetivo = fim ?? entrevistaExistente.HorarioFim;

        if (fimEfetivo <= inicioEfetivo)
            throw new DomainException("A data/hora final deve ser maior que a data/hora inicial.");


        Entrevista? entrevistaAtualizada = await _rep.AtualizarDataDaEntrevista(entrevistaId, inicio, fim);
        if (entrevistaAtualizada == null)
            throw new DomainException("Não foi possível atualizar as datas da entrevista.");

        try { await _notifications.EntrevistaConfirmada(entrevistaId); }
        catch (Exception) { }

        return EntrevistaToDTO.LerDTO(entrevistaAtualizada);
    }

    public async Task<LerEntrevistaDTO> RemoverEntrevista(int id)
    {
        if (id <= 0)
            throw new DomainException("ID da entrevista inválido.");

        Entrevista? entrevistaRemovida = await _rep.RemoverEntrevista(id);
        if (entrevistaRemovida == null)
            throw new DomainException("Entrevista não encontrada.");

        return EntrevistaToDTO.LerDTO(entrevistaRemovida);
    }

    public async Task<List<LerEntrevistaDTO>> ListarPorStatus(bool status)
    {
        List<Entrevista> entrevistas = await _rep.ListarPorStatus(status);

        return entrevistas
            .Select(e => EntrevistaToDTO.LerDTO(e))
            .ToList();
    }

}