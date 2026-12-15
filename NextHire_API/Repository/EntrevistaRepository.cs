using Microsoft.EntityFrameworkCore;
using NextHire_API.Contexts;
using NextHire_API.Domains;
using NextHire_API.Interfaces;

namespace NextHire_API.Repositories
{
    public class EntrevistaRepository : IEntrevistaRepository
    {
        private readonly NextHireContext _ctx;

        public EntrevistaRepository(NextHireContext ctx) => _ctx = ctx;

        private IQueryable<Entrevista> QueryCompleta(bool comTracking = false)
        {
            IQueryable<Entrevista> query = _ctx.Entrevista
                .AsSplitQuery()
                .Include(varAux =>varAux.Gestor)
                .Include(varAux =>varAux.Comentario)
                    .ThenInclude(c => c.Gestor)
                .Include(varAux =>varAux.TipoEntrevista)
                .Include(varAux =>varAux.Candidato)
                    .ThenInclude(c => c.InformacaoCandidato)
                .Include(varAux =>varAux.ProcessoSeletivo)
                    .ThenInclude(ps => ps.Vaga)
                        .ThenInclude(v => v.AnalistaRhNavigation);

            return comTracking ? query : query.AsNoTracking();
        }

        public async Task<List<Entrevista>> Listar()
            => await QueryCompleta()
                .OrderBy(varAux =>varAux.HorarioInicio)
                .ToListAsync();

        public async Task<List<Entrevista>> ListarPorEmpresa(int empresaId)
            => await QueryCompleta()
                .Where(varAux => varAux.ProcessoSeletivo.Vaga.EmpresaId == empresaId)
                .OrderBy(varAux => varAux.HorarioInicio)
                .ToListAsync();
        public async Task<List<Entrevista>> ListarPorTipo(string tipoEntrevista)
            => await QueryCompleta()
                .Where(varAux =>varAux.TipoEntrevista.Nome == tipoEntrevista)
                .OrderBy(varAux =>varAux.HorarioInicio)
                .ToListAsync();

        public async Task<Entrevista?> BuscarPorTipo(string tipoEntrevista)
            => await QueryCompleta()
                .OrderBy(varAux =>varAux.HorarioInicio)
                .FirstOrDefaultAsync(varAux =>varAux.TipoEntrevista.Nome == tipoEntrevista);

        public async Task<List<Entrevista>> EntrevistasHoje(DateTime data)
        {
            DateTime inicioDoDia = DateTime.SpecifyKind(data.Date, DateTimeKind.Unspecified);
            DateTime fimDoDia = inicioDoDia.AddDays(1);

            return await QueryCompleta()
                .Where(varAux =>varAux.HorarioInicio >= inicioDoDia && varAux.HorarioInicio < fimDoDia)
                .OrderBy(varAux =>varAux.HorarioInicio)
                .ToListAsync();
        }

        public async Task<List<Entrevista>> BuscarPorCandidato(int candidatoId)
            => await QueryCompleta()
                .Where(varAux =>varAux.Candidato.Any(c => c.UsuarioId == candidatoId))
                .OrderBy(varAux =>varAux.HorarioInicio)
                .ToListAsync();

        public async Task<Entrevista?> BuscarPorId(int id)
            => await QueryCompleta()
                .FirstOrDefaultAsync(varAux =>varAux.EntrevistaId == id);

        public async Task<List<Entrevista>> ListarPorStatus(bool status)
            => await QueryCompleta()
                .Where(varAux =>varAux.StatusEntrevista == status)
                .OrderBy(varAux =>varAux.HorarioInicio)
                .ToListAsync();

        public async Task<Entrevista> AdicionarEntrevista(Entrevista entr, List<int> candidatosIds)
        {
            if (candidatosIds != null && candidatosIds.Any())
            {
                List<Usuario> candidatos = await _ctx.Usuario
                    .Where(u => candidatosIds.Contains(u.UsuarioId) && u.TipoUsuario == TipoUsuarioEnum.Candidato)
                    .ToListAsync();
                

                foreach (Usuario candidato in candidatos)
                    entr.Candidato.Add(candidato);
            }

            List<Usuario> listaGestores = await _ctx.ProcessoSeletivo
                .Where(varAux => varAux.ProcessoSeletivoId == entr.ProcessoSeletivoId)
                .SelectMany(varAux => varAux.Vaga.Gestor)
                .ToListAsync(); 
            
            foreach(Usuario gestor in listaGestores)
                entr.Gestor.Add(gestor);

            await _ctx.Entrevista.AddAsync(entr);
            await _ctx.SaveChangesAsync();

            return (await BuscarPorId(entr.EntrevistaId))!;
        }

