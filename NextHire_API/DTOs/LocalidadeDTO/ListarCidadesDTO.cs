namespace NextHire_API.DTOs.LocalidadeDTO;

/// <summary>Municipio (cidade) retornado pela API de localidades do IBGE.</summary>
public class ListarCidadesDTO
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    /// <summary>Sigla da UF (ex.: SP).</summary>
    public string Uf { get; set; } = string.Empty;

    /// <summary>Nome do estado (ex.: Sao Paulo).</summary>
    public string Estado { get; set; } = string.Empty;
}
