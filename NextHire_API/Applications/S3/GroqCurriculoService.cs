using System.Net.Http.Headers;
using NextHire_API.DTOs.CurriculoAWS;

using NextHire_API.Exceptions;
using System.Text;
using System.Text.Json;
using UglyToad.PdfPig;

namespace NextHire_API.Applications.S3
{
    public class GroqCurriculoService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        private const string GroqEndpoint = "https://api.groq.com/openai/v1/chat/completions";

        // modelos que a conta do groq permite usar
        private const string modeloTextoPdf = "openai/gpt-oss-120b";
        private const string modeloVisaoComputacional = "qwen/qwen3.8-27b";

        public GroqCurriculoService(HttpClient httpClient)
        {
            _apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY")
                ?? throw new DomainException("GROQ_API_KEY não configurada.");
            _httpClient = httpClient;
        }

        private static string DescobrirMimeTypePorURL(string url)
        {
            var caminhoLimpo = url.Split('?')[0].ToLowerInvariant();
            if (caminhoLimpo.EndsWith(".png"))
                return "image/png";
            if (caminhoLimpo.EndsWith(".jpg") || caminhoLimpo.EndsWith(".jpeg"))
                return "image/jpeg";

            return "application/pdf";
        }

        private static string ExtrairTextoDePdf(byte[] bytesPdf)
        {
            using var stream = new MemoryStream(bytesPdf);
            using var pdf = PdfDocument.Open(stream);
            var stringConstrutor = new StringBuilder();

            foreach (var pagina in pdf.GetPages())
                stringConstrutor.AppendLine(pagina.Text);
            return stringConstrutor.ToString();
        }

