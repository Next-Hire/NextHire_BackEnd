using Microsoft.EntityFrameworkCore;
using NextHire_API.Contexts;
using NextHire_API.Domains;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;
using System.Runtime.ExceptionServices;

namespace NextHire_API.Repository
{
    public class CurriculoVagaRepository : ICurriculoVagaRepository
    {
        private readonly NextHireContext _context;
        public CurriculoVagaRepository(NextHireContext context)
        {
            _context = context;
        }
        public async Task<List<CurriculoVaga>> ListarTodasAsCandidaturasPorEmpresaId(int empresaId)
        {
            var candidaturas = await _context.CurriculoVaga
                .Include(c => c.Curriculo)
                    .ThenInclude(c => c.Candidato)
                .Include(c => c.Vaga)
                .Where(c => c.Vaga.Empresa.EmpresaId == empresaId)
                .ToListAsync();

            if (candidaturas == null || candidaturas.Count <= 0)
                throw new DomainException("Nenhuma candidatura encontrada");

            return candidaturas;
        }


        public async Task<bool> curriculoExiste(int curriculoId)
            =>
                await _context.CurriculoCandidato.AnyAsync(varAux => varAux.CurriculoCandidatoId == curriculoId);
        

        public async Task<List<CurriculoVaga>> ListarCandidatosPorVagaId(int vagaId)
        {
            var candidaturas = await _context.CurriculoVaga
                .Include(c => c.Curriculo)
                    .ThenInclude(c => c.Candidato)
                .Include(c => c.Vaga)
                .Where(c => c.VagaId == vagaId)
                .ToListAsync();

            if (candidaturas == null || candidaturas.Count <= 0)
                throw new DomainException("Nenhuma candidatura encontrada");

            return candidaturas;
        }

        // public async Task<List<Vaga>> ListarVagasPorCandidatoId(int candidatoId)
        // {
        //     var vagas = await _context.Vaga
        //         .Include(v => v.AnalistaRhNavigation)
        //         .Include(v => v.Empresa)
        //         .Where(v => v.CurriculoVaga.Any(c => c.Curriculo.CandidatoId == candidatoId))
        //         .ToListAsync();
        //
        //     return vagas;
        // }
        
        // No CurriculoVagaRepository
        public async Task<bool> CandidaturaExiste(int curriculoId, int vagaId)
        {
            return await _context.CurriculoVaga
                .AnyAsync(cv => cv.CurriculoId == curriculoId && cv.VagaId == vagaId);
        }
        
        public async Task<List<Vaga>> ListarVagasPorCandidatoId(int candidatoId)
        {
            return await _context.Vaga
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Empresa)
                .Include(v => v.Setor)
                .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.CurriculoVaga)
                .Include(v => v.HabilidadeVaga)
                .ThenInclude(hv => hv.Habilidade)
                .Where(v => v.CurriculoVaga.Any(cv => cv.Curriculo.CandidatoId == candidatoId))
                .ToListAsync();
        }
        public async Task CadastrarCurriculoVaga(int curriculoId, int vagaId)
        {
            var candidatura = new CurriculoVaga
            {
                CurriculoId = curriculoId,
                VagaId = vagaId
            };

            _context.CurriculoVaga.Add(candidatura);
            await _context.SaveChangesAsync();
        }

        public async Task Remover(int curriculoId, int vagaId)
        {
            var candidatura = await _context.CurriculoVaga
                .FirstOrDefaultAsync(c => c.CurriculoId == curriculoId && c.VagaId == vagaId);

            if (candidatura != null)
            {
                _context.CurriculoVaga.Remove(candidatura);
                await _context.SaveChangesAsync();
            }
        }
    }
}
