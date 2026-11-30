using Google;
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
        /// Lista todas as entrevistas cadastradas ordenadas por data de início.
        /// </summary>
        /// <returns>Lista completa de entrevistas com seus respectivos candidatos e informações complementares.</returns>
        /// <response code="200">Retorna a lista de entrevistas (pode ser vazia caso não haja registros).</response>
        /// <response code="400">Erro de regra de negócio ao consultar as entrevistas.</response>
        [HttpGet("resumida")]
        [ProducesResponseType(typeof(List<LerEntrevistaDTO_Resumida>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<LerEntrevistaDTO_Resumida>>> ListagemResumida()
        {
            try
            {
                List<LerEntrevistaDTO_Resumida> entrevistas = await _service.ListagemResumida();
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
                string link = await _service.GerarLink(dto.titulo, dto.inicio, dto.fim);
                return Ok(link);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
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