using System.Text.Json;
using NextHire_API.Applications.S3;
using NextHire_API.Domains;
using NextHire_API.DTOs.InformacaoCandidatoDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHire_API.Applications.Services
{
    public class InformacaoCandidatoService
    {
        private readonly IInformacaoCandidatoRepository _repository;
        private readonly ICurriculoCandidatoRepository _repCurriculo;
        private readonly CurriculoService _curricService;
        CurriculoService curricService;

        public InformacaoCandidatoService(
            IInformacaoCandidatoRepository repository,
            ICurriculoCandidatoRepository repCurriculo, CurriculoService curricService)
        {
            _repository = repository;
            _repCurriculo = repCurriculo;
            this.curricService = curricService;
        }

        private async Task<List<string>> BuscarHabilidadesDoCurriculo(int candidatoId)
        {
            CurriculoCandidato? curriculo = await _repCurriculo.BuscarCurriculoPorCandidatoId(candidatoId);

            if (curriculo == null || string.IsNullOrWhiteSpace(curriculo.CurriculoConvertido))
                return new List<string>();

            using JsonDocument documento = JsonDocument.Parse(curriculo.CurriculoConvertido);
            JsonElement root = documento.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return new List<string>();

            // Busca ignorando maiúsculas/minúsculas ("Habilidades", "habilidades", "competencias")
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
                return new List<string>();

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
                return new List<string>();

            try
            {
                return JsonSerializer.Deserialize<List<string>>(valor) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }

        private async Task<ListarInformacaoCandidatoDto> ConverterParaDto(InformacaoCandidato informacao)
        {
            List<string> habilidades = DeserializarHabilidades(informacao.Habilidade);

            // Se o candidato não tiver habilidades salvas no perfil, usa as do currículo como fallback
            if (habilidades.Count == 0)
            {
                habilidades = await BuscarHabilidadesDoCurriculo(informacao.CandidatoId);
            }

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
                Habilidade = habilidades
            };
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

        private static void ValidarDados(
            DateOnly dataNascimento,
            JsonElement formacaoAcademica,
            JsonElement idioma,
            string resumo,
            string telefone,
            SituacaoProfissionalEnum situacaoProfissional)
        {
            if (dataNascimento == default || dataNascimento > DateOnly.FromDateTime(DateTime.Today))
                throw new DomainException("A data de nascimento é inválida.");

            _ = ConverterJsonParaTexto(formacaoAcademica, "FormacaoAcademica");
            _ = ConverterJsonParaTexto(idioma, "Idioma");

            if (string.IsNullOrWhiteSpace(resumo))
                throw new DomainException("O resumo não pode ser nulo ou vazio.");

            if (string.IsNullOrWhiteSpace(telefone))
                throw new DomainException("O telefone não pode ser nulo ou vazio.");

            if (!Enum.IsDefined(typeof(SituacaoProfissionalEnum), situacaoProfissional))
                throw new DomainException("A situação profissional informada é inválida.");
        }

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

            InformacaoCandidato informacao = _repository.BuscarPorId(id);
            if (informacao == null)
                throw new KeyNotFoundException("Informações do candidato não encontradas.");

            return await ConverterParaDto(informacao);
        }

        public async Task<ListarInformacaoCandidatoDto> BuscarPorCandidato(int candidatoId)
        {
            if (candidatoId <= 0)
                throw new DomainException("O ID do candidato deve ser maior que zero.");

            InformacaoCandidato informacao = _repository.BuscarPorCandidato(candidatoId);
            if (informacao == null)
                throw new KeyNotFoundException("Não foram encontradas informações para esse candidato.");

            return await ConverterParaDto(informacao);
        }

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
            {
                habilidades = await BuscarHabilidadesDoCurriculo(dto.CandidatoId);
            }

            InformacaoCandidato informacao = new InformacaoCandidato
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


        private void SincronizarHabilidadesNoPerfil(int candidatoId, List<string>? habilidades)
        {
            if (habilidades == null || habilidades.Count == 0)
                return;

            InformacaoCandidato? informacao = _repository.BuscarPorCandidato(candidatoId);
            if (informacao == null)
                return;

            var limpas = habilidades
                .Where(h => !string.IsNullOrWhiteSpace(h))
                .Select(h => h.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (limpas.Count == 0)
                return;

            informacao.Habilidade = JsonSerializer.Serialize(limpas);
            _repository.Atualizar(informacao.InfoCandidatoId, informacao);
        }

        public async Task<ListarInformacaoCandidatoDto> Atualizar(int id, AtualizarInformacaoCandidatoDto dto)
        {
            if (id <= 0)
                throw new DomainException("O ID da informação do candidato não é válido.");

            if (dto == null)
                throw new DomainException("Os dados para atualização são obrigatórios.");

            InformacaoCandidato informacao = _repository.BuscarPorId(id);
            if (informacao == null)
                throw new KeyNotFoundException("Informações do candidato não encontradas.");

            ValidarDados(
                dto.DataNascimento,
                dto.FormacaoAcademica,
                dto.Idioma,
                dto.Resumo,
                dto.Telefone,
                dto.SituacaoProfissional);

            informacao.DataNascimento = dto.DataNascimento;
            informacao.FormacaoAcademica = ConverterJsonParaTexto(dto.FormacaoAcademica, "FormacaoAcademica");
            informacao.Idioma = ConverterJsonParaTexto(dto.Idioma, "Idioma");
            informacao.Resumo = dto.Resumo.Trim();
            informacao.Telefone = dto.Telefone.Trim();
            informacao.Contato = ConverterJsonParaTextoOpcional(dto.Contato);
            informacao.Endereco = string.IsNullOrWhiteSpace(dto.Endereco) ? null : dto.Endereco.Trim();
            informacao.SituacaoProfissional = dto.SituacaoProfissional;
            informacao.Habilidade = SerializarHabilidades(dto.Habilidade);

            _repository.Atualizar(id, informacao);
            return await ConverterParaDto(informacao);
        }

        public void Deletar(int id)
        {
            if (id <= 0)
                throw new DomainException("O ID da informação do candidato deve ser maior que zero.");

            InformacaoCandidato informacao = _repository.BuscarPorId(id);
            if (informacao == null)
                throw new KeyNotFoundException("Informações do candidato não encontradas.");

            _repository.Deletar(id);
        }
    }
}