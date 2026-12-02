using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using NextHire_API.DTOs.VagaDTO;

namespace NextHire_API.Applications.Pdf
{
    /// <summary>
    /// Gera o PDF de detalhes da vaga a partir do mesmo DTO usado pelo
    /// GET /api/v1/Vaga/{id}, garantindo que o PDF e a API fiquem em sincronia.
    /// </summary>
    public static class VagaPdfGenerator
    {
        private static readonly CultureInfo CulturaBr = CultureInfo.GetCultureInfo("pt-BR");

        static VagaPdfGenerator()
        {
            // Licença comunitária do QuestPDF (gratuita para uso pessoal/empresas
            // com receita anual abaixo do limite definido pela própria QuestPDF).
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static byte[] Gerar(ListarVagaDto vaga, string link)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(32);
                    page.DefaultTextStyle(texto => texto.FontSize(10).FontColor(Colors.Grey.Darken4));

                    page.Header().Element(header => Cabecalho(header, vaga));

                    page.Content().PaddingVertical(14).Column(coluna =>
                    {
                        coluna.Spacing(14);
                        coluna.Item().Element(item => Secao(item, "Descrição", vaga.Descricao));
                        coluna.Item().Element(item => DadosDaVaga(item, vaga));
                        coluna.Item().Element(item => Competencias(item, vaga));
                        coluna.Item().Element(item => AcessoAoApp(item, link));
                    });

                    page.Footer().AlignCenter().Text(texto =>
                    {
                        texto.DefaultTextStyle(estilo => estilo.FontSize(8).FontColor(Colors.Grey.Medium));
                        texto.Span($"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm} - NextHire");
                    });
                });
            }).GeneratePdf();
        }

        private static void Cabecalho(IContainer container, ListarVagaDto vaga)
        {
            container.Background(Colors.Blue.Darken4).Padding(18).Row(linha =>
            {
                linha.RelativeItem().Column(coluna =>
                {
                    coluna.Item().Text("NextHire").FontSize(20).Bold().FontColor(Colors.White);
                    coluna.Item().Text("Detalhes da vaga").FontSize(10).FontColor(Colors.Blue.Lighten3);
                });

                linha.ConstantItem(150).AlignRight().Column(coluna =>
                {
                    coluna.Item().Text($"Vaga #{vaga.VagaId}").FontSize(10).FontColor(Colors.White);
                    coluna.Item().Text(vaga.StatusVaga == true ? "Aberta" : "Fechada")
                        .FontSize(10).Bold().FontColor(Colors.White);
                });
            });
        }

        private static void Secao(IContainer container, string titulo, string? conteudo)
        {
            container.Column(coluna =>
            {
                coluna.Item().Text(titulo).FontSize(13).Bold().FontColor(Colors.Blue.Darken4);
                coluna.Item().PaddingTop(4).Text(string.IsNullOrWhiteSpace(conteudo) ? "Não informado." : conteudo)
                    .FontSize(10).LineHeight(1.4f);
            });
        }

        private static void DadosDaVaga(IContainer container, ListarVagaDto vaga)
        {
            var itens = new List<(string Rotulo, string Valor)>
            {
                ("Empresa", vaga.NomeEmpresa),
                ("Setor", vaga.NomeSetor),
                ("Área", vaga.NomeArea),
                ("Cargo", vaga.cargo),
                ("Local", vaga.localEndereco),
                ("Regime contratual", vaga.regimeContratual),
                ("Modelo de trabalho", TraduzirModelo(vaga.modeloTrabalho)),
                ("Escala", vaga.escalaTrabalho),
                ("Tipo da vaga", TraduzirTipo(vaga.TipoVaga)),
                ("Prioridade", TraduzirPrioridade(vaga.NivelPrioridade)),
                ("Remuneração", vaga.Remuneracao.ToString("C", CulturaBr)),
                ("Experiência desejada", vaga.TempoExperienciaDesejado is null
                    ? "Não informada"
                    : $"{vaga.TempoExperienciaDesejado:0.#} ano(s)"),
                ("Abertura", vaga.DataAbertura.ToString("dd/MM/yyyy")),
                ("Fechamento", vaga.DataFechamento.ToString("dd/MM/yyyy")),
                ("Inscritos", vaga.totalIncritos.ToString()),
                ("Analista responsável", vaga.NomeAnalista)
            };

            container.Column(coluna =>
            {
                coluna.Item().Text("Dados da vaga").FontSize(13).Bold().FontColor(Colors.Blue.Darken4);
                coluna.Item().PaddingTop(4).Table(tabela =>
                {
                    tabela.ColumnsDefinition(colunas =>
                    {
                        colunas.RelativeColumn();
                        colunas.RelativeColumn();
                    });

                    foreach ((string rotulo, string valor) in itens)
                    {
                        tabela.Cell().Element(Celula).Column(celula =>
                        {
                            celula.Item().Text(rotulo).FontSize(8).FontColor(Colors.Grey.Medium);
                            celula.Item().Text(string.IsNullOrWhiteSpace(valor) ? "-" : valor).FontSize(10).Bold();
                        });
                    }
                });
            });
        }

        private static void Competencias(IContainer container, ListarVagaDto vaga)
        {
            container.Column(coluna =>
            {
                coluna.Item().Text("Competências").FontSize(13).Bold().FontColor(Colors.Blue.Darken4);

                if (vaga.habilidades is null || vaga.habilidades.Count == 0)
                {
                    coluna.Item().PaddingTop(4).Text("Nenhuma competência cadastrada.").Italic();
                    return;
                }

                coluna.Item().PaddingTop(4).Table(tabela =>
                {
                    tabela.ColumnsDefinition(colunas =>
                    {
                        colunas.RelativeColumn(3);
                        colunas.RelativeColumn(2);
                        colunas.ConstantColumn(60);
                    });

                    tabela.Header(header =>
                    {
                        header.Cell().Element(CabecalhoTabela).Text("Competência").FontSize(9).Bold().FontColor(Colors.White);
                        header.Cell().Element(CabecalhoTabela).Text("Código").FontSize(9).Bold().FontColor(Colors.White);
                        header.Cell().Element(CabecalhoTabela).AlignRight().Text("Nível").FontSize(9).Bold().FontColor(Colors.White);
                    });

                    foreach (HabilidadeVagaDto habilidade in vaga.habilidades)
                    {
                        tabela.Cell().Element(Celula).Text(habilidade.Nome).FontSize(10);
                        tabela.Cell().Element(Celula).Text(habilidade.Codigo).FontSize(9).FontColor(Colors.Grey.Darken1);
                        tabela.Cell().Element(Celula).AlignRight().Text(habilidade.NivelHabilidade.ToString()).FontSize(10).Bold();
                    }
                });
            });
        }

        private static void AcessoAoApp(IContainer container, string link)
        {
            container.Background(Colors.Grey.Lighten4).Padding(12).Column(coluna =>
            {
                coluna.Item().Text("Acesse a vaga no app").FontSize(9).FontColor(Colors.Grey.Darken1);
                coluna.Item().Text(link).FontSize(10).Bold().FontColor(Colors.Blue.Darken3);
            });
        }

        private static IContainer Celula(IContainer container)
            => container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(7);

        private static IContainer CabecalhoTabela(IContainer container)
            => container.Background(Colors.Blue.Darken4).Padding(7);

        private static string TraduzirModelo(string? modelo) => modelo?.Trim().ToLowerInvariant() switch
        {
            "hibrido" => "Híbrido",
            "presencial" => "Presencial",
            "remoto" => "Remoto",
            "semi-presencial" => "Semi-presencial",
            _ => modelo ?? "-"
        };

        private static string TraduzirTipo(string? tipo) => tipo?.Trim() switch
        {
            "NovaFuncao" => "Nova função",
            "Substituicao" => "Substituição",
            "ExpansaoEquipe" => "Expansão de equipe",
            _ => tipo ?? "-"
        };

        private static string TraduzirPrioridade(string? prioridade) => prioridade?.Trim().ToLowerInvariant() switch
        {
            "alta" => "Alta",
            "media" => "Média",
            "baixa" => "Baixa",
            _ => prioridade ?? "-"
        };
    }
}
