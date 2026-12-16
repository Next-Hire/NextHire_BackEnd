namespace NextHire_API.DTOs.LocalidadeDTO;

/// <summary>Estado (UF) retornado pela API de localidades do IBGE.</summary>
public class ListarEstadosDTO
{
    public int Id { get; set; }

    public string Sigla { get; set; } = string.Empty;

    public string Nome { get; set; } = string.Empty;
}
