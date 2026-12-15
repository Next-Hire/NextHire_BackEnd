using Microsoft.EntityFrameworkCore;
using NextHire_API.Contexts;
using NextHire_API.Domains;
using NextHire_API.Interfaces;

namespace NextHire_API.Repository;

public class VagaSalvaRepository : IVagaSalvaRepository
{
    private readonly NextHireContext _context;

        public VagaSalvaRepository(NextHireContext context)
            =>            _context = context;
        

        public async Task<bool> CandidatoExiste(int candidatoId)
            => await _context.Usuario.AnyAsync(u => u.UsuarioId == candidatoId);

        public async Task<bool> VagaExiste(int vagaId)
            => await _context.Vaga.AnyAsync(v => v.VagaId == vagaId);

        public async Task<bool> VagaJaSalva(int candidatoId, int vagaId)
            => await _context.VagaSalva.AnyAsync(vs => vs.CandidatoId == candidatoId && vs.VagaId == vagaId);

        public async Task SalvarVaga(int candidatoId, int vagaId)
        {
            var vagaSalva = new VagaSalva
            {
                CandidatoId = candidatoId,
                VagaId = vagaId,
                DataSalva = DateTime.Now
            };

            _context.VagaSalva.Add(vagaSalva);
            await _context.SaveChangesAsync();
        }

        public async Task RemoverVagaSalva(int candidatoId, int vagaId)
        {
            var vagaSalva = await _context.VagaSalva
                .FirstOrDefaultAsync(vs => vs.CandidatoId == candidatoId && vs.VagaId == vagaId);

            if (vagaSalva != null)
            {
                _context.VagaSalva.Remove(vagaSalva);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Vaga>> ListarVagasSalvasPorCandidatoId(int candidatoId)
        {
            var vagasIds = _context.VagaSalva
                .Where(vs => vs.CandidatoId == candidatoId)
                .Select(vs => vs.VagaId);

            return await _context.Vaga
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Empresa)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.CurriculoVaga)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(hv => hv.Habilidade)
                .Where(v => vagasIds.Contains(v.VagaId))
                .ToListAsync();
        }
}