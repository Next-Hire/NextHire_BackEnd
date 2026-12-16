using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace NextHire_API.Applications.Email
{
    public class EmailOutboxWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EmailOutboxWorker> _logger;

        public EmailOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            bool habilitado = !bool.TryParse(Environment.GetEnvironmentVariable("EMAIL_OUTBOX_ENABLED"), out bool valor) || valor;
            if (!habilitado)
            {
                _logger.LogInformation("Outbox de e-mails desabilitada (EMAIL_OUTBOX_ENABLED=false).");
                return;
            }

            int intervalo = int.TryParse(Environment.GetEnvironmentVariable("EMAIL_OUTBOX_INTERVAL_SECONDS"), out int valorIntervalo) ? valorIntervalo : 30;
            bool? tabelaOk = null;
            DateTime proximaVerificacao = DateTime.MinValue;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using IServiceScope scope = _scopeFactory.CreateScope();

                    if (tabelaOk != true && DateTime.UtcNow >= proximaVerificacao)
                    {
                        EmailOutboxStore store = scope.ServiceProvider.GetRequiredService<EmailOutboxStore>();
                        tabelaOk = await store.TabelaExisteAsync(stoppingToken);
                        proximaVerificacao = DateTime.UtcNow.AddMinutes(5);
                        if (tabelaOk == false)
                            _logger.LogWarning("Tabela email_outbox ausente; worker aguardando schema (defina EMAIL_OUTBOX_ENABLED=false para desligar).");
                    }

                    if (tabelaOk == true)
                    {
                        IEmailService email = scope.ServiceProvider.GetRequiredService<IEmailService>();
                        await email.ProcessarPendentesAsync(20, stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    tabelaOk = null;
                    _logger.LogError(ex, "Erro ao processar outbox de e-mails");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(intervalo), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
