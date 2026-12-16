using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NextHire_API.Applications.Convertions;
using NextHire_API.Applications.Email;
using NextHire_API.Applications.Pdf;
using NextHire_API.Domains;
using NextHire_API.Applications.Services;
using NextHire_API.DTOs.HabilidadeDto;
using NextHire_API.DTOs.VagaDTO;
using NextHire_API.Exceptions;
using NextHire_API.Interfaces;

namespace NextHireAPI.Applications.Services
{
    public class VagaService
    {
        private readonly IVagaRepository _repository;
        private readonly IEmailService _email;
        private readonly IHabilidadesRepository _habilidadesRepository;
        private readonly HabilidadesService _habilidadesService;

        private readonly IProcessoSeletivoRepository _processoSeletivoRepository;
        public VagaService(
            IVagaRepository repository,
            IEmailService email,
            IHabilidadesRepository habilidadesRepository,
            HabilidadesService habilidadesService,
            IProcessoSeletivoRepository processoSeletivoRepository
            )
        {
            _repository = repository;
            _email = email;
            _habilidadesRepository = habilidadesRepository;
            _habilidadesService = habilidadesService;
            _processoSeletivoRepository = processoSeletivoRepository;
        }

        public async Task<List<ListarVagaDto>> Listar()
        {
            List<Vaga> vagas = await _repository.Listar();

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorEmpresaId(int empresaId)
        {
            if (empresaId <= 0)
                throw new DomainException("Informe um ID de empresa válido.");

            List<Vaga> vagas = await _repository.ListarPorEmpresaId(empresaId);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este ID de empresa.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }
        public async Task<List<ListarVagaDto>> ListarPorSetorId(int setorId)
        {
            if (setorId <= 0)
                throw new DomainException("Informe um ID de setor válido.");

            List<Vaga> vagas = await _repository.ListarPorSetorId(setorId);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este ID de setor.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorTitulo(string titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo))
                throw new DomainException("Informe um título válido.");

            List<Vaga> vagas = await _repository.ListarPorTitulo(titulo);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este título.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<List<ListarVagaDto>> ListarPorStatus(bool status)
        {
            List<Vaga> vagas = await _repository.ListarPorStatus(status);

            if (vagas.Count <= 0 || vagas == null)
                throw new DomainException("Nenhuma vaga encontrada com este status.");

            return vagas.Select(v => VagaToDTO.VagaToDto(v)).ToList();
        }

        public async Task<ListarVagaDto> BuscarPorId(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            return VagaToDTO.VagaToDto(await _repository.BuscarPorId(vagaId)
                ?? throw new DomainException("Vaga não encontrada."));
        }

        /// <summary>
        /// Gera o PDF da vaga a partir do ID, usando os mesmos dados do GET.
        /// </summary>
        public async Task<byte[]> GerarPdf(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            Vaga vaga = await _repository.BuscarPorId(vagaId)
                ?? throw new DomainException("Vaga não encontrada.");

            ListarVagaDto dto = VagaToDTO.VagaToDto(vaga);
            string appUrl = (Environment.GetEnvironmentVariable("APP_URL") ?? "http://localhost:3000").TrimEnd('/');

            return VagaPdfGenerator.Gerar(dto, $"{appUrl}/detalhe-vaga/{vagaId}");
        }

        /// <summary>
        /// Gera o PDF da vaga e envia para todos os gestores vinculados a ela.
        /// Retorna a quantidade de e-mails enviados com sucesso.
        /// </summary>
        public async Task<int> EnviarParaGestores(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            Vaga vaga = await _repository.BuscarPorId(vagaId)
                ?? throw new DomainException("Vaga não encontrada.");

            List<Usuario> gestores = vaga.Gestor?
                .Where(g => !string.IsNullOrWhiteSpace(g.Email))
                .ToList() ?? new List<Usuario>();

            if (gestores.Count == 0)
                throw new DomainException("Nenhum gestor vinculado a esta vaga.");

            ListarVagaDto dto = VagaToDTO.VagaToDto(vaga);

            string appUrl = (Environment.GetEnvironmentVariable("APP_URL") ?? "http://localhost:3000").TrimEnd('/');
            string link = $"{appUrl}/detalhe-vaga/{vagaId}";

            byte[] pdf = VagaPdfGenerator.Gerar(dto, link);
            string nomeArquivo = $"vaga-{vagaId}-{Slug(vaga.Titulo)}.pdf";

            int enviados = 0;
            var falhas = new List<string>();

            foreach (Usuario gestor in gestores)
            {
                try
                {
                    await _email.EnviarDiretoAsync(new EmailMessage
                    {
                        Destinatario = gestor.Email,
                        NomeDestinatario = gestor.Nome,
                        Assunto = $"Detalhes da vaga: {vaga.Titulo} - {vaga.Empresa?.Nome}",
                        Template = "vaga-gestores",
                        Dados = new Dictionary<string, string>
                        {
                            ["nome"] = gestor.Nome,
                            ["vaga"] = vaga.Titulo,
                            ["empresa"] = vaga.Empresa?.Nome ?? string.Empty,
                            ["cargo"] = vaga.Cargo ?? string.Empty,
                            ["setor"] = vaga.Setor?.Nome ?? string.Empty,
                            ["link"] = link
                        },
                        Anexos = new List<EmailAnexo>
                        {
                            new EmailAnexo
                            {
                                Nome = nomeArquivo,
                                Conteudo = pdf,
                                ContentType = "application/pdf"
                            }
                        }
                    });

                    enviados++;
                }
                catch (Exception ex)
                {
                    falhas.Add($"{gestor.Email}: {ex.Message}");
                }
            }

            if (enviados == 0)
                throw new DomainException(
                    $"Não foi possível enviar o e-mail para os gestores. {string.Join("; ", falhas)}");

            return enviados;
        }

        /// <summary>
        /// Converte os códigos/níveis enviados pelo formulário em vínculos de habilidade da vaga,
        /// importando do RBOSF as habilidades que ainda não existem no catálogo local.
        /// </summary>
        private async Task<List<HabilidadeVaga>> MontarHabilidadesAsync(List<HabilidadeVagaFormularioDto>? habilidades)
        {
            List<HabilidadeVagaFormularioDto> itens = (habilidades ?? new List<HabilidadeVagaFormularioDto>())
                .Where(item => !string.IsNullOrWhiteSpace(item.Codigo))
                .GroupBy(item => item.Codigo.Trim().ToUpperInvariant())
                .Select(grupo => grupo.First())
                .ToList();

            if (itens.Count == 0)
                return new List<HabilidadeVaga>();

            ResultadoImportacaoRbosfDto importacao = await _habilidadesService.ImportarDoRbosf(
                new ImportarHabilidadesRbosfDto
                {
                    Codigos = itens.Select(item => item.Codigo.Trim().ToUpperInvariant()).ToList()
                });

            if (importacao.NaoEncontrados.Count > 0)
                throw new DomainException(
                    $"Habilidades não encontradas no RBOSF: {string.Join(", ", importacao.NaoEncontrados)}.");

            List<HabilidadeVaga> vinculos = new();

            foreach (HabilidadeVagaFormularioDto item in itens)
            {
                string codigo = item.Codigo.Trim().ToUpperInvariant();
                Habilidade? habilidade = _habilidadesRepository.BuscarPorCodigo(codigo);

                if (habilidade is null)
                    continue;

                vinculos.Add(new HabilidadeVaga
                {
                    HabilidadeId = habilidade.HabilidadeId,
                    NivelHabilidade = Math.Clamp(item.Nivel <= 0 ? 1 : item.Nivel, 1, 7)
                });
            }

            return vinculos;
        }

        private static string Slug(string texto)
        {
            string normalizado = texto.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();

            foreach (char c in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;

                if (char.IsLetterOrDigit(c))
                    builder.Append(char.ToLowerInvariant(c));
                else if (char.IsWhiteSpace(c) || c is '-' or '_')
                    builder.Append('-');
            }

            string slug = Regex.Replace(builder.ToString(), "-+", "-").Trim('-');
            return string.IsNullOrWhiteSpace(slug) ? "vaga" : slug;
        }

        public async Task<int> Adicionar(AdicionarVagaDto vaga)
        {
            if (vaga == null)
                throw new DomainException("Informe os dados da vaga.");

            if (string.IsNullOrWhiteSpace(vaga.Titulo))
                throw new DomainException("O título da vaga é obrigatório.");

            if (string.IsNullOrWhiteSpace(vaga.Descricao))
                throw new DomainException("A descrição da vaga é obrigatória.");

            if (vaga.EmpresaId <= 0)
                throw new DomainException("Informe uma empresa válida.");

            if (string.IsNullOrWhiteSpace(vaga.LocalEndereco))
                throw new DomainException("Informe o local/endereço da vaga.");

            if (vaga.Remuneracao <= 0)
                throw new DomainException("Informe a remuneração da vaga (valor maior que zero).");

            //? valida o nível de prioridade e o tipo da vaga (lançam DomainException se forem inválidos)
            VagaToDTO.ConverterNivelPrioridade(vaga.NivelPrioridade);
            VagaToDTO.ConverterTipoVaga(vaga.TipoVaga);

            Vaga entidade = VagaToDTO.AdicionarVagaDtoToDomain(vaga);

            //? resolve as competências no catálogo local (importando do RBOSF quando necessário)
            entidade.HabilidadeVaga = await MontarHabilidadesAsync(vaga.Habilidades);

            //? vincula os gestores do setor à vaga, para que recebam a notificação por e-mail
            List<Usuario> gestores = await _repository.ListarGestoresPorSetor(entidade.SetorId);
            foreach (Usuario gestor in gestores)
                entidade.Gestor.Add(gestor);


            await _repository.Adicionar(entidade);
            
            await _processoSeletivoRepository.AdicionarProcessoSeletivo(new ProcessoSeletivo()
            {
                VagaId = entidade.VagaId,
                TituloProcesso = entidade.Titulo,
                DataAbertura = DateOnly.FromDateTime(DateTime.Now),
                StatusProcessoSeletivo = true
            });

            return entidade.VagaId;
        }

        public async Task Atualizar(int vagaId, AtualizarVagaDto vaga)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            if (vaga == null)
                throw new DomainException("Informe os dados para atualização.");

            if (vaga.Remuneracao is null or <= 0)
                throw new DomainException("Informe a remuneração da vaga (valor maior que zero).");

            if (string.IsNullOrWhiteSpace(vaga.TipoVaga))
                throw new DomainException("Informe o tipo da vaga.");

            if (string.IsNullOrWhiteSpace(vaga.NivelPrioridade))
                throw new DomainException("Informe o nível de prioridade da vaga.");

            //? valida o nível de prioridade e o tipo da vaga (lançam DomainException se forem inválidos)
            VagaToDTO.ConverterNivelPrioridade(vaga.NivelPrioridade);
            VagaToDTO.ConverterTipoVaga(vaga.TipoVaga);

            Vaga entidade = VagaToDTO.AtualizarVagaDtoToDomain(vaga);
            entidade.HabilidadeVaga = await MontarHabilidadesAsync(vaga.Habilidades);

            await _repository.Atualizar(vagaId, entidade);
        }

        public async Task Remover(int vagaId)
        {
            if (vagaId <= 0)
                throw new DomainException("Informe um ID de vaga válido.");

            await _repository.Remover(vagaId);
        }
    }
}