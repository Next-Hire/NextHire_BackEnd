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
                Habilidade? existente = _repository.BuscarPorCodigo(codigo);

                if (existente == null)
                {
                    Habilidade nova = new()
                    {
                        Codigo = codigo,
                        Nome = nome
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

        public async Task<CompetenciasPorSetorDto> ListarCompetenciasPorSetor(string nomeSetor, int? limite = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(nomeSetor))
                throw new Exception("Informe o setor para listar as competências.");

            nomeSetor = nomeSetor.Trim();

            if (nomeSetor.Length > 120)
                throw new Exception("O nome do setor deve ter no máximo 120 caracteres.");

            List<RbosfOcupacaoDto> ocupacoes = await _rbosf.BuscarOcupacoesPorTermoAsync(nomeSetor, cancellationToken);
            RbosfOcupacaoDto? ocupacao = ocupacoes.FirstOrDefault();

            CompetenciasPorSetorDto resultado = new()
            {
                Setor = nomeSetor,
                Ocupacao = ocupacao
            };

            if (ocupacao == null)
                return resultado;

            List<RbosfHabilidadeOcupacaoDto> habilidades =
                await _rbosf.BuscarHabilidadesPorOcupacaoAsync(ocupacao.OcupacaoId, cancellationToken);

            int limiteFinal = limite.GetValueOrDefault(200);

            if (limiteFinal < 1)
                limiteFinal = 1;

            if (limiteFinal > 500)
                limiteFinal = 500;

            resultado.Habilidades = habilidades
                .Where(h => !string.IsNullOrWhiteSpace(h.Codigo) && !string.IsNullOrWhiteSpace(h.Nome))
                .OrderByDescending(h => string.Equals(h.TipoRelacionamento, "essencial", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(h => h.PesoRelevancia ?? 0)
                .ThenByDescending(h => h.NivelHabilidade)
                .ThenBy(h => h.Nome, StringComparer.OrdinalIgnoreCase)
                .Take(limiteFinal)
                .Select(h => new RbosfHabilidadeOcupacaoDto
                {
                    HabilidadeId = h.HabilidadeId,
                    Nome = h.Nome,
                    Codigo = h.Codigo,
                    TipoRelacionamento = h.TipoRelacionamento,
                    ClassificacaoHabilidade = h.ClassificacaoHabilidade,
                    NivelHabilidade = h.NivelHabilidade,
                    PesoRelevancia = h.PesoRelevancia
                })
                .ToList();

            return resultado;
        }

        public async Task<List<RbosfNivelHabilidadeDto>> ListarNiveisPorCodigo(string codigo, CancellationToken cancellationToken = default)
        {
            List<RbosfHabilidadeDto> encontradas = await BuscarNoRbosfPorCodigo(codigo, cancellationToken);

            RbosfHabilidadeDto? habilidade = encontradas.FirstOrDefault(h =>
                string.Equals(h.Codigo?.Trim(), codigo?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? encontradas.FirstOrDefault();

            if (habilidade == null)
                throw new Exception("Habilidade não encontrada no RBOSF.");

            List<RbosfNivelHabilidadeDto> niveis =
                await _rbosf.BuscarNiveisPorHabilidadeAsync(habilidade.HabilidadeId, cancellationToken);

            return niveis
                .OrderBy(n => n.Nivel)
                .Select(n => new RbosfNivelHabilidadeDto
                {
                    Nivel = n.Nivel,
                    NomeNivel = n.NomeNivel,
                    DescricaoNivel = n.DescricaoNivel
                })
                .ToList();
        }

        public async Task<List<RbosfNivelHabilidadeDto>> ListarNiveisPorHabilidadeId(int habilidadeId, CancellationToken cancellationToken = default)
        {
            if (habilidadeId <= 0)
                throw new Exception("O ID da habilidade deve ser um valor positivo.");

            List<RbosfNivelHabilidadeDto> niveis =
                await _rbosf.BuscarNiveisPorHabilidadeAsync(habilidadeId, cancellationToken);

            return niveis
                .OrderBy(n => n.Nivel)
                .Select(n => new RbosfNivelHabilidadeDto
                {
                    Nivel = n.Nivel,
                    NomeNivel = n.NomeNivel,
                    DescricaoNivel = n.DescricaoNivel
                })
                .ToList();
        }

        /// <summary>
        /// Garante que a habilidade exista no catálogo local, importando do RBOSF pelo código quando necessário.
        /// </summary>
        public async Task<Habilidade> GarantirHabilidadeLocal(string codigo, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new Exception("O código da habilidade não pode ser nulo ou vazio.");

            codigo = codigo.Trim().ToUpperInvariant();

            Habilidade? local = _repository.BuscarPorCodigo(codigo);

            if (local != null)
                return local;

            List<RbosfHabilidadeDto> encontradas = await _rbosf.BuscarPorCodigoAsync(codigo, cancellationToken);

            RbosfHabilidadeDto? externa = encontradas.FirstOrDefault(h =>
                string.Equals(h.Codigo?.Trim(), codigo, StringComparison.OrdinalIgnoreCase));

            if (externa == null || string.IsNullOrWhiteSpace(externa.Nome))
                throw new Exception($"Habilidade '{codigo}' não encontrada no RBOSF.");

            Habilidade nova = new()
            {
                Codigo = codigo,
                Nome = externa.Nome.Trim()
            };

            _repository.Adicionar(nova);

            return nova;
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
