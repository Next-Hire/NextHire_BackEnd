using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.DTOs.LocalidadeDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Controllers
{
    /// <summary>Endpoints de estados e cidades (municipios) via API de localidades do IBGE.</summary>
    [Route("api/v1/[controller]")]
    [ApiController]
    public class LocalidadeController : ControllerBase
    {
        private readonly IIbgeLocalidadeClient _ibge;

        public LocalidadeController(IIbgeLocalidadeClient ibge)
        {
            _ibge = ibge;
        }

        /// <summary>Lista as 27 UFs do IBGE.</summary>
        [HttpGet("estados")]
        [AllowAnonymous]
        public async Task<ActionResult<List<ListarEstadosDTO>>> ListarEstados(CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _ibge.ListarEstadosAsync(cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Lista os municipios do IBGE. Pode filtrar por UF (ex.: SP) e por termo
        /// (trecho do nome da cidade, do estado ou da sigla).
        /// </summary>
        [HttpGet("cidades")]
        [AllowAnonymous]
        public async Task<ActionResult<List<ListarCidadesDTO>>> ListarCidades(
            [FromQuery] string? uf,
            [FromQuery] string? termo,
            CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _ibge.ListarCidadesAsync(uf, termo, cancellationToken));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
