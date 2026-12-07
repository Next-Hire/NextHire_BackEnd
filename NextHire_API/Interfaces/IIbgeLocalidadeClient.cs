using NextHire_API.DTOs.LocalidadeDTO;

namespace NextHire_API.Interfaces;

/// <summary>Cliente da API de localidades do IBGE (estados e municipios).</summary>
public interface IIbgeLocalidadeClient
{
    Task<List<ListarEstadosDTO>> ListarEstadosAsync(CancellationToken cancellationToken = default);

    /// <param name="uf">Sigla da UF para filtrar (opcional).</param>
    /// <param name="termo">Trecho do nome da cidade/estado/UF para filtrar (opcional).</param>
    Task<List<ListarCidadesDTO>> ListarCidadesAsync(
        string? uf = null,
        string? termo = null,
        CancellationToken cancellationToken = default);
}
