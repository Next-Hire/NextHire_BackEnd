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
                .Where(c => c.Vaga.Empresa.EmpresaId == empresaId && c.Candidatou)
                .ToListAsync();

            if (candidaturas == null || candidaturas.Count <= 0)
                throw new DomainException("Nenhuma candidatura encontrada");

            return candidaturas;
        }

        public async Task<List<CurriculoVaga>> ListarCandidatosPorVagaId(int vagaId)
        {
            var candidaturas = await _context.CurriculoVaga
                .Include(c => c.Curriculo)
                    .ThenInclude(c => c.Candidato)
                .Include(c => c.Vaga)
                .Where(c => c.VagaId == vagaId && c.Candidatou)
                .ToListAsync();

            if (candidaturas == null || candidaturas.Count <= 0)
                throw new DomainException("Nenhuma candidatura encontrada");

            return candidaturas;
        }

        public async Task<List<Vaga>> ListarVagasPorCandidatoId(int candidatoId)
        {
            var vagas = await _context.Vaga
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Empresa)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Where(v => v.CurriculoVaga.Any(c => c.Curriculo.CandidatoId == candidatoId && c.Candidatou))
                .ToListAsync();

            return vagas;
        }

        public async Task<List<Vaga>> ListarVagasSalvasPorCandidatoId(int candidatoId)
        {
            var vagas = await _context.Vaga
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Empresa)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Where(v => v.StatusVaga == true && v.CurriculoVaga.Any(c => c.Curriculo.CandidatoId == candidatoId && c.Salva))
                .ToListAsync();

            return vagas;
        }

        public async Task CadastrarCurriculoVaga(int curriculoId, int vagaId)
        {
            var candidatura = await _context.CurriculoVaga
                .FirstOrDefaultAsync(c => c.CurriculoId == curriculoId && c.VagaId == vagaId);

            if (candidatura != null)
            {
                candidatura.Candidatou = true;
                candidatura.DataHoraInscricao = DateTime.Now;
            }
            else
            {
                _context.CurriculoVaga.Add(new CurriculoVaga
                {
                    CurriculoId = curriculoId,
                    VagaId = vagaId,
                    Salva = false,
                    Candidatou = true,
                    DataHoraInscricao = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task SalvarVaga(int curriculoId, int vagaId)
        {
            var existente = await _context.CurriculoVaga
                .FirstOrDefaultAsync(c => c.CurriculoId == curriculoId && c.VagaId == vagaId);

            if (existente != null)
            {
                existente.Salva = true;
            }
            else
            {
                _context.CurriculoVaga.Add(new CurriculoVaga
                {
                    CurriculoId = curriculoId,
                    VagaId = vagaId,
                    Salva = true,
                    Candidatou = false
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task RemoverVagaSalva(int curriculoId, int vagaId)
        {
            var vagaSalva = await _context.CurriculoVaga
                .FirstOrDefaultAsync(c => c.CurriculoId == curriculoId && c.VagaId == vagaId && c.Salva);

            if (vagaSalva != null)
            {
                vagaSalva.Salva = false;

                if (!vagaSalva.Candidatou)
                    _context.CurriculoVaga.Remove(vagaSalva);

                await _context.SaveChangesAsync();
            }
        }

        public async Task Remover(int curriculoId, int vagaId)
        {
            var candidatura = await _context.CurriculoVaga
                .FirstOrDefaultAsync(c => c.CurriculoId == curriculoId && c.VagaId == vagaId && c.Candidatou);

            if (candidatura != null)
            {
                candidatura.Candidatou = false;

                if (!candidatura.Salva)
                    _context.CurriculoVaga.Remove(candidatura);

                await _context.SaveChangesAsync();
            }
        }
    }
}
