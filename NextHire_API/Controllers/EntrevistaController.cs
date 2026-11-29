using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.EntrevistaDTO;
using NextHire_API.DTOs.Setor_OcupacaoDTOs; 
using NextHire_API.Exceptions;

namespace NextHire_API.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class EntrevistaController : ControllerBase
    {
        private readonly EntrevistaService _service;

        public EntrevistaController(EntrevistaService service)
        {
            _service = service;
        }

        /// <summary>
        /// Lista todas as entrevistas cadastradas ordenadas por data de início.
        /// </summary>
        /// <returns>Lista completa de entrevistas com seus respectivos candidatos e informações complementares.</returns>
        /// <response code="200">Retorna a lista de entrevistas (pode ser vazia caso não haja registros).</response>
        /// <response code="400">Erro de regra de negócio ao consultar as entrevistas.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> Listar()
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.Listar();
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Filtra entrevistas pelo status ativo/inativo.
        /// </summary>
        /// <param name="status">Define o filtro: <c>true</c> para entrevistas ativas, <c>false</c> para inativas.</param>
        /// <returns>Lista de entrevistas que correspondem ao status informado.</returns>
        /// <response code="200">Retorna as entrevistas filtradas pelo status.</response>
        /// <response code="404">Nenhuma entrevista encontrada para o status informado.</response>
        [HttpGet("status")]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> ListarPorStatus([FromQuery] bool status)
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.ListarPorStatus(status);
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return NotFound(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Lista todas as entrevistas filtradas pelo nome do tipo de entrevista.
        /// </summary>
        /// <param name="nome">Nome exato do tipo de entrevista (ex.: "Técnica", "RH").</param>
        /// <returns>Lista de entrevistas pertencentes ao tipo informado.</returns>
        /// <response code="200">Retorna as entrevistas do tipo especificado.</response>
        /// <response code="404">Tipo de entrevista informado não existe.</response>
        [HttpGet("tipo/{nome}")]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> BuscarPorTipoEntrevista(string nome)
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.BuscarPorTipoEntrevista(nome);
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return NotFound(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Lista todas as entrevistas agendadas para a data atual.
        /// </summary>
        /// <returns>Lista de entrevistas cujo horário de início ocorre no dia de hoje.</returns>
        /// <response code="200">Retorna as entrevistas agendadas para hoje.</response>
        /// <response code="400">Erro de regra de negócio ao consultar as entrevistas do dia.</response>
        [HttpGet("hoje")]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> EntrevistasHoje()
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.EntrevistasHoje();
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Busca todas as entrevistas vinculadas a um candidato específico.
        /// </summary>
        /// <param name="candidatoId">ID do usuário candidato (deve ser maior que zero).</param>
        /// <returns>Lista de entrevistas nas quais o candidato está inscrito.</returns>
        /// <response code="200">Retorna as entrevistas do candidato.</response>
        /// <response code="400">ID do candidato inválido.</response>
        [HttpGet("candidato/{candidatoId:int}")]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> BuscarPorCandidato(int candidatoId)
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.BuscarPorCandidato(candidatoId);
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Busca os detalhes de uma entrevista pelo seu ID.
        /// </summary>
        /// <param name="id">ID da entrevista.</param>
        /// <returns>Dados completos da entrevista e candidatos vinculados.</returns>
        /// <response code="200">Retorna a entrevista encontrada.</response>
        /// <response code="404">Entrevista não encontrada ou ID inválido.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<LerEntrevistaDTO>> BuscarPorId(int id)
        {
            try
            {
                LerEntrevistaDTO entrevista = await _service.BuscarPorId(id);
                return Ok(entrevista);
            }
            catch (DomainException ex)
            {
                return NotFound(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Cria uma nova entrevista e vincula os candidatos informados.
        /// </summary>
        /// <remarks>
        /// O campo <c>isOnce</c> é calculado automaticamente: <c>true</c> quando há até 1 candidato vinculado e <c>false</c> para entrevistas em grupo (2 ou mais candidatos).
        /// A data de encerramento deve ser posterior à data de início.
        /// </remarks>
        /// <param name="dto">Dados para criação da entrevista (título, datas, processo seletivo, tipo, link opcional e IDs dos candidatos).</param>
        /// <returns>Entrevista recém-criada com o cabeçalho Location apontando para o recurso.</returns>
        /// <response code="201">Entrevista criada com sucesso.</response>
        /// <response code="400">Dados inválidos, datas inconsistentes ou algum candidato não encontrado.</response>
        [HttpPost]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<LerEntrevistaDTO>> AdicionarEntrevista([FromBody] CriarEntrevistaDTO dto)
        {
            try
            {
                LerEntrevistaDTO criada = await _service.AdicionarEntrevista(dto);
                return CreatedAtAction(nameof(BuscarPorId), new { id = criada.entrevistaId }, criada);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Substitui o candidato vinculado a uma entrevista existente.
        /// </summary>
        /// <remarks>
        /// Remove o(s) vínculo(s) anterior(es) da entrevista, associa o novo candidato informado e recalcula automaticamente o campo <c>isOnce</c>.
        /// </remarks>
        /// <param name="entrevistaId">ID da entrevista a ser atualizada.</param>
        /// <param name="candidatoId">ID do novo candidato a ser vinculado.</param>
        /// <returns>Entrevista atualizada com o novo candidato.</returns>
        /// <response code="200">Candidato atualizado na entrevista com sucesso.</response>
        /// <response code="400">IDs inválidos ou entrevista/candidato não encontrado.</response>
        [HttpPatch("{entrevistaId:int}/candidato/{candidatoId:int}")]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<LerEntrevistaDTO>> AtualizarCandidatoNaEntrevista(int entrevistaId, int candidatoId)
        {
            try
            {
                LerEntrevistaDTO atualizada = await _service.AtualizarCandidatoNaEntrevista(entrevistaId, candidatoId);
                return Ok(atualizada);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Reagenda a data/hora de início e encerramento de uma entrevista.
        /// </summary>
        /// <remarks>
        /// A data/hora de encerramento deve ser estritamente maior que a data/hora de início.
        /// </remarks>
        /// <param name="entrevistaId">ID da entrevista a ser reagendada.</param>
        /// <param name="dto">Novas datas de início e encerramento.</param>
        /// <returns>Entrevista com os horários atualizados.</returns>
        /// <response code="200">Datas atualizadas com sucesso.</response>
        /// <response code="400">ID inválido, entrevista não encontrada ou intervalo de datas inválido.</response>
        [HttpPatch("{entrevistaId:int}/data")]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<LerEntrevistaDTO>> AtualizarDataDaEntrevista(
            int entrevistaId,
            [FromBody] AtualizarDataEntrevistaDTO dto)
        {
            try
            {
                LerEntrevistaDTO atualizada = await _service.AtualizarDataDaEntrevista(
                    entrevistaId,
                    dto.dataInicio,
                    dto.dataEncerra);

                return Ok(atualizada);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Remove permanentemente uma entrevista e seus vínculos.
        /// </summary>
        /// <param name="id">ID da entrevista a ser removida.</param>
        /// <returns>Dados da entrevista removida.</returns>
        /// <response code="200">Entrevista removida com sucesso.</response>
        /// <response code="404">Entrevista não encontrada ou ID inválido.</response>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<LerEntrevistaDTO>> RemoverEntrevista(int id)
        {
            try
            {
                LerEntrevistaDTO removida = await _service.RemoverEntrevista(id);
                return Ok(removida);
            }
            catch (DomainException ex)
            {
                return NotFound(new { mensagem = ex.Message });
            }
        }
    }
}