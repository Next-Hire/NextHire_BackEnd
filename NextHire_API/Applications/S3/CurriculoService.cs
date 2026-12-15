using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using NextHire_API.Applications.Convertions;
using NextHire_API.Applications.Convertions.DomainToDto;
using NextHire_API.Applications.Convertions.DomainToDTO;
using NextHire_API.Domains;
using NextHire_API.DTOs.CurriculoAWS;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;
using NextHireAPI.Interfaces;

namespace NextHire_API.Applications.S3
{
    public class CurriculoService
    {
        private readonly IAmazonS3 _s3Client;
        private readonly ICurriculoCandidatoRepository _rep;
        private readonly IInformacaoCandidatoRepository _curriculoInfoCan;
        private readonly GroqCurriculoService _groqService;

        private readonly string _nomeBucket;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly HashSet<string> _tiposPermitidos = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "image/png",
            "image/jpeg"
        };

        private static readonly HashSet<string> _extensoesPermitidas = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".png",
            ".jpeg",
            ".jpg"
        };

        public CurriculoService(
            ICurriculoCandidatoRepository rep,
            GroqCurriculoService groqService,
            IInformacaoCandidatoRepository curriculoInfoCan)
        {
            var accessKeyId = Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID");
            var secretKey = Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY");
            var sessionToken = Environment.GetEnvironmentVariable("AWS_SESSION_TOKEN");
            var regionName = Environment.GetEnvironmentVariable("AWS_REGION");
            _nomeBucket = Environment.GetEnvironmentVariable("bucket_name")
                ?? throw new DomainException("Nome do bucket AWS não configurado.");

            var regiao = RegionEndpoint.GetBySystemName(regionName);
            var credenciais = new SessionAWSCredentials(accessKeyId, secretKey, sessionToken);
            _s3Client = new AmazonS3Client(credenciais, regiao);

            _rep = rep;
            _groqService = groqService;
            _curriculoInfoCan = curriculoInfoCan;
        }

        // =========================================================================
        // CONSULTAS
        // =========================================================================

        public async Task<List<LerCurriculoCandidatoDTO?>> Listar()
        {
            var queryList = await _rep.ListarCurriculos()
                ?? throw new DomainException("Currículos não encontrados.");

            return queryList
                .Select(CurriculoCandidatoToDto.LerCurriculoToDTO)
                .ToList();
        }

        public async Task<LerCurriculoCandidatoDTO> BuscarPorCurriculoId(int curriculoId)
        {
            var query = await _rep.BuscarCurriculoPorId(curriculoId)
                ?? throw new DomainException("Currículo não encontrado.");

            return CurriculoCandidatoToDto.LerCurriculoToDTO(query);
        }

        public async Task<LerCurriculoCandidatoDTO> BuscarPorCandidatoId(int candidatoId)
        {
            var query = await _rep.BuscarCurriculoPorCandidatoId(candidatoId)
                ?? throw new DomainException("Currículo não encontrado.");

            return CurriculoCandidatoToDto.LerCurriculoToDTO(query);
        }

        // =========================================================================
        // CADASTRO E REMOÇÃO
        // =========================================================================

        public async Task<LerCurriculoCandidatoDTO> AdicionarCurriculoJSON(int candidatoId, CriarCurriculoDTO curriculoDTO)
        {
            if (curriculoDTO == null)
                throw new DomainException("Currículo é obrigatório.");

            Usuario usuarioQuery = await _rep.buscarCandidatoId(candidatoId)
                ?? throw new DomainException("Candidato não encontrado.");

            if (usuarioQuery.TipoUsuario != TipoUsuarioEnum.Candidato)
                throw new DomainException("O usuário encontrado não é um candidato.");

            CurriculoCandidato? curriculoExistente = await _rep.BuscarCurriculoPorCandidatoId(usuarioQuery.UsuarioId);
            if (curriculoExistente != null)
                throw new DomainException("Usuário já possui currículo.");

            var curriculoPost = new CurriculoCandidato
            {
                CandidatoId = usuarioQuery.UsuarioId,
                CurriculoConvertido = JsonSerializer.Serialize(curriculoDTO.curriculoConvertido),
                Candidato = usuarioQuery
            };

            await _rep.AdicionarCurriculo(curriculoPost);

            if (curriculoDTO.curriculoConvertido != null)
                SincronizarInformacoesNoPerfil(usuarioQuery.UsuarioId, curriculoDTO.curriculoConvertido);

            return CurriculoCandidatoToDto.LerCurriculoToDTO(curriculoPost);
        }

      public async Task<LerCurriculoCandidatoDTO> AdicionarCurriculoArquivo(int candidatoId, IFormFile arquivo)
{
    if (arquivo == null || arquivo.Length == 0)
        throw new DomainException("O arquivo do currículo é obrigatório.");

    Usuario usuarioQuery = await _rep.buscarCandidatoId(candidatoId)
        ?? throw new DomainException("Candidato não encontrado.");

    if (usuarioQuery.TipoUsuario != TipoUsuarioEnum.Candidato)
        throw new DomainException("O usuário encontrado não é um candidato.");

    CurriculoCandidato? curriculoExistente = await _rep.BuscarCurriculoPorCandidatoId(usuarioQuery.UsuarioId);

    // Extrai os dados e envia ao S3 antes de alterar o banco (evita perda de dados se Groq ou S3 falharem)
    CurriculoDTO extraido = await _groqService.ExtrairCurriculoArquivoAsync(arquivo)
        ?? throw new DomainException("Não foi possível extrair os dados do currículo enviado.");

    string? arquivoKeyAntiga = null;
    if (!string.IsNullOrWhiteSpace(curriculoExistente?.CurriculoConvertido))
    {
        try
        {
            var dtoAntigo = JsonSerializer.Deserialize<CurriculoDTO>(curriculoExistente.CurriculoConvertido, _jsonOptions);
            arquivoKeyAntiga = dtoAntigo?.ArquivoKey;
        }
        catch
        {
            // Ignora caso o JSON anterior seja "{}"
        }
    }

    extraido.ArquivoKey = await UploadCurriculoAsync(usuarioQuery.UsuarioId, arquivo);
    string novoJson = JsonSerializer.Serialize(extraido);

    CurriculoCandidato curriculoSalvo;

    if (curriculoExistente != null)
    {
        curriculoExistente.CurriculoConvertido = novoJson;
        await _rep.AtualizarCurriculo(curriculoExistente);
        curriculoSalvo = curriculoExistente;

        // Se a extensão mudou (ex.: .png -> .pdf), remove o arquivo antigo no S3;
        // se for a mesma extensão, o PutObjectAsync já sobrescreveu a chave automaticamente.
        if (!string.IsNullOrWhiteSpace(arquivoKeyAntiga)
            && !string.Equals(arquivoKeyAntiga, extraido.ArquivoKey, StringComparison.OrdinalIgnoreCase))
        {
            await _s3Client.DeleteObjectAsync(_nomeBucket, arquivoKeyAntiga);
        }
    }
    else
    {
        curriculoSalvo = new CurriculoCandidato
        {
            CandidatoId = usuarioQuery.UsuarioId,
            CurriculoConvertido = novoJson,
            Candidato = usuarioQuery
        };

        await _rep.AdicionarCurriculo(curriculoSalvo);
    }

    SincronizarInformacoesNoPerfil(usuarioQuery.UsuarioId, extraido);

    return CurriculoCandidatoToDto.LerCurriculoToDTO(curriculoSalvo);
}
        public async Task<LerCurriculoCandidatoDTO> RemoverCurriculo(int curriculoId)
        {
            CurriculoCandidato curriculoQuery = await _rep.BuscarCurriculoPorId(curriculoId)
                ?? throw new DomainException("Currículo não encontrado.");

            await _rep.RemoverCurriculo(curriculoQuery.CurriculoCandidatoId);

            return CurriculoCandidatoToDto.LerCurriculoToDTO(curriculoQuery);
        }

        // =========================================================================
        // AMAZON S3 (UPLOAD, VISUALIZAÇÃO E DOWNLOAD)
        // =========================================================================

        public async Task<string> UploadCurriculoAsync(int candidatoId, IFormFile arquivo, CancellationToken ct = default)
        {
            if (arquivo == null || arquivo.Length == 0)
                throw new DomainException("O arquivo do currículo é obrigatório.");

            var extensao = Path.GetExtension(arquivo.FileName);
            if (!_extensoesPermitidas.Contains(extensao) || !_tiposPermitidos.Contains(arquivo.ContentType))
                throw new DomainException("Formato inválido. Apenas arquivos PDF, JPEG e PNG são aceitos.");

            Usuario usuario = await _rep.buscarCandidatoId(candidatoId)
                ?? throw new DomainException("Candidato não encontrado.");

            string nomeFormatado = NormalizarNomeParaS3(usuario.Nome);
            string key = $"curriculos/{usuario.UsuarioId}/{nomeFormatado}{extensao.ToLowerInvariant()}";

            using var memStream = new MemoryStream();
            await arquivo.CopyToAsync(memStream, ct);
            memStream.Position = 0;

            var request = new PutObjectRequest
            {
                BucketName = _nomeBucket,
                Key = key,
                InputStream = memStream,
                ContentType = arquivo.ContentType
            };

            var response = await _s3Client.PutObjectAsync(request, ct);
            if (response.HttpStatusCode != HttpStatusCode.OK)
                throw new DomainException("Falha ao enviar o arquivo para o Amazon S3.");

            return key;
        }

        public async Task<string> GerarLinkVisualizacaoCurriculo(string objectKey)
        {
            if (string.IsNullOrWhiteSpace(objectKey))
                throw new DomainException("A chave do arquivo na AWS é obrigatória.");

            var request = new GetPreSignedUrlRequest
            {
                BucketName = _nomeBucket,
                Key = objectKey,
                Expires = DateTime.UtcNow.AddMinutes(50),
                Verb = HttpVerb.GET,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = "inline"
                }
            };

            return await _s3Client.GetPreSignedURLAsync(request);
        }

        public async Task<string> GerarLinkVisualizacaoPorCandidatoId(int candidatoId)
        {
            var (objectKey, _) = await ResolverArquivoS3PorCandidatoAsync(candidatoId);
            return await GerarLinkVisualizacaoCurriculo(objectKey);
        }

        public async Task<string> GerarLinkDownloadCurriculo(string objectKey, string? nomeArquivo = null)
        {
            if (string.IsNullOrWhiteSpace(objectKey))
                throw new DomainException("A chave do arquivo na AWS é obrigatória.");

            string nomeFinal = string.IsNullOrWhiteSpace(nomeArquivo)
                ? Path.GetFileName(objectKey)
                : nomeArquivo;

            var request = new GetPreSignedUrlRequest
            {
                BucketName = _nomeBucket,
                Key = objectKey,
                Expires = DateTime.UtcNow.AddMinutes(15),
                Verb = HttpVerb.GET,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = $"attachment; filename=\"{nomeFinal}\""
                }
            };

            return await _s3Client.GetPreSignedURLAsync(request);
        }

        public async Task<string> GerarLinkDownloadPorCandidatoId(int candidatoId)
        {
            var (objectKey, dto) = await ResolverArquivoS3PorCandidatoAsync(candidatoId);
            string extensao = Path.GetExtension(objectKey);
            string nomeDownload = $"Curriculo_{NormalizarNomeParaS3(dto.NomeCompleto)}{extensao}";

            return await GerarLinkDownloadCurriculo(objectKey, nomeDownload);
        }

        // =========================================================================
        // MÉTODOS AUXILIARES PRIVADOS
        // =========================================================================

        private async Task<(string ObjectKey, CurriculoDTO Dto)> ResolverArquivoS3PorCandidatoAsync(int candidatoId)
        {
            var curriculo = await _rep.BuscarCurriculoPorCandidatoId(candidatoId)
                ?? throw new DomainException("Currículo não encontrado para este candidato.");

            if (string.IsNullOrWhiteSpace(curriculo.CurriculoConvertido))
                throw new DomainException("Dados do currículo não encontrados.");

            var dto = JsonSerializer.Deserialize<CurriculoDTO>(curriculo.CurriculoConvertido, _jsonOptions)
                ?? throw new DomainException("Não foi possível ler os dados do currículo.");

            string? objectKey = dto.ArquivoKey;

            if (string.IsNullOrWhiteSpace(objectKey))
            {
                var usuario = await _rep.buscarCandidatoId(candidatoId);
                string nomeBase = !string.IsNullOrWhiteSpace(usuario?.Nome)
                    ? usuario.Nome
                    : dto.NomeCompleto;

                objectKey = await TentarLocalizarChaveNoS3Async(candidatoId, nomeBase);
            }

            if (string.IsNullOrWhiteSpace(objectKey))
                throw new DomainException("O arquivo original do currículo não está vinculado na AWS.");

            return (objectKey, dto);
        }

        private async Task<string?> TentarLocalizarChaveNoS3Async(int candidatoId, string nomeCandidato)
        {
            string slug = NormalizarNomeParaS3(nomeCandidato);
            string[] extensoes = [".pdf", ".png", ".jpg", ".jpeg"];

            foreach (var ext in extensoes)
            {
                string candidataKey = $"curriculos/{candidatoId}/{slug}{ext}";
                try
                {
                    await _s3Client.GetObjectMetadataAsync(_nomeBucket, candidataKey);
                    return candidataKey;
                }
                catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
                {
                    // Continua testando as próximas extensões
                }
            }

            return null;
        }

        private void SincronizarInformacoesNoPerfil(int candidatoId, CurriculoDTO curriculo)
        {
            InformacaoCandidato? existente = _curriculoInfoCan.BuscarPorCandidato(candidatoId);
            InformacaoCandidato entidade = CurriculoParaInformacaoCandidatoMapper.MapearParaEntidade(
                candidatoId,
                curriculo,
                existente);

            if (existente == null)
                _curriculoInfoCan.Adicionar(entidade);
            else
                _curriculoInfoCan.Atualizar(existente.InfoCandidatoId, entidade);
        }

        private static string NormalizarNomeParaS3(string nome)
        {
            if (string.IsNullOrWhiteSpace(nome))
                return "candidato";

            string textoDecomposto = nome.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();

            foreach (char c in textoDecomposto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            string semAcentos = sb.ToString()
                .Normalize(NormalizationForm.FormC)
                .ToLowerInvariant()
                .Trim();

            string slug = Regex.Replace(semAcentos, @"[^a-z0-9]+", "-").Trim('-');

            return string.IsNullOrWhiteSpace(slug) ? "candidato" : slug;
        }
    }
}