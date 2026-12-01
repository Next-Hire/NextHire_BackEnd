using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.TipoEntrevistaDTO;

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
}