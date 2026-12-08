using System.Text.Json;
using NextHire_API.Applications.Convertions;
using NextHire_API.Applications.Convertions.DomainToDTO;
using NextHire_API.Domains;
using NextHire_API.DTOs.CurriculoAWS;
using NextHire_API.DTOs.InformacaoCandidatoDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Services
{
    public class InformacaoCandidatoService
    {
        private readonly IInformacaoCandidatoRepository _repository;
        private readonly ICurriculoCandidatoRepository _repCurriculo;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public InformacaoCandidatoService(
            IInformacaoCandidatoRepository repository,
            ICurriculoCandidatoRepository repCurriculo)
        {
            _repository = repository;
            _repCurriculo = repCurriculo;
        }

        // =========================================================================
        // CONSULTAS
        // =========================================================================

        public async Task<List<ListarInformacaoCandidatoDto>> Listar()
        {
            var informacoes = _repository.Listar();
            var resultado = new List<ListarInformacaoCandidatoDto>();

            foreach (var informacao in informacoes)
            {
                resultado.Add(await ConverterParaDto(informacao));
            }

            return resultado;
        }

        public async Task<ListarInformacaoCandidatoDto> BuscarPorId(int id)
        {
            if (id <= 0)
                throw new DomainException("O ID da informação do candidato deve ser maior que zero.");

            InformacaoCandidato informacao = _repository.BuscarPorId(id)
                ?? throw new KeyNotFoundException("Informações do candidato não encontradas.");

            return await ConverterParaDto(informacao);
        }

        public async Task<ListarInformacaoCandidatoDto> BuscarPorCandidato(int candidatoId)
        {
            if (candidatoId <= 0)
                throw new DomainException("O ID do candidato deve ser maior que zero.");

            InformacaoCandidato informacao = _repository.BuscarPorCandidato(candidatoId)
                ?? throw new KeyNotFoundException("Não foram encontradas informações para esse candidato.");

            return await ConverterParaDto(informacao);
        }

        // =========================================================================
        // CADASTRO E SINCRONIZAÇÃO COM CURRÍCULO
        // =========================================================================

        public async Task<ListarInformacaoCandidatoDto> Adicionar(AdicionarInformacaoCandidatoDto dto)
        {
            if (dto == null)
                throw new DomainException("Os dados da informação do candidato são obrigatórios.");

            if (dto.CandidatoId <= 0)
                throw new DomainException("O ID do candidato deve ser maior que zero.");

            ValidarDados(
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone,
                dto.SituacaoProfissional);

            List<string>? habilidades = dto.Habilidade;
            if (habilidades == null || habilidades.Count == 0)
                habilidades = await BuscarHabilidadesDoCurriculo(dto.CandidatoId);

            var informacao = new InformacaoCandidato
            {
                CandidatoId = dto.CandidatoId,
                DataNascimento = dto.DataNascimento,
                FormacaoAcademica = ConverterJsonParaTexto(dto.FormacaoAcademica, "FormacaoAcademica"),
                Idioma = ConverterJsonParaTexto(dto.Idioma, "Idioma"),
                Resumo = dto.Resumo.Trim(),
                Telefone = dto.Telefone.Trim(),
                Contato = ConverterJsonParaTextoOpcional(dto.Contato),
                Endereco = string.IsNullOrWhiteSpace(dto.Endereco) ? null : dto.Endereco.Trim(),
                SituacaoProfissional = dto.SituacaoProfissional,
                Habilidade = SerializarHabilidades(habilidades)
            };

            _repository.Adicionar(informacao);
            return await ConverterParaDto(informacao);
        }

        public async Task<ListarInformacaoCandidatoDto> SincronizarComCurriculo(int candidatoId)
        {
            if (candidatoId <= 0)
                throw new DomainException("O ID do candidato deve ser maior que zero.");

            CurriculoDTO curriculo = await BuscarCurriculoConvertidoDto(candidatoId)
                ?? throw new KeyNotFoundException("Currículo convertido não encontrado para este candidato.");

            InformacaoCandidato? existente = _repository.BuscarPorCandidato(candidatoId);
            InformacaoCandidato entidade = CurriculoParaInformacaoCandidatoMapper.MapearParaEntidade(
                candidatoId,
                curriculo,
                existente);

            if (existente == null)
                _repository.Adicionar(entidade);
            else
                _repository.Atualizar(existente.InfoCandidatoId, entidade);

            return await ConverterParaDto(entidade);
        }

        // =========================================================================
        // ATUALIZAÇÃO E REMOÇÃO
        // =========================================================================

        public async Task<ListarInformacaoCandidatoDto> Atualizar(int id, AtualizarInformacaoCandidatoDto dto)
        {
            if (dto == null)
                throw new DomainException("Os dados para atualização são obrigatórios.");

            ValidarDados(
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone,
                dto.SituacaoProfissional);

            InformacaoCandidato informacao = ObterRegistroParaAtualizacao(id);
            AplicarAtualizacaoBase(
                informacao,
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone,
                dto.Contato,
                dto.Endereco,
                dto.Habilidade);
            informacao.SituacaoProfissional = dto.SituacaoProfissional;

            _repository.Atualizar(id, informacao);
            return await ConverterParaDto(informacao);
        }

        public async Task<ListarInformacaoCandidatoDtoV2> AtualizarV2(int id, AtualizarInformacaoCandidatoDtoV2 dto)
        {
            if (dto == null)
                throw new DomainException("Os dados para atualização são obrigatórios.");

            ValidarDadosBase(
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone);

            InformacaoCandidato informacao = ObterRegistroParaAtualizacao(id);
            AplicarAtualizacaoBase(
                informacao,
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone,
                dto.Contato,
                dto.Endereco,
                dto.Habilidade);

            _repository.Atualizar(id, informacao);
            return await ConverterParaDtoV2(informacao);
        }

        public void Deletar(int id)
        {
            if (id <= 0)
                throw new DomainException("O ID da informação do candidato deve ser maior que zero.");

            if (_repository.BuscarPorId(id) == null)
                throw new KeyNotFoundException("Informações do candidato não encontradas.");

            _repository.Deletar(id);
        }

        // =========================================================================
        // MÉTODOS AUXILIARES PRIVADOS (VALIDAÇÃO, CONVERSÃO E CURRÍCULO)
        // =========================================================================

        private InformacaoCandidato ObterRegistroParaAtualizacao(int id)
        {
            if (id <= 0)
                throw new DomainException("O ID da informação do candidato não é válido.");

            return _repository.BuscarPorId(id)
                ?? _repository.BuscarPorCandidato(id)
                ?? throw new KeyNotFoundException("Informações do candidato não encontradas.");
        }

        private static void AplicarAtualizacaoBase(
            InformacaoCandidato destino,
            DateOnly dataNascimento,
            JsonElement formacaoAcademica,
            JsonElement idioma,
            string resumo,
            string telefone,
            JsonElement? contato,
            string? endereco,
            List<string>? habilidades)
        {
            destino.DataNascimento = dataNascimento;
            destino.FormacaoAcademica = ConverterJsonParaTexto(formacaoAcademica, "FormacaoAcademica");
            destino.Idioma = ConverterJsonParaTexto(idioma, "Idioma");
            destino.Resumo = resumo.Trim();
            destino.Telefone = telefone.Trim();
            destino.Contato = ConverterJsonParaTextoOpcional(contato);
            destino.Endereco = string.IsNullOrWhiteSpace(endereco) ? null : endereco.Trim();
            destino.Habilidade = SerializarHabilidades(habilidades);
        }

        private static void ValidarDadosBase(
            DateOnly dataNascimento,
            JsonElement formacaoAcademica,
            JsonElement idioma,
            string resumo,
            string telefone)
        {
            if (dataNascimento == default || dataNascimento > DateOnly.FromDateTime(DateTime.Today))
                throw new DomainException("A data de nascimento é inválida.");

            _ = ConverterJsonParaTexto(formacaoAcademica, "FormacaoAcademica");
            _ = ConverterJsonParaTexto(idioma, "Idioma");

            if (string.IsNullOrWhiteSpace(resumo))
                throw new DomainException("O resumo não pode ser nulo ou vazio.");

            if (string.IsNullOrWhiteSpace(telefone))
                throw new DomainException("O telefone não pode ser nulo ou vazio.");
        }

        private static void ValidarDados(
            DateOnly dataNascimento,
            JsonElement formacaoAcademica,
            JsonElement idioma,
            string resumo,
            string telefone,
            SituacaoProfissionalEnum situacaoProfissional)
        {
            ValidarDadosBase(dataNascimento, formacaoAcademica, idioma, resumo, telefone);

            if (!Enum.IsDefined(typeof(SituacaoProfissionalEnum), situacaoProfissional))
                throw new DomainException("A situação profissional informada é inválida.");
        }

        private async Task<ListarInformacaoCandidatoDto> ConverterParaDto(InformacaoCandidato informacao)
        {
            return new ListarInformacaoCandidatoDto
            {
                InfoCandidatoId = informacao.InfoCandidatoId,
                CandidatoId = informacao.CandidatoId,
                DataNascimento = informacao.DataNascimento,
                FormacaoAcademica = ConverterParaJson(informacao.FormacaoAcademica),
                Idioma = ConverterParaJson(informacao.Idioma),
                Resumo = informacao.Resumo,
                Telefone = informacao.Telefone,
                Contato = ConverterParaJsonOpcional(informacao.Contato),
                Endereco = informacao.Endereco,
                SituacaoProfissional = informacao.SituacaoProfissional,
                Habilidade = await ResolverHabilidadesAsync(informacao)
            };
        }

        private async Task<ListarInformacaoCandidatoDtoV2> ConverterParaDtoV2(InformacaoCandidato informacao)
        {
            return new ListarInformacaoCandidatoDtoV2
            {
                InfoCandidatoId = informacao.InfoCandidatoId,
                CandidatoId = informacao.CandidatoId,
                DataNascimento = informacao.DataNascimento,
                FormacaoAcademica = ConverterParaJson(informacao.FormacaoAcademica),
                Idioma = ConverterParaJson(informacao.Idioma),
                Resumo = informacao.Resumo,
                Telefone = informacao.Telefone,
                Contato = ConverterParaJsonOpcional(informacao.Contato),
                Endereco = informacao.Endereco,
                Habilidade = await ResolverHabilidadesAsync(informacao)
            };
        }

        private async Task<List<string>> ResolverHabilidadesAsync(InformacaoCandidato informacao)
        {
            List<string> habilidades = DeserializarHabilidades(informacao.Habilidade);

            if (habilidades.Count == 0)
                habilidades = await BuscarHabilidadesDoCurriculo(informacao.CandidatoId);

            return habilidades;
        }

        private async Task<CurriculoDTO?> BuscarCurriculoConvertidoDto(int candidatoId)
        {
            CurriculoCandidato? curriculo = await _repCurriculo.BuscarCurriculoPorCandidatoId(candidatoId);
            if (curriculo == null || string.IsNullOrWhiteSpace(curriculo.CurriculoConvertido))
                return null;

            return JsonSerializer.Deserialize<CurriculoDTO>(curriculo.CurriculoConvertido, _jsonOptions);
        }

        private async Task<List<string>> BuscarHabilidadesDoCurriculo(int candidatoId)
        {
            CurriculoCandidato? curriculo = await _repCurriculo.BuscarCurriculoPorCandidatoId(candidatoId);
            if (curriculo == null || string.IsNullOrWhiteSpace(curriculo.CurriculoConvertido))
                return [];

            using JsonDocument documento = JsonDocument.Parse(curriculo.CurriculoConvertido);
            JsonElement root = documento.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return [];

            JsonElement? habilidadesElement = null;
            foreach (JsonProperty prop in root.EnumerateObject())
            {
                if (prop.Name.Equals("habilidades", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("competencias", StringComparison.OrdinalIgnoreCase))
                {
                    habilidadesElement = prop.Value;
                    break;
                }
            }

            if (habilidadesElement == null || habilidadesElement.Value.ValueKind != JsonValueKind.Array)
                return [];

            return habilidadesElement.Value
                .EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString()!.Trim())
                .Where(texto => !string.IsNullOrWhiteSpace(texto))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string? SerializarHabilidades(List<string>? habilidades)
        {
            if (habilidades == null)
                return null;

            var limpas = habilidades
                .Where(h => !string.IsNullOrWhiteSpace(h))
                .Select(h => h.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return limpas.Count == 0 ? null : JsonSerializer.Serialize(limpas);
        }

        private static List<string> DeserializarHabilidades(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return [];

            try
            {
                return JsonSerializer.Deserialize<List<string>>(valor) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static JsonElement ConverterParaJson(string valor)
        {
            using JsonDocument documento = JsonDocument.Parse(valor);
            return documento.RootElement.Clone();
        }

        private static JsonElement? ConverterParaJsonOpcional(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            using JsonDocument documento = JsonDocument.Parse(valor);
            return documento.RootElement.Clone();
        }

        private static string? ConverterJsonParaTextoOpcional(JsonElement? valor)
        {
            if (valor == null || valor.Value.ValueKind == JsonValueKind.Undefined || valor.Value.ValueKind == JsonValueKind.Null)
                return null;

            return valor.Value.GetRawText();
        }

        private static string ConverterJsonParaTexto(JsonElement valor, string nomeCampo)
        {
            if (valor.ValueKind == JsonValueKind.Undefined || valor.ValueKind == JsonValueKind.Null)
                throw new DomainException($"O campo {nomeCampo} é obrigatório e deve conter um JSON válido.");

            return valor.GetRawText();
        }
    }
}