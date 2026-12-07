using NextHire_API.Domains;

namespace NextHire_API.Interfaces;

public interface IProcessoSeletivoCandidatoRepository
{
    public Task<List<CandidatoProcessoSeletivo>> Listar();

    public Task<List<CandidatoProcessoSeletivo>> ListarAprovados(int processoId);
    public Task<CandidatoProcessoSeletivo> BuscarPorId(int id, int processoSeletivoId);
    public Task<CandidatoProcessoSeletivo> BuscarPorCandidatoId(int id);
    public Task<CandidatoProcessoSeletivo> BuscarPorProcessoSeletivoId(int id);
    public Task<List<CandidatoProcessoSeletivo>> ListarCandidatosDoProcesso(int processoId);
    
    public Task<CandidatoProcessoSeletivo> AdicionarCandidatoProcesso(CandidatoProcessoSeletivo candProcesso);
    Task<List<CandidatoProcessoSeletivo>> AdicionarCandidatosNoProcesso(List<CandidatoProcessoSeletivo> entidades);
    public Task<CandidatoProcessoSeletivo> AtualizarCandidatoProcesso(int candidatoId, int processoSeletivoId, CandidatoProcessoSeletivo candProcesso);
    public Task<CandidatoProcessoSeletivo> RemoverCandidatoProcesso(int id, int processoSeletivoId);

    
    
    
    public Task<List<CandidatoProcessoSeletivo>> ListarCandidatosPainel(int processoId, int vagaId, string? busca = null);
     public Task<int> ContarCandidatosDoProcesso(int processoSeletivoId);
     public Task<List<CandidatoProcessoSeletivo>> ListarCandidatosPainel2(int processoId, int vagaId, string? busca = null);
     
     /*
      
      
      public async Task<List<CandidatoProcessoSeletivo>> ListarCandidatosPainel2(
            int processoSeletivoId,
            int vagaId,
            string? busca = null)
        {
            var query = _ctx.CandidatoProcessoSeletivo
                .AsNoTracking()
                .AsSplitQuery()
                .Where(cps => cps.ProcessoSeletivoId == processoSeletivoId);
        
            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = $"%{busca.Trim()}%";
                query = query.Where(cps =>
                    EF.Functions.ILike(cps.Candidato.Nome, termo) ||
                    EF.Functions.ILike(cps.Candidato.Email, termo) ||
                    cps.Candidato.InformacaoCandidato.Any(ic => EF.Functions.ILike(ic.Resumo, termo)) ||
                    cps.Candidato.HabilidadeCandidato.Any(hc => EF.Functions.ILike(hc.Habilidade.Nome, termo)));
            }
        
            return await query
                .Include(cps => cps.Candidato)
                    .ThenInclude(c => c.AvaliacaoAgente.Where(a => a.VagaId == vagaId))
                .Include(cps => cps.Candidato)
                    .ThenInclude(c => c.Entrevista.Where(e => e.ProcessoSeletivoId == processoSeletivoId))
                .Include(cps => cps.Candidato)
                    .ThenInclude(c => c.AnotacaoCandidato)
                        .ThenInclude(a => a.Gestor)
                .Include(cps => cps.Candidato)
                    .ThenInclude(c => c.CandidatoQuestao.Where(cq => cq.Questao.VagaId == vagaId))
                        .ThenInclude(cq => cq.Questao)
                            .ThenInclude(q => q.Alternativa)
                .ToListAsync();
        }
      
      
      
      
      
      
      */
}