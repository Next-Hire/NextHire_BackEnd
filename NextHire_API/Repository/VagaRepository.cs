using Microsoft.EntityFrameworkCore;
using NextHire_API.Contexts;
using NextHire_API.Domains;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Repository
{
    public class VagaRepository : IVagaRepository
    {
        private readonly NextHireContext _context;

        public VagaRepository(NextHireContext context)
        {
            _context = context;
        }

        //? Ordem de importância: abertas primeiro (fechadas no fim),
        //? prioridade alta -> media -> baixa, abertura mais recente primeiro,
        //? e data de fechamento como último desempate (fecha antes = mais urgente)
        private static readonly Func<IQueryable<Vaga>, IOrderedQueryable<Vaga>> OrdemImportancia = query
            => query
                .OrderByDescending(v => v.StatusVaga ?? false)
                .ThenBy(v => v.NivelPrioridadeVaga)
                .ThenByDescending(v => v.DataAbertura)
                .ThenBy(v => v.DataFechamento);

        public async Task<List<Vaga>> Listar()
            => await OrdemImportancia(_context.Vaga
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Empresa))
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .ToListAsync();

        public async Task<List<Vaga>> ListarPorEmpresaId(int empresaId)
            => await OrdemImportancia(_context.Vaga
                .Include(v => v.Empresa)
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .Where(v => v.EmpresaId == empresaId))
                .ToListAsync();

        public async Task<List<Vaga>> ListarPorSetorId(int setorId)
            => await OrdemImportancia(_context.Vaga
                .Include(v => v.Empresa)
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .Where(v => v.SetorId == setorId))
                .ToListAsync();

        public async Task<Vaga> BuscarPorId(int vagaId)
            => await _context.Vaga
                .Include(v => v.Empresa)
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .FirstOrDefaultAsync(v => v.VagaId == vagaId)
                    ?? throw new DomainException("Vaga não encontrada.");

        public async Task<List<Vaga>> ListarPorTitulo(string titulo)
            => await OrdemImportancia(_context.Vaga
                .Include(v => v.Empresa)
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .Where(v => v.Titulo.Contains(titulo)))
                .ToListAsync();

        public async Task<List<Vaga>> ListarPorStatus(bool status)
            => await OrdemImportancia(_context.Vaga
                .Include(v => v.Empresa)
                .Include(v => v.AnalistaRhNavigation)
                .Include(v => v.Setor)
                    .ThenInclude(s => s.AreaOcupacao)
                .Include(v => v.HabilidadeVaga)
                    .ThenInclude(h => h.Habilidade)
                .Include(v => v.Gestor)
                .Where(v => v.StatusVaga == status))
                .ToListAsync();

        public async Task Adicionar(Vaga vaga)
        {
            if (vaga.GestoresIds.Count > 0)
            {
                List<Usuario> gestores = await _context.Usuario
                    .Where(u => vaga.GestoresIds.Contains(u.UsuarioId))
                    .ToListAsync();

                vaga.Gestor = gestores;
            }

            await _context.Vaga.AddAsync(vaga);
            await _context.SaveChangesAsync();
        }

        public async Task Atualizar(int vagaId, Vaga vaga)
        {
            var vagaExistente = await _context.Vaga
                .Include(v => v.HabilidadeVaga)
                .Include(v => v.Gestor)
                .FirstOrDefaultAsync(v => v.VagaId == vagaId)
                ?? throw new DomainException("Vaga não encontrada.");

            vagaExistente.AnalistaRh = vaga.AnalistaRh;
            vagaExistente.SetorId = vaga.SetorId;
            vagaExistente.DataFechamento = vaga.DataFechamento;
            vagaExistente.Descricao = vaga.Descricao;
            vagaExistente.EmpresaId = vaga.EmpresaId;
            vagaExistente.IdiomasDesejados = vaga.IdiomasDesejados;
            vagaExistente.Remuneracao = vaga.Remuneracao;
            vagaExistente.NivelPrioridadeVaga = vaga.NivelPrioridadeVaga;
            vagaExistente.TipoVaga = vaga.TipoVaga;
            vagaExistente.RegimeContratual = vaga.RegimeContratual;
            vagaExistente.TempoExperienciaDesejado = vaga.TempoExperienciaDesejado;
            vagaExistente.Titulo = vaga.Titulo;

            if (vaga.Cargo is not null)
                vagaExistente.Cargo = vaga.Cargo;

            if (!string.IsNullOrWhiteSpace(vaga.LocalEndereco))
                vagaExistente.LocalEndereco = vaga.LocalEndereco;

            Dictionary<int, HabilidadeVaga> desejadas = vaga.HabilidadeVaga
                .GroupBy(h => h.HabilidadeId)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (HabilidadeVaga existente in vagaExistente.HabilidadeVaga.ToList())
            {
                if (!desejadas.TryGetValue(existente.HabilidadeId, out HabilidadeVaga? desejada))
                {
                    vagaExistente.HabilidadeVaga.Remove(existente);
                    continue;
                }

                existente.NivelHabilidade = desejada.NivelHabilidade;
                desejadas.Remove(existente.HabilidadeId);
            }

            foreach (HabilidadeVaga nova in desejadas.Values)
            {
                vagaExistente.HabilidadeVaga.Add(new HabilidadeVaga
                {
                    HabilidadeId = nova.HabilidadeId,
                    NivelHabilidade = nova.NivelHabilidade
                });
            }

            if (vaga.GestoresIds.Count > 0)
            {
                List<Usuario> gestores = await _context.Usuario
                    .Where(u => vaga.GestoresIds.Contains(u.UsuarioId))
                    .ToListAsync();

                HashSet<int> idsDesejados = gestores.Select(g => g.UsuarioId).ToHashSet();

                foreach (Usuario gestorAtual in vagaExistente.Gestor.ToList())
                {
                    if (!idsDesejados.Contains(gestorAtual.UsuarioId))
                        vagaExistente.Gestor.Remove(gestorAtual);
                }

                foreach (Usuario gestor in gestores)
                {
                    if (!vagaExistente.Gestor.Any(g => g.UsuarioId == gestor.UsuarioId))
                        vagaExistente.Gestor.Add(gestor);
                }
            }
            else
            {
                vagaExistente.Gestor.Clear();
            }

            await _context.SaveChangesAsync();
        }

        public async Task Remover(int id)
        {
            var vaga = await _context.Vaga
                .Include(v => v.HabilidadeVaga)
                .Include(v => v.Gestor)
                .FirstOrDefaultAsync(v => v.VagaId == id);

            if (vaga == null)
                throw new DomainException("Vaga não encontrada.");

            vaga.HabilidadeVaga.Clear();
            vaga.Gestor.Clear();

            _context.Vaga.Remove(vaga);
            await _context.SaveChangesAsync();
        }
    }
}