        public async Task<Entrevista?> AtualizarCandidatoNaEntrevista(int entrevistaId, int candidatoId)
        {
            Entrevista? entrQuery = await QueryCompleta(comTracking: true)
                .FirstOrDefaultAsync(varAux =>varAux.EntrevistaId == entrevistaId);

            Usuario? usuarioQuery = await _ctx.Usuario
                .Include(u => u.InformacaoCandidato)
                .FirstOrDefaultAsync(u => u.UsuarioId == candidatoId && u.TipoUsuario == TipoUsuarioEnum.Candidato);

            if (entrQuery == null || usuarioQuery == null)
                return null;

            entrQuery.Candidato.Clear();
            entrQuery.Candidato.Add(usuarioQuery);
            entrQuery.IsOnlyOne = entrQuery.Candidato.Count <= 1;

            await _ctx.SaveChangesAsync();

            return entrQuery;
        }

  
        public async Task<Entrevista?> atualizarGestoresNaEntrevista(int entrevistaId, List<int> gestoresIds)
        {
            Entrevista? entrQuery =
                await QueryCompleta(true)
                    .FirstOrDefaultAsync(varAux => varAux.EntrevistaId == entrevistaId);

            if (entrQuery == null)
                return null;

            List<int> idsUnicos = gestoresIds.Distinct().ToList();

            List<Usuario> novosGestores = await _ctx.Usuario
                .Where(varAux => idsUnicos.Contains(varAux.UsuarioId) 
                                 && varAux.TipoUsuario ==
                                 TipoUsuarioEnum.Gestor)
                .ToListAsync();

            if (novosGestores.Count != idsUnicos.Count)
                throw new ArgumentException("Um ou mais IDs informados não correspondem a gestores válidos.");

            entrQuery.Gestor.Clear();
            foreach(Usuario gestor in novosGestores)
                entrQuery.Gestor.Add(gestor);

            await _ctx.SaveChangesAsync();

            return entrQuery;
        }

        public async Task<Entrevista?> AtualizarDataDaEntrevista(int entrevistaId, DateTime? dataInicio, DateTime? dataFinal)
        {
            Entrevista? entrQuery = await QueryCompleta(comTracking: true)
                .FirstOrDefaultAsync(varAux =>varAux.EntrevistaId == entrevistaId);

            if (entrQuery == null)
                return null;

            if (dataInicio.HasValue)
                entrQuery.HorarioInicio = dataInicio.Value;

            if (dataFinal.HasValue)
                entrQuery.HorarioFim = dataFinal.Value;

            if (entrQuery.HorarioFim <= entrQuery.HorarioInicio)
                return null;

            await _ctx.SaveChangesAsync();

            return entrQuery;
        }

        public async Task<Entrevista?> RemoverEntrevista(int id)
        {
            Entrevista? entrQuery = await QueryCompleta(comTracking: true)
                .FirstOrDefaultAsync(varAux =>varAux.EntrevistaId == id);

            if (entrQuery == null)
                return null;

            entrQuery.StatusEntrevista = false;

            await _ctx.SaveChangesAsync();

            return entrQuery;
        }
        
        
        
        
        //! TODO analisar metodos se necessários depois tlgd
        
        public async Task<bool> ProcessoSeletivoExiste(int processoSeletivoId)
        {
            return await _ctx.ProcessoSeletivo
                .AnyAsync(p => p.ProcessoSeletivoId == processoSeletivoId);
        }

        public async Task<bool> TipoEntrevistaExiste(int tipoEntrevistaId)
        {
            return await _ctx.TipoEntrevista
                .AnyAsync(t => t.TipoEntrevistaId == tipoEntrevistaId);
        }

        public async Task<int> ContarCandidatosValidos(List<int> candidatosIds)
        {
            if (candidatosIds == null || !candidatosIds.Any())
                return 0;

            return await _ctx.Usuario
                .CountAsync(u => candidatosIds.Contains(u.UsuarioId) && u.TipoUsuario == TipoUsuarioEnum.Candidato);
        }

        public async Task<Entrevista> AdicionarEntrevista2(Entrevista entr, List<int> candidatosIds)
        {
            if (candidatosIds != null && candidatosIds.Any())
            {
                List<int> idsUnicos = candidatosIds.Distinct().ToList();

                List<Usuario> candidatos = await _ctx.Usuario
                    .Where(u => idsUnicos.Contains(u.UsuarioId) && u.TipoUsuario == TipoUsuarioEnum.Candidato)
                    .ToListAsync();

                foreach (Usuario candidato in candidatos)
                    entr.Candidato.Add(candidato);
            }

            List<Usuario> listaGestores = await _ctx.ProcessoSeletivo
                .Where(p => p.ProcessoSeletivoId == entr.ProcessoSeletivoId)
                .SelectMany(p => p.Vaga.Gestor)
                .ToListAsync();

            foreach (Usuario gestor in listaGestores)
                entr.Gestor.Add(gestor);

            await _ctx.Entrevista.AddAsync(entr);
            await _ctx.SaveChangesAsync();

            return (await BuscarPorId(entr.EntrevistaId))!;
        }
    }
}