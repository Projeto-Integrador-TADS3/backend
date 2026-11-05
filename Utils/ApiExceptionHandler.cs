namespace Utils;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

/// <summary>
/// Rede de segurança para exceções que escapam dos controllers: regra de negócio vira 400,
/// conflito de gravação simultânea vira 409 e o resto vira 500 sem expor detalhes internos.
/// Resposta sempre no formato { message } que o front já lê.
/// </summary>
public sealed class ApiExceptionHandler : IExceptionHandler
{
    private const int MySqlDuplicateKey = 1062;
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, message) = exception switch
        {
            DomainException ex => (StatusCodes.Status400BadRequest, ex.Message),
            ArgumentException ex => (StatusCodes.Status400BadRequest, ex.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, ConflictMessage),
            DbUpdateException { InnerException: MySqlException { Number: MySqlDuplicateKey } } => (StatusCodes.Status409Conflict, ConflictMessage),
            _ => (StatusCodes.Status500InternalServerError, "Erro inesperado. Tente novamente em instantes.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Erro não tratado em {Path}", context.Request.Path);
        }

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { message }, cancellationToken);
        return true;
    }

    private const string ConflictMessage =
        "Este registro foi alterado por outra pessoa ao mesmo tempo. Recarregue a página e tente novamente.";
}

/// <summary>Violação de regra de negócio (ex.: revisar proposta substituída). Vira 400.</summary>
public sealed class DomainException(string message) : Exception(message);
