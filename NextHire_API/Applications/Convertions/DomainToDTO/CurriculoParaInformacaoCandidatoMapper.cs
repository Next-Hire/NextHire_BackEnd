using System.Text.Json;
using NextHire_API.Domains;
using NextHire_API.DTOs.CurriculoAWS;


namespace NextHire_API.Applications.Convertions.DomainToDTO;

public static class CurriculoParaInformacaoCandidatoMapper
{
    private static readonly HashSet<string> TermosEmpregoAtual = new(StringComparer.OrdinalIgnoreCase)
        {
            "atual", "atualmente", "presente", "momento", "o momento", "current", "present"
        };

        public static SituacaoProfissionalEnum InferirSituacaoProfissional(List<ExperienciaDTO>? experiencias)
        {
            if (experiencias == null || experiencias.Count == 0)
                return SituacaoProfissionalEnum.Desempregado; // Ajuste para o nome exato do seu enum

            bool estaEmpregado = experiencias.Any(exp =>
                !string.IsNullOrWhiteSpace(exp.Cargo) &&
                !string.IsNullOrWhiteSpace(exp.DataEncerramento) &&
                TermosEmpregoAtual.Contains(exp.DataEncerramento.Trim()));

            return estaEmpregado
                ? SituacaoProfissionalEnum.Empregado // Ajuste para o nome exato do seu enum
                : SituacaoProfissionalEnum.Desempregado;
        }

        public static string? SerializarContatos(CurriculoDTO curriculo)
        {
            var listaContatos = new List<ContatoCurriculoDTO>();

            if (!string.IsNullOrWhiteSpace(curriculo.Email))
                listaContatos.Add(new ContatoCurriculoDTO { tipo = "Email", valor = curriculo.Email.Trim() });

            if (!string.IsNullOrWhiteSpace(curriculo.Telefone))
                listaContatos.Add(new ContatoCurriculoDTO { tipo = "Telefone", valor = curriculo.Telefone.Trim() });

            if (curriculo.Contatos != null)
            {
                foreach (var c in curriculo.Contatos.Where(c => !string.IsNullOrWhiteSpace(c.valor)))
                {
                    bool jaExiste = listaContatos.Any(x =>
                        x.valor.Equals(c.valor.Trim(), StringComparison.OrdinalIgnoreCase));

                    if (!jaExiste)
                    {
                        listaContatos.Add(new ContatoCurriculoDTO
                        {
                            tipo = string.IsNullOrWhiteSpace(c.tipo) ? "Link" : c.tipo.Trim(),
                            valor = c.valor.Trim()
                        });
                    }
                }
            }

            return listaContatos.Count == 0 ? null : JsonSerializer.Serialize(listaContatos);
        }

        public static string? SerializarHabilidades(List<string>? habilidades)
        {
            if (habilidades == null || habilidades.Count == 0)
                return null;

            var limpas = habilidades
                .Where(h => !string.IsNullOrWhiteSpace(h))
                .Select(h => h.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return limpas.Count == 0 ? null : JsonSerializer.Serialize(limpas);
        }

        public static InformacaoCandidato MapearParaEntidade(
            int candidatoId,
            CurriculoDTO curriculo,
            InformacaoCandidato? existente = null)
        {
            var idiomasJson = JsonSerializer.Serialize(curriculo.Idiomas ?? new List<IdiomaCurriculoDTO>());
            var formacaoJson = JsonSerializer.Serialize(curriculo.Escolaridade ?? new List<EscolaridadeDTO>());
            var contatoJson = SerializarContatos(curriculo);
            var habilidadesJson = SerializarHabilidades(curriculo.Habilidades);
            var situacao = InferirSituacaoProfissional(curriculo.Experiencias);

            if (existente == null)
            {
                return new InformacaoCandidato
                {
                    CandidatoId = candidatoId,
                    DataNascimento = new DateOnly(1900, 1, 1), // Data padrão para atender o NOT NULL até o usuário preencher
                    Telefone = curriculo.Telefone?.Trim() ?? string.Empty,
                    Resumo = curriculo.ResumoProfissional?.Trim() ?? string.Empty,
                    SituacaoProfissional = situacao,
                    FormacaoAcademica = formacaoJson,
                    Idioma = idiomasJson,
                    Contato = contatoJson,
                    Endereco = string.IsNullOrWhiteSpace(curriculo.Endereco) ? null : curriculo.Endereco.Trim(),
                    Habilidade = habilidadesJson
                };
            }

            if (!string.IsNullOrWhiteSpace(curriculo.ResumoProfissional))
                existente.Resumo = curriculo.ResumoProfissional.Trim();

            if (!string.IsNullOrWhiteSpace(curriculo.Telefone))
                existente.Telefone = curriculo.Telefone.Trim();

            if (!string.IsNullOrWhiteSpace(curriculo.Endereco))
                existente.Endereco = curriculo.Endereco.Trim();

            if (curriculo.Escolaridade != null && curriculo.Escolaridade.Count > 0)
                existente.FormacaoAcademica = formacaoJson;

            if (curriculo.Idiomas != null && curriculo.Idiomas.Count > 0)
                existente.Idioma = idiomasJson;

            if (contatoJson != null)
                existente.Contato = contatoJson;

            if (habilidadesJson != null)
                existente.Habilidade = habilidadesJson;

            existente.SituacaoProfissional = situacao;

            return existente;
        }
}