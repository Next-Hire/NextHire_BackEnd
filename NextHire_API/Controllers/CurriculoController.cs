using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using NextHire_API.Applications.S3;
using NextHire_API.DTOs.CurriculoAWS;
using NextHire_API.Exceptions;

namespace NextHire_API.Controllers
{
    /// <summary>Endpoints responsáveis pelo gerenciamento, extração por IA e armazenamento de currículos na AWS S3.</summary>
    [Route("api/v1/[controller]")]
    [ApiController]
    public class CurriculoController : ControllerBase
    {
        private readonly CurriculoService _curriculoService;
        private readonly GroqCurriculoService _groqService;

        public CurriculoController(CurriculoService curriculoService, GroqCurriculoService groqService)
        {
            _curriculoService = curriculoService;
            _groqService = groqService;
        }

        // =========================================================================
        // CONSULTAS
        // =========================================================================

        /// <summary>Lista todos os currículos convertidos cadastrados no sistema.</summary>
        /// <returns>Lista de currículos vinculados aos respectivos candidatos.</returns>
        [HttpGet("Listagem")]
        [SwaggerOperation(
            Summary = "Lista todos os currículos",
            Description = "Retorna a listagem completa dos currículos convertidos e armazenados na base."
        )]
        [SwaggerResponse(200, "Currículos listados com sucesso.", typeof(List<LerCurriculoCandidatoDTO>))]
        [SwaggerResponse(404, "Nenhum currículo encontrado.")]
        public async Task<ActionResult<List<LerCurriculoCandidatoDTO>>> Listagem()
        {
            try
            {
                return Ok(await _curriculoService.Listar());
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>Busca o currículo convertido de um candidato específico.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <returns>Dados estruturados do currículo do candidato.</returns>
        [HttpGet("buscarPorCandidatoId/{candidatoId:int}")]
        [SwaggerOperation(
            Summary = "Busca currículo por ID do candidato",
            Description = "Retorna o currículo convertido em JSON vinculado ao ID do candidato informado."
        )]
        [SwaggerResponse(200, "Currículo encontrado com sucesso.", typeof(LerCurriculoCandidatoDTO))]
        [SwaggerResponse(404, "Currículo não encontrado para o candidato informado.")]
        public async Task<ActionResult<LerCurriculoCandidatoDTO>> ListarPorCandidatoId(int candidatoId)
        {
            try
            {
                return Ok(await _curriculoService.BuscarPorCandidatoId(candidatoId));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // =========================================================================
        // AWS S3 (VISUALIZAÇÃO, DOWNLOAD E UPLOAD AVULSO)
        // =========================================================================

        /// <summary>Gera uma URL pré-assinada para visualização direta de um objeto no bucket S3.</summary>
        /// <param name="nomeObjeto">Chave (key) do arquivo armazenado na AWS S3.</param>
        /// <returns>URL temporária com disposição inline para visualização no navegador.</returns>
        [HttpGet("GerarLinkPelaAWS")]
        [SwaggerOperation(
            Summary = "Gera link de visualização pela chave S3",
            Description = "Cria uma URL temporária pré-assinada (inline) a partir da chave do objeto no Amazon S3."
        )]
        [SwaggerResponse(200, "Link de visualização gerado com sucesso.", typeof(string))]
        [SwaggerResponse(404, "Arquivo não encontrado ou chave inválida.")]
        public async Task<ActionResult<string>> ObterCurriculo(string nomeObjeto)
        {
            try
            {
                return Ok(await _curriculoService.GerarLinkVisualizacaoCurriculo(nomeObjeto));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>Gera uma URL temporária para abrir o currículo do candidato diretamente no navegador.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <returns>URL pré-assinada do S3 configurada para exibição inline.</returns>
        [HttpGet("VisualizarCurriculo/candidato/{candidatoId:int}")]
        [SwaggerOperation(
            Summary = "Gera link de visualização por ID do candidato",
            Description = "Localiza o arquivo original do candidato no Amazon S3 e retorna uma URL temporária para visualização no navegador."
        )]
        [SwaggerResponse(200, "Link de visualização gerado com sucesso.", typeof(string))]
        [SwaggerResponse(404, "Currículo ou arquivo na AWS não encontrado para este candidato.")]
        public async Task<ActionResult<string>> VisualizarCurriculoPorCandidato(int candidatoId)
        {
            try
            {
                return Ok(await _curriculoService.GerarLinkVisualizacaoPorCandidatoId(candidatoId));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>Gera uma URL temporária que força o download do arquivo original do currículo.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <returns>URL pré-assinada do S3 com cabeçalho Content-Disposition attachment.</returns>
        [HttpGet("BaixarCurriculo/candidato/{candidatoId:int}")]
        [SwaggerOperation(
            Summary = "Gera link de download do currículo do candidato",
            Description = "Localiza o arquivo original do candidato no Amazon S3 e retorna uma URL pré-assinada que inicia o download direto no navegador."
        )]
        [SwaggerResponse(200, "Link de download gerado com sucesso.", typeof(string))]
        [SwaggerResponse(404, "Currículo ou arquivo na AWS não encontrado para este candidato.")]
        public async Task<ActionResult<string>> BaixarCurriculoPorCandidato(int candidatoId)
        {
            try
            {
                return Ok(await _curriculoService.GerarLinkDownloadPorCandidatoId(candidatoId));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>Realiza apenas o envio do arquivo de currículo para o bucket Amazon S3.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <param name="file">Arquivo do currículo (PDF, PNG ou JPEG).</param>
        /// <returns>Chave (key) gerada no bucket S3.</returns>
        [HttpPost("upload/aws/{candidatoId:int}")]
        [SwaggerOperation(
            Summary = "Faz upload avulso do currículo para o S3",
            Description = "Envia o arquivo (PDF, PNG ou JPEG) para o bucket Amazon S3 organizado pelo ID e nome normalizado do candidato."
        )]
        [SwaggerResponse(200, "Arquivo enviado com sucesso para o S3.", typeof(string))]
        [SwaggerResponse(400, "Arquivo inválido, formato não suportado ou candidato não encontrado.")]
        public async Task<ActionResult<string>> UploadCurriculo(int candidatoId, IFormFile file)
        {
            try
            {
                return Ok(await _curriculoService.UploadCurriculoAsync(candidatoId, file));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // =========================================================================
        // CRIAÇÃO, EXTRAÇÃO IA E REMOÇÃO
        // =========================================================================

        /// <summary>Cadastra o currículo a partir de um JSON estruturado e sincroniza o perfil do candidato.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <param name="criarDTO">Objeto contendo o JSON estruturado do currículo.</param>
        /// <returns>Registro do currículo criado com a URL de consulta.</returns>
        [HttpPost("CriarCurriculoCandidato/candidato/{candidatoId:int}/json")]
        [SwaggerOperation(
            Summary = "Cadastra currículo via JSON",
            Description = "Salva o currículo estruturado em JSON e sincroniza automaticamente resumo, situação profissional, formação acadêmica, idiomas, contatos e habilidades em informacao_candidato."
        )]
        [SwaggerResponse(201, "Currículo cadastrado e sincronizado com sucesso.", typeof(LerCurriculoCandidatoDTO))]
        [SwaggerResponse(400, "Dados inválidos, usuário não é candidato ou já possui currículo cadastrado.")]
        public async Task<ActionResult<LerCurriculoCandidatoDTO>> CriarPorJson(int candidatoId, [FromBody] CriarCurriculoDTO criarDTO)
        {
            try
            {
                var criado = await _curriculoService.AdicionarCurriculoJSON(candidatoId, criarDTO);
                return CreatedAtAction(nameof(ListarPorCandidatoId), new { candidatoId }, criado);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Extrai dados do currículo via IA (Groq), salva o arquivo no S3 e sincroniza o perfil do candidato.</summary>
        /// <param name="candidatoId">ID do usuário candidato.</param>
        /// <param name="criarDTO">Arquivo de currículo (PDF, PNG ou JPEG).</param>
        /// <returns>Registro do currículo extraído e salvo com a URL de consulta.</returns>
        [HttpPost("CriarCurriculoCandidato/candidato/{candidatoId:int}/arquivo")]
        [SwaggerOperation(
            Summary = "Cadastra currículo via arquivo (PDF/Imagem)",
            Description = "Extrai os dados estruturados via Groq, envia o arquivo original para o Amazon S3, salva em curriculo_candidato e preenche informacao_candidato."
        )]
        [SwaggerResponse(201, "Currículo processado, armazenado e sincronizado com sucesso.", typeof(LerCurriculoCandidatoDTO))]
        [SwaggerResponse(400, "Arquivo inválido, erro na extração ou candidato já possui currículo.")]
        public async Task<ActionResult<LerCurriculoCandidatoDTO>> CriarPorArquivo(int candidatoId, IFormFile criarDTO)
        {
            try
            {
                var criado = await _curriculoService.AdicionarCurriculoArquivo(candidatoId, criarDTO);
                return CreatedAtAction(nameof(ListarPorCandidatoId), new { candidatoId }, criado);
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Extrai os dados de um currículo via Groq sem persistir no banco ou no S3.</summary>
        /// <param name="file">Arquivo de currículo (PDF, PNG ou JPEG).</param>
        /// <returns>Objeto JSON extraído pela IA para pré-visualização.</returns>
        [HttpPost("curriculo/gerarJSON")]
        [SwaggerOperation(
            Summary = "Converte arquivo de currículo em JSON (sem salvar)",
            Description = "Envia o arquivo para a API da Groq e retorna os dados extraídos em JSON estruturado, útil para pré-visualização antes do cadastro."
        )]
        [SwaggerResponse(200, "Dados extraídos com sucesso.", typeof(CurriculoDTO))]
        [SwaggerResponse(400, "Nenhum arquivo enviado ou formato não suportado.")]
        [SwaggerResponse(500, "Erro interno ao processar o currículo na Groq.")]
        public async Task<ActionResult<CurriculoDTO?>> ConverterCurriculoPorArquivo(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Nenhum arquivo foi enviado.");

            try
            {
                return Ok(await _groqService.ExtrairCurriculoArquivoAsync(file));
            }
            catch (DomainException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>Remove o registro de currículo convertido do banco de dados.</summary>
        /// <param name="curriculoId">ID do registro de currículo.</param>
        /// <returns>Dados do currículo removido.</returns>
        [HttpDelete("{curriculoId:int}")]
        [SwaggerOperation(
            Summary = "Remove um currículo pelo ID",
            Description = "Exclui o registro de currículo convertido da base de dados."
        )]
        [SwaggerResponse(200, "Currículo removido com sucesso.", typeof(LerCurriculoCandidatoDTO))]
        [SwaggerResponse(404, "Currículo não encontrado.")]
        public async Task<ActionResult<LerCurriculoCandidatoDTO>> Remover(int curriculoId)
        {
            try
            {
                return Ok(await _curriculoService.RemoverCurriculo(curriculoId));
            }
            catch (DomainException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}