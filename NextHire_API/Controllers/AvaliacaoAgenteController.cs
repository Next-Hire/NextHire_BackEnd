using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.Exceptions;

namespace NextHire_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AvaliacaoAgenteController : ControllerBase
{
    private readonly AvaliacaoAgenteService _service;

    public AvaliacaoAgenteController(AvaliacaoAgenteService service)
    {
        _service = service;
    }

    [HttpPost("vaga/{vagaId}/candidato/{candidatoId}")]
    public async Task<IActionResult> AvaliarCandidatura(int vagaId, int candidatoId)
    {
        try
        {
            var resultado = await _service.AvaliarCandidatura(vagaId, candidatoId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }
    
    
    [HttpPost("vaga/{vagaId:int}/avaliar-pendentes")]
    public async Task<IActionResult> AvaliarPendentes(int vagaId)
    {
        var avaliadas = await _service.AvaliarPendentesPorVaga(vagaId);
        return Ok(new
        {
            vagaId,
            totalAvaliadasAgora = avaliadas.Count,
            avaliacoes = avaliadas
        });
    }

    [HttpPost("curriculo/{curriculoId}/vaga/{vagaId}")]
    public async Task<IActionResult> AvaliarPorCurriculo(int curriculoId, int vagaId)
    {
        try
        {
            var resultado = await _service.AvaliarCandidaturaPorCurriculo(curriculoId, vagaId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpGet("vaga/{vagaId}/candidato/{candidatoId}")]
    public async Task<IActionResult> Buscar(int vagaId, int candidatoId)
    {
        try
        {
            var resultado = await _service.Buscar(vagaId, candidatoId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpGet("vaga/{vagaId}")]
    public async Task<IActionResult> ListarPorVaga(int vagaId)
    {
        try
        {
            var resultado = await _service.ListarPorVaga(vagaId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }
}