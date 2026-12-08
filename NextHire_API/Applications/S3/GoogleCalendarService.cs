using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using NextHire_API.Exceptions;

namespace NextHire_API.Applications.S3
{
    public interface IGoogleCalendarRepository
    {
        Task<string> gerarURL(string titulo, DateTime inicio, DateTime fim, IEnumerable<string> emailParticipantes);
    }

    public class GoogleCalendarService : IGoogleCalendarRepository
    {
        private static string ObterEnv(string chave)
        {
            string? valor = Environment.GetEnvironmentVariable(chave);

            if (string.IsNullOrWhiteSpace(valor))
                throw new DomainException($"Variável de ambiente [{chave}] não configurada.");

            return valor;
        }

        public async Task<string> gerarURL(string titulo, DateTime inicio, DateTime fim, IEnumerable<string> emailsParticipantes)
        {
            string clientId = ObterEnv("GOOGLE_URL_ID_CLIENT_Calendario");
            string clientSecret = ObterEnv("GOOGLE_URL_CLIENT_SECRET_Calendario");
            string refreshToken = ObterEnv("GOOGLE_URL_REFRESH_TOKEN_Calendario");

            using var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = clientId,
                    ClientSecret = clientSecret
                },
                Scopes = new[] { CalendarService.Scope.CalendarEvents }
            });

            var credential = new UserCredential(flow, "user", new TokenResponse
            {
                RefreshToken = refreshToken
            });

            using var service = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "NextHire API"
            });

            TimeZoneInfo fusoBr = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

            DateTimeOffset inicioBr = inicio.Kind == DateTimeKind.Utc
                ? TimeZoneInfo.ConvertTime(new DateTimeOffset(inicio), fusoBr)
                : new DateTimeOffset(DateTime.SpecifyKind(inicio, DateTimeKind.Unspecified), fusoBr.GetUtcOffset(inicio));

            DateTimeOffset fimBr = fim.Kind == DateTimeKind.Utc
                ? TimeZoneInfo.ConvertTime(new DateTimeOffset(fim), fusoBr)
                : new DateTimeOffset(DateTime.SpecifyKind(fim, DateTimeKind.Unspecified), fusoBr.GetUtcOffset(fim));

            var novoEvento = new Event
            {
                Summary = titulo,
                Start = new EventDateTime
                {
                    DateTimeDateTimeOffset = inicioBr,
                    TimeZone = "America/Sao_Paulo"
                },
                End = new EventDateTime
                {
                    DateTimeDateTimeOffset = fimBr,
                    TimeZone = "America/Sao_Paulo"
                },
                Attendees = emailsParticipantes
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .Distinct()
                    .Select(email => new EventAttendee { Email = email.Trim() })
                    .ToList(),
                ConferenceData = new ConferenceData
                {
                    CreateRequest = new CreateConferenceRequest
                    {
                        RequestId = Guid.NewGuid().ToString(),
                        ConferenceSolutionKey = new ConferenceSolutionKey
                        {
                            Type = "hangoutsMeet"
                        }
                    }
                }
            };

            var request = service.Events.Insert(novoEvento, "primary");
            request.ConferenceDataVersion = 1;

            // Use .All para o Google enviar o convite na agenda/e-mail deles,
            // ou .None para apenas liberar a entrada direta no Meet sem disparar e-mail do Google
            request.SendUpdates = EventsResource.InsertRequest.SendUpdatesEnum.All;

            Event eventoCriado = await request.ExecuteAsync();

            if (string.IsNullOrEmpty(eventoCriado.HangoutLink))
                throw new DomainException("O Google Calendar criou o evento, mas não retornou um link do meet.");

            return eventoCriado.HangoutLink;
        }
    }
}