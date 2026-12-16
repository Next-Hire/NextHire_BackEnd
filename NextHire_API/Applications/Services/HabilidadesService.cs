using NextHire_API.Domains;
using NextHire_API.DTOs.HabilidadeDto;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Services
{
    public class HabilidadesService 
    {
        private readonly IHabilidadesRepository _repository; 
        private readonly IRbosfHabilidadeClient _rbosf;

        public HabilidadesService(IHabilidadesRepository repository, IRbosfHabilidadeClient rbosf)
        {
            _repository = repository;
            _rbosf = rbosf;
        }

        public async Task<List<RbosfHabilidadeDto>> BuscarNoRbosfPorCodigo(string codigo, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new Exception("Insira um código de habilidade.");

            codigo = codigo.Trim().ToUpperInvariant();

            if (codigo.Length < 3 || codigo.Length > 8)
                throw new Exception("Insira um código com 3 a 8 caracteres.");

            return await _rbosf.BuscarPorCodigoAsync(codigo, cancellationToken);
        }

        public async Task<List<RbosfHabilidadeDto>> BuscarNoRbosfPorTermo(string termo, string? classificacao = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(termo))
                throw new Exception("Insira um termo para buscar habilidades.");

            termo = termo.Trim();

            if (termo.Length > 80)
                throw new Exception("O termo deve ter no máximo 80 caracteres.");

            string? classificacaoNormalizada = null;

            if (!string.IsNullOrWhiteSpace(classificacao))
            {
                classificacaoNormalizada = classificacao.Trim().ToLowerInvariant() switch
                {
                    "hard" or "hardskill" or "hard-skill" or "hard_skill" => "hard",
                    "soft" or "softskill" or "soft-skill" or "soft_skill" => "soft",
                    _ => throw new Exception("Classificação inválida. Use 'hard' ou 'soft'.")
                };
            }

            return await _rbosf.BuscarPorTermoAsync(termo, classificacaoNormalizada, cancellationToken);
        }

        public async Task<List<RbosfNivelHabilidadeDto>> BuscarNiveisNoRbosfPorCodigo(string codigo, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new Exception("Insira um código de habilidade.");

            codigo = codigo.Trim().ToUpperInvariant();

            if (codigo.Length < 3 || codigo.Length > 8)
                throw new Exception("Insira um código com 3 a 8 caracteres.");

            List<RbosfHabilidadeDto> habilidades = await _rbosf.BuscarPorCodigoAsync(codigo, cancellationToken);
            RbosfHabilidadeDto? habilidade = habilidades.FirstOrDefault();

            if (habilidade is null || habilidade.HabilidadeId <= 0)
                return new List<RbosfNivelHabilidadeDto>();

            List<RbosfNivelHabilidadeDto> niveis =
                await _rbosf.BuscarNiveisPorHabilidadeIdAsync(habilidade.HabilidadeId, cancellationToken);

            if (niveis.Count > 0)
                return niveis;

            //? sem descritores específicos: usa os 7 níveis gerais (SFIA) como fallback
            List<RbosfNivelGlobalDto> globais = await _rbosf.BuscarNiveisGlobaisAsync(cancellationToken);

            return globais
                .Select(nivel => new RbosfNivelHabilidadeDto
                {
                    Nivel = nivel.Nivel,
                    NomeNivel = nivel.Nome,
                    DescricaoNivel = nivel.Descricao
                })
                .ToList();
        }

        public async Task<CompetenciasPorSetorDto> BuscarCompetenciasPorSetor(string nomeSetor, int limite = 200, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(nomeSetor))
                throw new Exception("Informe o setor de ocupação.");

            nomeSetor = nomeSetor.Trim();

            if (nomeSetor.Length > 100)
                throw new Exception("O setor deve ter no máximo 100 caracteres.");

            limite = Math.Clamp(limite, 1, 500);

            List<RbosfOcupacaoDto> ocupacoes = await _rbosf.BuscarOcupacoesPorTermoAsync(nomeSetor, cancellationToken);
            RbosfOcupacaoDto? ocupacao = EscolherOcupacao(nomeSetor, ocupacoes);

            if (ocupacao is null)
                return new CompetenciasPorSetorDto { Setor = nomeSetor };

            List<RbosfHabilidadeDto> habilidades = await _rbosf.BuscarHabilidadesPorOcupacaoAsync(ocupacao.OcupacaoId, cancellationToken);

            return new CompetenciasPorSetorDto
            {
                Setor = nomeSetor,
                Ocupacao = ocupacao,
                Habilidades = habilidades.Take(limite).ToList()
            };
        }

        private static RbosfOcupacaoDto? EscolherOcupacao(string setor, List<RbosfOcupacaoDto> ocupacoes)
        {
            if (ocupacoes.Count == 0)
                return null;

            string setorNorm = Normalizar(setor);

            RbosfOcupacaoDto? exata = ocupacoes.FirstOrDefault(o => Normalizar(o.Titulo) == setorNorm);
            if (exata is not null)
                return exata;

            string[] chaves = setorNorm
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length >= 3)
                .Select(t => t.Length > 5 ? t[..5] : t)
                .ToArray();

            return ocupacoes
                .Select((o, indice) => new { Ocupacao = o, Indice = indice, Pontos = chaves.Count(c => Normalizar(o.Titulo).Contains(c)) })
                .OrderByDescending(x => x.Pontos)
                .ThenBy(x => x.Indice)
                .First().Ocupacao;
        }

        private static string Normalizar(string valor)
        {
            string decomposto = valor.Normalize(System.Text.NormalizationForm.FormD);
            var construtor = new System.Text.StringBuilder(decomposto.Length);

            foreach (char c in decomposto)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    construtor.Append(char.ToLowerInvariant(c));
            }

            return construtor.ToString();
        }

        public async Task<ResultadoImportacaoRbosfDto> ImportarDoRbosf(ImportarHabilidadesRbosfDto dto, CancellationToken cancellationToken = default)
        {
            if (dto == null)
                throw new Exception("Informe os códigos das habilidades a importar.");

            List<string> codigos = (dto.Codigos ?? new List<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (codigos.Count == 0)
                throw new Exception("Informe ao menos um código de habilidade.");

            if (codigos.Count > 50)
                throw new Exception("Importe no máximo 50 habilidades por requisição.");

            ResultadoImportacaoRbosfDto resultado = new()
            {
                Solicitados = codigos.Count
            };

            foreach (string codigo in codigos)
            {
                cancellationToken.ThrowIfCancellationRequested();

                List<RbosfHabilidadeDto> encontradas = await _rbosf.BuscarPorCodigoAsync(codigo, cancellationToken);
                RbosfHabilidadeDto? externa = encontradas.FirstOrDefault(h =>
                    string.Equals(h.Codigo?.Trim(), codigo, StringComparison.OrdinalIgnoreCase));

                if (externa == null || string.IsNullOrWhiteSpace(externa.Nome))
                {
                    resultado.NaoEncontrados.Add(codigo);
                    continue;
                }

                string nome = externa.Nome.Trim();
                string descricao = externa.Descricao.Trim();
                Habilidade? existente = _repository.BuscarPorCodigo(codigo);

                if (existente == null)
                {
                    Habilidade nova = new()
                    {
                        Codigo = codigo,
                        Nome = nome,
                        Descricao =  descricao
                    };

                    _repository.Adicionar(nova);
                    resultado.Importados++;
                    resultado.Habilidades.Add(lerDto(nova));
                    continue;
                }

                if (!string.Equals(existente.Nome, nome, StringComparison.Ordinal))
                {
                    existente.Nome = nome;
                    _repository.Atualizar(existente.HabilidadeId, existente);
                    resultado.Atualizados++;
                }
                else
                {
                    resultado.SemAlteracao++;
                }

                resultado.Habilidades.Add(lerDto(existente));
            }

            return resultado;
        }

       
        /// <summary>
        /// Para habilidades já cadastradas sem descrição, consulta o RBOSF uma única vez,
        /// atualiza o banco local e preenche os objetos em memória.
        /// </summary>
        public async Task PreencherDescricoesFaltantesAsync(IEnumerable<Habilidade> habilidades, CancellationToken cancellationToken = default)
        {
            var pendentes = habilidades
                .Where(h => string.IsNullOrWhiteSpace(h.Descricao) && !string.IsNullOrWhiteSpace(h.Codigo))
                .GroupBy(h => h.Codigo.Trim().ToUpperInvariant())
                .ToList();

            foreach (var grupo in pendentes)
            {
                List<RbosfHabilidadeDto> encontradas = await _rbosf.BuscarPorCodigoAsync(grupo.Key, cancellationToken);
                RbosfHabilidadeDto? externa = encontradas.FirstOrDefault(h =>
                    string.Equals(h.Codigo?.Trim(), grupo.Key, StringComparison.OrdinalIgnoreCase));

                if (externa == null || string.IsNullOrWhiteSpace(externa.Descricao))
                    continue;

                string descricao = externa.Descricao.Trim();

                foreach (Habilidade item in grupo)
                {
                    item.Descricao = descricao;
                    _repository.Atualizar(item.HabilidadeId, item);
                }
            }
        }

        private static ListarHabilidadeDto2 lerDtoV2(Habilidade habilidade)
        {
            return new ListarHabilidadeDto2
            {
                HabilidadeId = habilidade.HabilidadeId,
                Codigo = habilidade.Codigo,
                Nome = habilidade.Nome,
                descricao = habilidade.Descricao
            };
        }
        
        
        private static ListarHabilidadeDto lerDto(Habilidade habilidade)
        {
            return new ListarHabilidadeDto
            {
                HabilidadeId = habilidade.HabilidadeId,
                Codigo = habilidade.Codigo,
                Nome = habilidade.Nome,
            };
        }

        public List<ListarHabilidadeDto> Listar()
        {
            var habilidades = _repository.Listar();
            return habilidades.Select(lerDto).ToList();
        }
        
        public async Task<int> SincronizarDescricoesComRbosfAsync(CancellationToken cancellationToken = default)
{
    List<Habilidade> locais = _repository.Listar();
    var codigosEmUso = locais
        .Where(h => !string.IsNullOrWhiteSpace(h.Codigo))
        .Select(h => h.Codigo.Trim().ToUpperInvariant())
        .ToHashSet(StringComparer.Ordinal);

    int atualizadas = 0;

    foreach (Habilidade local in locais)
    {
        if (!string.IsNullOrWhiteSpace(local.Descricao))
            continue;

        cancellationToken.ThrowIfCancellationRequested();

        RbosfHabilidadeDto? externa = null;

        // 1. Tenta localizar pelo código atual
        if (!string.IsNullOrWhiteSpace(local.Codigo))
        {
            string codigoAtual = local.Codigo.Trim().ToUpperInvariant();
            var porCodigo = await _rbosf.BuscarPorCodigoAsync(codigoAtual, cancellationToken);
            externa = porCodigo.FirstOrDefault(h =>
                string.Equals(h.Codigo?.Trim(), codigoAtual, StringComparison.OrdinalIgnoreCase));
        }

        // 2. Fallback: busca pelo nome exato (ex.: "PostgreSQL" -> encontra código "POST")
        if (externa == null && !string.IsNullOrWhiteSpace(local.Nome))
        {
            string nomeAtual = local.Nome.Trim();
            var porTermo = await _rbosf.BuscarPorTermoAsync(nomeAtual, null, cancellationToken);
            externa = porTermo.FirstOrDefault(h =>
                string.Equals(h.Nome?.Trim(), nomeAtual, StringComparison.OrdinalIgnoreCase));
        }

        if (externa == null || string.IsNullOrWhiteSpace(externa.Descricao))
            continue;

        local.Descricao = externa.Descricao.Trim();

        // Atualiza também o código local para o código oficial do RBOSF, se não houver conflito
        if (!string.IsNullOrWhiteSpace(externa.Codigo))
        {
            string codigoRbosf = externa.Codigo.Trim().ToUpperInvariant();
            string codigoAnterior = local.Codigo?.Trim().ToUpperInvariant() ?? string.Empty;

            if (codigoRbosf != codigoAnterior && !codigosEmUso.Contains(codigoRbosf))
            {
                codigosEmUso.Remove(codigoAnterior);
                codigosEmUso.Add(codigoRbosf);
                local.Codigo = codigoRbosf;
            }
        }

        _repository.Atualizar(local.HabilidadeId, local);
        atualizadas++;
    }

    return atualizadas;
}

        public ListarHabilidadeDto ListarPorID(int id)
        {
            var habilidade = _repository.BuscarPorId(id);
            if (habilidade == null)
            {
                throw new Exception("Habilidade não encontrada.");
            }
            if(id < 0)
            {
                throw new Exception("O ID da habilidade deve ser um valor positivo.");
            }
            return lerDto(habilidade);
        }

        public ListarHabilidadeDto Adicionar(AdicionarHabilidadeDto habilidadeDto)
        {
            Habilidade habilidade = new Habilidade
            {
                Codigo = habilidadeDto.Codigo?.Trim().ToUpperInvariant() ?? string.Empty,
                Nome = habilidadeDto.Nome?.Trim() ?? string.Empty
            };
            if (habilidade.Codigo == "")
            {
                throw new Exception("O código da habilidade não pode ser nulo ou vazio.");
            }
            if(habilidade.Nome == "")
            {
                throw new Exception("O nome da habilidade não pode ser nulo ou vazio.");
            }

            _repository.Adicionar(habilidade);
            return lerDto(habilidade);
        }

        public ListarHabilidadeDto Atualizar(int id, AdicionarHabilidadeDto habilidadeDto)
        {
            var habilidade = _repository.BuscarPorId(id);
            if (habilidade == null)
            {
                throw new Exception("Habilidade não encontrada.");
            }
            if (habilidadeDto.Nome == null || habilidadeDto.Nome.Trim() == "")
            {
                throw new Exception("O nome da habilidade não pode ser nulo ou vazio.");
            }
            if (habilidadeDto.Codigo == null || habilidadeDto.Codigo.Trim() == "")
            {
                throw new Exception("O código da habilidade não pode ser nulo ou vazio.");
            }
            if (id < 0)
            {
                throw new Exception("O ID da habilidade deve ser um valor positivo.");
            }

            Habilidade habilidadeAtualizada = new Habilidade
            {
                HabilidadeId = id,
                Codigo = habilidadeDto.Codigo.Trim().ToUpperInvariant(),
                Nome = habilidadeDto.Nome.Trim()
            };

            _repository.Atualizar(id, habilidadeAtualizada);
            return lerDto(habilidadeAtualizada);
        }

        public void Deletar(int id)
        {
            var habilidade = _repository.BuscarPorId(id);
            if (habilidade == null)
            {
                throw new Exception("Habilidade não encontrada.");
            }
            _repository.Deletar(id);
        }
    }
}