        private async Task<CurriculoDTO?> ProcessarBytesNaGroqAsync(byte[] bytesArquivo, string mimeType)
        {
     string promptInstrucao = """
    Analise o conteúdo do currículo fornecido e extraia os dados estruturados retornando APENAS um objeto JSON válido, sem markdown ou textos adicionais, seguindo exatamente o esquema abaixo.

    REGRAS GERAIS DE EXTRAÇÃO:
    1. O texto pode ter sido extraído de um PDF com múltiplas colunas, fazendo com que datas apareçam deslocadas algumas linhas abaixo de suas respectivas seções. Associe cada intervalo de datas ao bloco correto (Escolaridade vs. Certificações) pelo contexto:
       - Datas com início e fim de formação acadêmica/técnica (ex: "Jan 2025 - Dez 2026") pertencem à escolaridade.
       - Datas únicas de emissão ou com "No Expiration Date" / "Sem expiração" (ex: "Jul 2025 - No Expiration Date") pertencem às certificações.
    2. Nunca invente informações, mas NUNCA omita parágrafos descritivos existentes abaixo de cargos, certificações ou cursos. Retorne "" apenas se realmente não houver descrição no texto. Se uma lista não tiver itens, retorne [].

    REGRAS POR CAMPO:
    - "telefone": número de telefone/WhatsApp do candidato, se houver.
    - "endereco": cidade/estado ou endereço completo, se houver.
    - "habilidades": liste linguagens, frameworks, bancos de dados, serviços de nuvem, ferramentas e metodologias citadas.
    - "experiencias": inclua APENAS experiências profissionais formais (empregos, estágios, freelancer remunerado). Seções como "Projetos Realizados", "Projetos Acadêmicos" ou "Portfólio" NÃO são experiências profissionais e devem ser ignoradas (retorne [] se não houver experiência formal).
      - "descricao": extraia integralmente as atividades, responsabilidades e conquistas descritas no cargo.
      - "dataEncerramento": se o vínculo ainda estiver ativo (ex: "Atual", "Presente", "o momento", "Current"), preencha exatamente com "Atual". Caso contrário, informe a data de saída ou "" se não constar.
    - "certificacoes": inclua apenas certificações oficiais emitidas por entidades reconhecidas (ex: Microsoft, AWS, Google Cloud, Cisco/CCNA, Oracle, CompTIA). Não inclua certificados de proficiência de idiomas aqui (coloque em "idiomas").
      - "nomeEntidade": extraia o nome da organização emissora mesmo que esteja dentro do título (ex: em "Microsoft Certified: Azure AI Fundamentals", nomeEntidade é "Microsoft").
      - "descricaoCertificacao": extraia o texto/parágrafo explicativo associado à certificação (mesmo que haja linhas de data entre o título da certificação e o parágrafo).
      - "dataTirada": data de emissão/conclusão.
      - "dataExpira": data de validade ou "No Expiration Date" / "Sem expiração", se informado.
    - "escolaridade": inclua graduação, pós-graduação, ensino técnico ou ensino médio.
      - "periodoAnos": número inteiro representando a duração total em anos calculada entre "dataInicio" e "dataEncerramento" (ex: Jan 2025 a Dez 2026 = 2). Retorne 0 apenas se não houver datas.
    - "cursosExtras": inclua cursos livres, bootcamps e treinamentos extracurriculares com carga horária ou sem certificação oficial de fabricante.
      - "nomeCurso": nome limpo do curso, sem repetir a instituição ou a carga horária se já estiverem nos outros campos.
      - "descricaoCurso": extraia integralmente o parágrafo ou resumo dos conhecimentos abordados no curso logo abaixo do título.
      - "periodoEmHoras": carga horária no formato encontrado (ex: "60h").
    - "idiomas": extraia todos os idiomas mencionados no currículo (ex: "English B1 (TOEFL)" -> idioma: "English", nivel: "B1 (TOEFL)"; "Portuguese: Nativo" -> idioma: "Portuguese", nivel: "Nativo").
    - "contatos": extraia links e canais de contato além do e-mail principal, como LinkedIn, GitHub, Portfólio ou site pessoal (ex: tipo: "LinkedIn", valor: "linkedin.com/in/nicollas-or-nicollas/").

    ESQUEMA JSON OBRIGATÓRIO:
    {
      "nomeCompleto": "string",
      "email": "string",
      "telefone": "string",
      "endereco": "string",
      "resumoProfissional": "string",
      "habilidades": ["string"],
      "experiencias": [
        {
          "cargo": "string",
          "empresa": "string",
          "descricao": "string",
          "periodo": "string",
          "dataInicio": "string",
          "dataEncerramento": "string"
        }
      ],
      "certificacoes": [
        {
          "nomeCertificacao": "string",
          "nomeEntidade": "string",
          "descricaoCertificacao": "string",
          "dataTirada": "string",
          "dataExpira": "string"
        }
      ],
      "escolaridade": [
        {
          "nomeDaEscolaridade": "string",
          "tipoDeEscolaridade": "string",
          "periodoAnos": 0,
          "dataInicio": "string",
          "dataEncerramento": "string",
          "instituicao": "string"
        }
      ],
      "cursosExtras": [
        {
          "nomeCurso": "string",
          "descricaoCurso": "string",
          "periodoEmHoras": "string",
          "instituicao": "string"
        }
      ],
      "idiomas": [
        {
          "idioma": "string",
          "nivel": "string"
        }
      ],
      "contatos": [
        {
          "tipo": "string",
          "valor": "string"
        }
      ]
    }
    """;

            string modeloSelecionado;
            object userContent;

            if (mimeType == "application/pdf")
            {
                string textoCurriculo = ExtrairTextoDePdf(bytesArquivo);

                if (string.IsNullOrWhiteSpace(textoCurriculo))
                    throw new DomainException("Não foi possível extrair texto do PDF (pode ser um PDF escaneado como imagem).");

                modeloSelecionado = modeloTextoPdf;
                userContent = $"{promptInstrucao}\n\nConteúdo do currículo:\n{textoCurriculo}";
            }
            else if (mimeType.StartsWith("image/"))
            {
                string base64Image = Convert.ToBase64String(bytesArquivo);
                modeloSelecionado = modeloVisaoComputacional;

                userContent = new object[]
                {
                    new { type = "text", text = promptInstrucao },
                    new
                    {
                        type = "image_url",
                        image_url = new { url = $"data:{mimeType};base64,{base64Image}" }
                    }
                };
            }
            else
                throw new DomainException($"Formato de arquivo não suportado pela Groq: {mimeType}");

            var requestBody = new
            {
                model = modeloSelecionado,
                messages = new object[]
                {
                    new { role = "system", content = "Você é um especialista em RH que extrai dados estruturados de currículos em JSON." },
                    new { role = "user", content = userContent }
                },
                response_format = new { type = "json_object" },
                temperature = 0.1
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, GroqEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _httpClient.SendAsync(request);
            string responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new DomainException($"Erro da Groq ({(int)response.StatusCode}): {responseString}");

            using var doc = JsonDocument.Parse(responseString);

            var jsonResult = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrEmpty(jsonResult))
                throw new DomainException("JSON não gerado pela Groq.");

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<CurriculoDTO>(jsonResult, options);
        }

        public async Task<CurriculoDTO?> ExtrairCurriculoArquivoAsync(IFormFile arquivo)
        {
            using var memoryStream = new MemoryStream();
            await arquivo.CopyToAsync(memoryStream);
            return await ProcessarBytesNaGroqAsync(memoryStream.ToArray(), arquivo.ContentType);
        }

        public async Task<CurriculoDTO?> ExtrairDadosPorUrlAsync(string urlArquivo)
        {
            if (string.IsNullOrWhiteSpace(urlArquivo))
                throw new DomainException("A URL do currículo é obrigatória.");

            HttpResponseMessage response = await _httpClient.GetAsync(urlArquivo);

            if (!response.IsSuccessStatusCode)
                throw new DomainException($"Não foi possível baixar o arquivo da AWS \n (Status: {(int)response.StatusCode}). \n  Verifique se o link não expirou.");

            byte[] bytesArquivo = await response.Content.ReadAsByteArrayAsync();

            string mimeType = response.Content.Headers.ContentType?.MediaType
                              ?? DescobrirMimeTypePorURL(urlArquivo);
            return await ProcessarBytesNaGroqAsync(bytesArquivo, mimeType);
        }
    }
}