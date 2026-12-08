using Microsoft.AspNetCore.Mvc;
using NextHire_API.Domains;
using NextHire_API.DTOs.QuestionarioCandidatoDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
public class RespostasCandidatoController : ControllerBase
{

    private readonly IRespostasCandidatoRepository _respostaRepository;

    public RespostasCandidatoController(IRespostasCandidatoRepository respostaRepository)
    {
        _respostaRepository = respostaRepository;
    }
    // GET
    [HttpGet("candidato/{candidatoId:int}/processoSeletivo/{processoId:int}")]
    public async Task<IActionResult> ListarRespostasQuestionario(
        int candidatoId,
        int processoId,
        [FromQuery] ClassificacaoQuestaoEnum? classificacao = null)
    {
        try
        {
        var resultado = await _respostaRepository.ListarRespostasPorProcessoAsync(candidatoId, processoId, classificacao);
        if (resultado == null)
            return NotFound("Nenhuma resposta encontrada para este candidato nesta vaga");
        return Ok(resultado);
        }
        catch (DomainException e)
        {
            return NotFound(e.Message);
        }
 
    }
    
}