using Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.EntrevistaDTO;
using NextHire_API.DTOs.SetorOcupacaoDTOs; 
using NextHire_API.Exceptions;
using NextHire_API.Applications.Pagination;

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

        // GET: api/Entrevista
        [HttpGet]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> Listar([FromQuery] int? pagina, [FromQuery] int? tamanhoPagina)
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas = await _service.Listar();
                return Ok(entrevistas.Paginar(pagina, tamanhoPagina));
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }

        /// <summary>
        /// Lista todas as entrevistas cadastradas ordenadas por data de início.
        /// </summary>
        /// <returns>Lista completa de entrevistas com seus respectivos candidatos e informações complementares.</returns>
        /// <response code="200">Retorna a lista de entrevistas (pode ser vazia caso não haja registros).</response>
        /// <response code="400">Erro de regra de negócio ao consultar as entrevistas.</response>
        [HttpGet("resumida")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO_Resumida3>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO_Resumida3>>> ListagemResumida()
        {
            try
            {
                List<LerEntrevistaDTO_Resumida3> entrevistas = await _service.ListagemResumida();
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }
        
        /// <summary>
        /// Lista todas as entrevistas cadastradas ordenadas por data de início.
        /// </summary>
        /// <returns>Lista completa de entrevistas com seus respectivos candidatos e informações complementares.</returns>
        /// <response code="200">Retorna a lista de entrevistas (pode ser vazia caso não haja registros).</response>
        /// <response code="400">Erro de regra de negócio ao consultar as entrevistas.</response>
        [HttpGet("empresa/{id}/resumida")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO_Resumida3>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO_Resumida3>>> ListagemPorEmpresa(int empresaId)
        {
            try
            {
                List<LerEntrevistaDTO_Resumida3> entrevistas = await _service.ListagemPorEmpresa(empresaId);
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
        [AllowAnonymous]
        public async Task<ActionResult<List<LerEntrevistaDTO>>> ListarPorStatus(bool status)
        {
            try
            {
                List<LerEntrevistaDTO> entrevistas =
                    await _service.ListarPorStatus(status);
                return Ok(entrevistas);
            }
            catch (DomainException ex)
            {
                return NotFound(new { mensagem = ex.Message });
            }
        }

        // GET: api/Entrevista/hoje
        [HttpGet("hoje")]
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

        // GET: api/Entrevista/candidato/5
        [HttpGet("candidato/{candidatoId:int}")]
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

        // GET: api/Entrevista/5
        [HttpGet("{id:int}")]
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
        /// Cadastra uma nova entrevista, herda automaticamente os gestores da vaga e gera o link do Google Meet quando não informado.
        /// </summary>
        /// <remarks>
        /// Valida a existência do processo seletivo, do tipo de entrevista e dos candidatos informados antes de chamar a API do Google.
        /// Caso o campo <c>linkEntrevista</c> seja enviado nulo ou vazio, o sistema cria o evento no Google Calendar
        /// e vincula automaticamente o link gerado do Google Meet. Os gestores são herdados da vaga associada ao processo seletivo.
        ///
        /// Exemplo de requisição (gerando link automaticamente):
        ///
        ///     POST /api/entrevista
        ///     {
        ///         "tituloEntrevista": "Entrevista Técnica - Dev Back-end",
        ///         "dataInicio": "2026-12-05T14:00:00",
        ///         "dataEncerra": "2026-12-05T15:00:00",
        ///         "processoSeletivoId": 3,
        ///         "tipoEntrevistaId": 1,
        ///         "linkEntrevista": null,
        ///         "candidatosIds": [12]
        ///     }
        ///
        /// </remarks>
        /// <param name="dto">Dados da entrevista, incluindo título, período, vínculos e lista de IDs dos candidatos.</param>
        /// <returns>Os dados completos da entrevista recém-criada (<see cref="LerEntrevistaDTO"/>), já com gestores e link do Meet.</returns>
        /// <response code="201">Entrevista cadastrada com sucesso. Retorna o DTO completo da entrevista criada.</response>
        /// <response code="400">Dados inválidos (título vazio, horários inconsistentes ou IDs de processo seletivo, tipo ou candidatos inexistentes).</response>
        /// <response code="502">Falha na comunicação com a Google Calendar API ao tentar gerar o link do Google Meet.</response>
        [HttpPost]
        [ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status502BadGateway)]
        public async Task<ActionResult<LerEntrevistaDTO>> AdicionarEntrevista([FromBody] CriarEntrevistaDTO dto)
        {
            try
            {
                LerEntrevistaDTO criada = await _service.AdicionarEntrevistaViaProcesso(dto);
                return CreatedAtAction(nameof(BuscarPorId), new { id = criada.entrevistaId }, criada);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }

            catch (GoogleApiException ex)
            {
                return StatusCode
                (StatusCodes.Status502BadGateway, $"erro ao gerar link btw: " +
                                                  $"{ex.Error?.Message ?? ex.Message}");
            }

            catch (Google.Apis.Auth.OAuth2.Responses.TokenResponseException ex)
            {
                return StatusCode
                (StatusCodes.Status502BadGateway, $"Agora é erro de OAUTH do token_refresh: " +
                                                  $"{ex.Error?.ErrorDescription ?? ex.Message}");
            }
        }
        
        /// <summary>
        /// Cria um evento no Google Calendar e gera automaticamente um link de reunião no Google Meet.
        /// </summary>
        /// <remarks>
        /// Utiliza a integração OAuth 2.0 com a Google Calendar API para agendar o evento na agenda principal
        /// configurada nas variáveis de ambiente e retornar a URL da videoconferência gerada.
        ///
        /// Exemplo de requisição:
        ///
        ///     POST /api/entrevista/gerar-link
        ///     {
        ///         "titulo": "Entrevista Técnica - Dev Back-end",
        ///         "inicio": "2026-12-05T14:00:00",
        ///         "fim": "2026-12-05T15:00:00"
        ///     }
        ///
        /// Exemplo de resposta (200 OK):
        ///
        ///     {
        ///         "link": "https://meet.google.com/abc-defg-hij"
        ///     }
        ///
        /// </remarks>
        /// <param name="dto">Objeto contendo o título da entrevista e as datas/horas de início e encerramento.</param>
        /// <returns>Objeto JSON contendo a propriedade <c>link</c> com a URL gerada do Google Meet.</returns>
        /// <response code="200">Evento criado no Google Calendar e link do Google Meet retornado com sucesso.</response>
        /// <response code="400">Dados inválidos (título vazio, data de fim menor ou igual à de início) ou falha de configuração/retorno da integração com o Google.</response>
        [HttpPost("gerar-link")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> GerarLink([FromBody] CriarLinkEntrevistaDTO dto)
        {
            try
            {
                string link = await _service.GerarLink(dto.titulo, dto.inicio, dto.fim, dto.emailParticipantes);
                return Ok(link);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PATCH: api/Entrevista/5/candidato/10
        [HttpPatch("{entrevistaId:int}/candidato/{candidatoId:int}")]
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

        // PATCH: api/Entrevista/5/data
        [HttpPatch("{entrevistaId:int}/data")]
        public async Task<ActionResult<LerEntrevistaDTO>> AtualizarDataDaEntrevista(
            int entrevistaId,
            [FromBody] AtualizarDataEntrevistaDTO dto)
        {
            try
            {
                LerEntrevistaDTO atualizada = await _service.AtualizarDataDaEntrevista(
                    entrevistaId,
                    dto.dataInicio,
                    dto.dataEncerra
                    );

                return Ok(atualizada);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }
        
        /// <summary>
/// Atualiza a lista de gestores (entrevistadores) vinculados a uma entrevista específica.
/// </summary>
/// <remarks>
/// Substitui os gestores atuais da entrevista pelos IDs informados, sem alterar os gestores padrão da vaga
/// nem afetar entrevistas já realizadas. Indicado para casos de substituição, férias, troca de cargo ou
/// desligamento de um gestor.
///
/// Exemplo de requisição:
///
///     PATCH /api/entrevista/5/gestores
///     {
///         "gestoresIds": [4, 20]
///     }
///
/// </remarks>
/// <param name="entrevistaId">ID da entrevista que terá os gestores atualizados.</param>
/// <param name="dto">Objeto contendo a nova lista de IDs dos gestores a serem vinculados à entrevista.</param>
/// <returns>Os dados completos e atualizados da entrevista (<see cref="LerEntrevistaDTO"/>).</returns>
/// <response code="200">Gestores atualizados com sucesso. Retorna a entrevista já com a nova lista de gestores.</response>
/// <response code="400">A lista de gestores está vazia ou contém IDs inválidos/que não pertencem a usuários do tipo Gestor.</response>
/// <response code="404">Nenhuma entrevista foi encontrada com o ID informado.</response>
[HttpPatch("{entrevistaId:int}/gestores")]
[ProducesResponseType(typeof(LerEntrevistaDTO), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
public async Task<ActionResult<LerEntrevistaDTO>> AtualizarGestores(
    int entrevistaId,
    [FromBody] AtualizarGestoresEntrevistaDTO dto)
{
    try
    {
        // Valida os IDs recebidos e substitui os gestores vinculados à entrevista na camada de serviço
        LerEntrevistaDTO? entrevistaAtualizada = await _service.AtualizarGestores(entrevistaId, dto);

        // Retorna 404 caso o entrevistaId informado não corresponda a nenhum registro
        if (entrevistaAtualizada == null)
            return NotFound("Entrevista não encontrada.");

        // Retorna 200 OK com o DTO atualizado contendo os novos gestores
        return Ok(entrevistaAtualizada);
    }
    catch (ArgumentException ex)
    {
        // Retorna 400 Bad Request para regras de validação (lista vazia ou IDs que não são gestores)
        return BadRequest(ex.Message);
    }
}

        // DELETE: api/Entrevista/5
        [HttpDelete("{id:int}")]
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