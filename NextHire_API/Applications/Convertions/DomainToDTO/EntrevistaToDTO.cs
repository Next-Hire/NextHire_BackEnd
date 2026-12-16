using System.Text.Json;
using NextHire_API.Domains;
using NextHire_API.DTOs.EntrevistaDTO;

namespace NextHire_API.Applications.Convertions.DomainToDto
{
    public class EntrevistaToDTO
    {
        public static LerEntrevistaDTO_Resumida3 LerDTO3(Entrevista entr)
        {
            var processoSeletivoV = entr.ProcessoSeletivo?.TituloProcesso;
            var nomeEntrevistador2 = entr.Gestor?.Select(varAux => varAux.Nome).ToString();
            if (nomeEntrevistador2 == null)
                return null;

            Usuario? analistaRHFK = entr.ProcessoSeletivo?.Vaga?.AnalistaRhNavigation;

            return new LerEntrevistaDTO_Resumida3
            {

                entrevistaId = entr.EntrevistaId,
                tituloEntrevista = entr.NomeEntrevista,
                nomeProcesso = processoSeletivoV,
                ProcessoSeletivoId = entr.ProcessoSeletivoId,
                dataInicio = entr.HorarioInicio,
                dataEncerra = entr.HorarioFim,
                linkEntrevista = entr.EntrevistaLink,
                isOnce = entr.IsOnlyOne,
                statusEntrevista = entr.StatusEntrevista,
                tipoEntrevistaId = entr.TipoEntrevistaId,
                nomeTipoEntrevista = entr.TipoEntrevista?.Nome ?? string.Empty,
                //nomeEntrevistador = nomeEntrevistador2
                entrevistador = entr.Gestor.Select(varAux =>
                {
                    return new GestorDTO()
                    {
                        gestorId = varAux.UsuarioId,
                        nomeGestor = varAux.Nome,

                    };
                }).First() ?? new GestorDTO(),

                analista = analistaRHFK != null ?
                    new AnalistaRHDTO
                    {
                        analistaId = analistaRHFK.UsuarioId,
                        nomeAnalistaRh = analistaRHFK.Nome
                    }
                : new AnalistaRHDTO(),


                ListaCandidatos = entr.Candidato?.Select(c => new CandidatoDTO_Resumido
                {
                    candidatoId = c.UsuarioId,
                    nomeCandidato = c.Nome,
                    email = c.Email
                }).ToList() ?? new List<CandidatoDTO_Resumido>()

            };
        }

