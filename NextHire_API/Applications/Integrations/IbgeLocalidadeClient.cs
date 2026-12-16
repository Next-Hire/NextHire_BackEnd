using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using NextHire_API.DTOs.LocalidadeDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Integrations
{
    /// <summary>
    /// Consulta a API publica de localidades do IBGE e mantem os resultados em cache
    /// em memoria (os dados de estados/municipios praticamente nao mudam).
    /// </summary>
    public class IbgeLocalidadeClient : IIbgeLocalidadeClient
    {
        private static readonly SemaphoreSlim CacheLock = new(1, 1);
        private static List<ListarEstadosDTO>? _estadosCache;
        private static List<ListarCidadesDTO>? _cidadesCache;

        private readonly HttpClient _httpClient;

        public IbgeLocalidadeClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<ListarEstadosDTO>> ListarEstadosAsync(CancellationToken cancellationToken = default)
        {
            if (_estadosCache is not null)
                return _estadosCache;

            await CacheLock.WaitAsync(cancellationToken);

            try
            {
                if (_estadosCache is not null)
                    return _estadosCache;

                List<IbgeEstado> estados = await ObterAsync<List<IbgeEstado>>("estados", cancellationToken);

                _estadosCache = estados
                    .Select(estado => new ListarEstadosDTO
                    {
                        Id = estado.Id,
                        Sigla = estado.Sigla,
                        Nome = estado.Nome
                    })
                    .OrderBy(estado => estado.Nome)
                    .ToList();

                return _estadosCache;
            }
            finally
            {
                CacheLock.Release();
            }
        }

        public async Task<List<ListarCidadesDTO>> ListarCidadesAsync(
            string? uf = null,
            string? termo = null,
            CancellationToken cancellationToken = default)
        {
            List<ListarCidadesDTO> cidades = await ObterCidadesAsync(cancellationToken);

            IEnumerable<ListarCidadesDTO> resultado = cidades;

            if (!string.IsNullOrWhiteSpace(uf))
            {
                string ufNormalizada = uf.Trim();

                resultado = resultado.Where(cidade =>
                    cidade.Uf.Equals(ufNormalizada, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(termo))
            {
                string alvo = Normalizar(termo.Trim());

                resultado = resultado.Where(cidade =>
                    Normalizar(cidade.Nome).Contains(alvo) ||
                    Normalizar(cidade.Uf).Contains(alvo) ||
                    Normalizar(cidade.Estado).Contains(alvo));

                //? Busca com termo: limita o retorno para nao trafegar a lista inteira.
                return resultado.Take(80).ToList();
            }

            return resultado.ToList();
        }

        private async Task<List<ListarCidadesDTO>> ObterCidadesAsync(CancellationToken cancellationToken)
        {
            if (_cidadesCache is not null)
                return _cidadesCache;

            await CacheLock.WaitAsync(cancellationToken);

            try
            {
                if (_cidadesCache is not null)
                    return _cidadesCache;

                // view=nivelado devolve os municipios ja com a UF em campos planos.
                List<IbgeMunicipioNivelado> municipios =
                    await ObterAsync<List<IbgeMunicipioNivelado>>("municipios?view=nivelado", cancellationToken);

                _cidadesCache = municipios
                    .Select(municipio => new ListarCidadesDTO
                    {
                        Id = municipio.MunicipioId,
                        Nome = municipio.MunicipioNome,
                        Uf = municipio.UfSigla,
                        Estado = municipio.UfNome
                    })
                    .OrderBy(cidade => cidade.Nome)
                    .ThenBy(cidade => cidade.Uf)
                    .ToList();

                return _cidadesCache;
            }
            finally
            {
                CacheLock.Release();
            }
        }

        private async Task<T> ObterAsync<T>(string caminho, CancellationToken cancellationToken)
        {
            try
            {
                T? dados = await _httpClient.GetFromJsonAsync<T>(caminho, cancellationToken);

                return dados ?? throw new DomainException("O IBGE retornou uma resposta vazia.");
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new DomainException("Tempo esgotado ao consultar as localidades no IBGE.");
            }
            catch (HttpRequestException)
            {
                throw new DomainException("Nao foi possivel consultar as localidades no IBGE.");
            }
        }

        private static string Normalizar(string texto)
        {
            string decomposto = texto.Normalize(NormalizationForm.FormD);
            StringBuilder builder = new(decomposto.Length);

            foreach (char caractere in decomposto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                    builder.Append(caractere);
            }

            return builder.ToString().ToLowerInvariant();
        }

        private sealed class IbgeEstado
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("sigla")]
            public string Sigla { get; set; } = string.Empty;

            [JsonPropertyName("nome")]
            public string Nome { get; set; } = string.Empty;
        }

        private sealed class IbgeMunicipioNivelado
        {
            [JsonPropertyName("municipio-id")]
            public int MunicipioId { get; set; }

            [JsonPropertyName("municipio-nome")]
            public string MunicipioNome { get; set; } = string.Empty;

            [JsonPropertyName("UF-sigla")]
            public string UfSigla { get; set; } = string.Empty;

            [JsonPropertyName("UF-nome")]
            public string UfNome { get; set; } = string.Empty;
        }
    }
}
