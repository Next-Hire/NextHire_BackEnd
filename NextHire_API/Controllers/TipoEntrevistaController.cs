using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.TipoEntrevistaDTO;
using NextHire_API.Exceptions;

namespace NextHire_API.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
public class TipoEntrevistaController : ControllerBase
{
  private readonly TipoEntrevistaService _service;
  public TipoEntrevistaController(TipoEntrevistaService service) => _service = service;


  
  [HttpGet]
  [AllowAnonymous]
  public async Task<ActionResult<List<ListarTipoEntrevista>>> Listar()
  {
    List<ListarTipoEntrevista> e = await _service.Listar();
    if (e.Count == 0 || e == null)
        return NotFound(e);
    
    return Ok(e);
  }

  [HttpGet("nome/{nome}")]
  [AllowAnonymous]
  public async Task<ActionResult<ListarTipoEntrevista>> BuscarPorNome(string nome)
  {
      try
      {
        ListarTipoEntrevista tipoEntr = await _service.BuscarPorTipo(nome);
        return Ok(tipoEntr);
      }
      catch (DomainException e)
      {
        return NotFound(e.Message);
      }
      
      
  }
}