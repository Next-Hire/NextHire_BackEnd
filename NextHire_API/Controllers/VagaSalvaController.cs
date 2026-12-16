using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.VagaDTO;
using NextHire_API.Exceptions;
using Swashbuckle.AspNetCore.Annotations;

namespace NextHire_API.Controllers
{
    /// <summary>Endpoints de vagas salvas: gerenciamento de vagas favoritadas pelos candidatos.</summary>
    [Route("api/v1/[controller]")]
    [ApiController]
    [Authorize(Roles = "Candidato")]
    public class VagaSalvaController : ControllerBase
    {
        private readonly VagaSalvaService _service;

        public VagaSalvaController(VagaSalvaService service)
        {
            _service = service;
        }

        /// <summary>Salva uma vaga nos favoritos do candidato.</summary>
        /// <param name="candidatoId">ID do candidato que está favoritando a vaga.</param>
        /// <param name="vagaId">ID da vaga a ser salva nos favoritos.</param>
        /// <returns>Mensagem de confirmação do salvamento da vaga.</returns>
        [HttpPost("Salvar/candidato/{candidatoId}/vaga/{vagaId}")]
        [SwaggerOperation(
            Summary = "Salva uma vaga nos favoritos do candidato",
            Description = "Registra a vaga informada na lista de favoritos do candidato sem efetuar candidatura. Requer perfil de Candidato.")]
        [SwaggerResponse(201, "Vaga salva com sucesso.")]
        [SwaggerResponse(400, "Dados inválidos, candidato/vaga inexistente ou vaga já salva nos favoritos.")]
        public async Task<ActionResult> SalvarVaga(int candidatoId, int vagaId)
        {
            try
            {
                await _service.SalvarVaga(candidatoId, vagaId);
                return StatusCode(201, "Vaga salva com sucesso.");
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Remove uma vaga dos favoritos do candidato.</summary>
        /// <param name="candidatoId">ID do candidato dono da lista de favoritos.</param>
        /// <param name="vagaId">ID da vaga a ser removida dos favoritos.</param>
        /// <returns>Mensagem de confirmação da remoção da vaga.</returns>
        [HttpDelete("Remover/candidato/{candidatoId}/vaga/{vagaId}")]
        [SwaggerOperation(
            Summary = "Remove uma vaga dos favoritos do candidato",
            Description = "Exclui a vaga informada da lista de favoritos do candidato. Requer perfil de Candidato.")]
        [SwaggerResponse(200, "Vaga removida dos favoritos.")]
        [SwaggerResponse(400, "Dados inválidos para candidato ou vaga.")]
        public async Task<ActionResult> RemoverVagaSalva(int candidatoId, int vagaId)
        {
            try
            {
                await _service.RemoverVagaSalva(candidatoId, vagaId);
                return Ok("Vaga removida dos favoritos.");
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Lista as vagas favoritadas por um candidato.</summary>
        /// <param name="candidatoId">ID do candidato cujas vagas salvas serão listadas.</param>
        /// <returns>Lista de vagas favoritadas pelo candidato informado.</returns>
        [HttpGet("VagasSalvasPorCandidatoId/{candidatoId}")]
        [SwaggerOperation(
            Summary = "Lista as vagas favoritadas por um candidato",
            Description = "Retorna todas as vagas salvas nos favoritos do candidato informado. Requer perfil de Candidato.")]
        [SwaggerResponse(200, "Vagas salvas listadas com sucesso.", typeof(List<ListarVagaDto>))]
        [SwaggerResponse(404, "Candidato não encontrado ou nenhuma vaga salva registrada.")]
        public async Task<ActionResult<List<ListarVagaDto>>> ListarVagasSalvasPorCandidatoId(int candidatoId)
        {
            try
            {
                return Ok(await _service.ListarVagasSalvasPorCandidatoId(candidatoId));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}