        public static LerEntrevistaDTO_Resumida LerDTO2(Entrevista entr)
        {
            var nomeEntrevistador2 = entr.Gestor?.Select(varAux => varAux.Nome).ToString();
            if (nomeEntrevistador2 == null)
                return null;

            Usuario? analistaRHFK = entr.ProcessoSeletivo?.Vaga?.AnalistaRhNavigation;

            return new LerEntrevistaDTO_Resumida
            {
                
                entrevistaId = entr.EntrevistaId,
                tituloEntrevista = entr.NomeEntrevista,
                ProcessoSeletivoId = entr.ProcessoSeletivoId,
                dataInicio = entr.HorarioInicio,
                dataEncerra = entr.HorarioFim,
                linkEntrevista = entr.EntrevistaLink,
                isOnce = entr.IsOnlyOne,
                statusEntrevista = entr.StatusEntrevista,
                tipoEntrevistaId = entr.TipoEntrevistaId,
                nomeTipoEntrevista = entr.TipoEntrevista?.Nome ?? string.Empty,
                //nomeEntrevistador = nomeEntrevistador2
                entrevistador = entr.Gestor.Select(varAux =>
                {
                    return new GestorDTO()
                    {
                        gestorId = varAux.UsuarioId,
                        nomeGestor = varAux.Nome,

                    };
                }).First() ?? new GestorDTO(),

                analista = analistaRHFK != null ?
                    new AnalistaRHDTO
                    {
                        analistaId = analistaRHFK.UsuarioId,
                        nomeAnalistaRh = analistaRHFK.Nome
                    }
                : new AnalistaRHDTO(),


                ListaCandidatos = entr.Candidato?.Select(c => new CandidatoDTO_Resumido
                {
                    candidatoId = c.UsuarioId,
                    nomeCandidato = c.Nome,
                    email = c.Email
                }).ToList() ?? new List<CandidatoDTO_Resumido>()

            };
        }
        public static LerEntrevistaDTO LerDTO(Entrevista entrevista)
        {
            DateOnly hoje = DateOnly.FromDateTime(DateTime.Today);
 
            
            Usuario? analistaRHFK = entrevista.ProcessoSeletivo?.Vaga?.AnalistaRhNavigation;            
            // var teste = entrevista.
            return new LerEntrevistaDTO
            {
                entrevistaId = entrevista.EntrevistaId,
                tituloEntrevista = entrevista.NomeEntrevista,
                dataInicio = entrevista.HorarioInicio,
                dataEncerra = entrevista.HorarioFim,
                statusEntrevista = entrevista.StatusEntrevista,
                ProcessoSeletivoId = entrevista.ProcessoSeletivoId,
                tipoEntrevistaId = entrevista.TipoEntrevistaId,
                nomeTipoEntrevista = entrevista.TipoEntrevista?.Nome ?? string.Empty,
                linkEntrevista = entrevista.EntrevistaLink,
                isOnce = entrevista.IsOnlyOne,
                ListaCandidatos = entrevista.Candidato?.Select(varAux =>
                {
                    var info = varAux.InformacaoCandidato?.FirstOrDefault();

                    int idade = 0;
                    if (info != null)
                    {
                        idade = hoje.Year - info.DataNascimento.Year;
                        if (info.DataNascimento > hoje.AddYears(-idade))
                            idade--;
                    }

                    return new CandidatoDTO
                    {
                        candidatoId = varAux.UsuarioId,
                        nomeCandidato = varAux.Nome,
                        email = varAux.Email,
                        telefone = info?.Telefone ?? string.Empty,
                        idade = idade,
                        descricao = info?.Resumo ?? string.Empty,
                        localizacao = info?.Endereco ?? string.Empty, // coluna nullable em informacao_candidato
                        contatos = ObterContatos(info?.Contato)
                    };
                }).ToList() ?? new List<CandidatoDTO>(),
                
                listaComentarios = entrevista.Comentario?.Select(varAux =>
                {
                    return new ComentarioDTO
                    {
                        comentarioId = varAux.ComentarioId,
                        conteudoComentario = varAux.Texto,
                        nomeGestor = varAux.Gestor?.Nome ?? string.Empty,
                        dataComentario = varAux.DataComentario,
                        entrevistaId = entrevista.EntrevistaId
                    };
                }).ToList() ?? new List<ComentarioDTO>(),
                
                listaGestores = entrevista.Gestor?.Select(varAux =>
                {
                    return new GestorDTO()
                    {
                        gestorId = varAux.UsuarioId,
                        nomeGestor = varAux.Nome

                    };
                }).ToList() ?? new List<GestorDTO>(),
                
                listaAnalistas = analistaRHFK != null ? new List<AnalistaRHDTO>()
                {
                    new AnalistaRHDTO()
                    {
                        analistaId = analistaRHFK.UsuarioId,
                        nomeAnalistaRh = analistaRHFK.Nome
                    }
                } 
                    : new List<AnalistaRHDTO>()
            };
        }

        //? contato é um jsonb nullable: aceita ["email", "linkedin"] ou [{"tipo": "...", "valor": "..."}]
        private static List<string> ObterContatos(string? contatoJson)
{
    if (string.IsNullOrWhiteSpace(contatoJson))
        return new List<string>();

    try
    {
        using JsonDocument documento = JsonDocument.Parse(contatoJson);
        JsonElement raiz = documento.RootElement;
        var contatos = new List<string>();

        switch (raiz.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty propriedade in raiz.EnumerateObject())
                {
                    if (propriedade.Value.ValueKind == JsonValueKind.String)
                        AdicionarSeValido(contatos, propriedade.Value.GetString());
                    else if (propriedade.Value.ValueKind == JsonValueKind.Number)
                        contatos.Add(propriedade.Value.GetRawText());
                }
                break;

            case JsonValueKind.Array:
                foreach (JsonElement item in raiz.EnumerateArray())
                {
                    switch (item.ValueKind)
                    {
                        case JsonValueKind.String:
                            AdicionarSeValido(contatos, item.GetString());
                            break;

                        case JsonValueKind.Number:
                            contatos.Add(item.GetRawText());
                            break;

                        case JsonValueKind.Object:
                            string? texto = null;
                            foreach (string chave in new[] { "valor", "value", "descricao", "contato" })
                            {
                                if (item.TryGetProperty(chave, out JsonElement valor) && valor.ValueKind == JsonValueKind.String)
                                {
                                    texto = valor.GetString();
                                    break;
                                }
                            }

                            if (texto != null)
                            {
                                AdicionarSeValido(contatos, texto);
                                break;
                            }

                            foreach (JsonProperty propriedade in item.EnumerateObject())
                                if (propriedade.Value.ValueKind == JsonValueKind.String)
                                    AdicionarSeValido(contatos, propriedade.Value.GetString());
                            break;
                    }
                }
                break;

            case JsonValueKind.String:
                AdicionarSeValido(contatos, raiz.GetString());
                break;
        }

        return contatos;
    }
    catch (JsonException)
    {
        return new List<string>();
    }
}

        private static void AdicionarSeValido(List<string> contatos, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor))
                contatos.Add(valor.Trim());
        }
    }
}