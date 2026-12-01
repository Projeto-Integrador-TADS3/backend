namespace Utils;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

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
            Services.ProposalLockedException ex => (StatusCodes.Status409Conflict, ex.Message),
            ConflictException ex => (StatusCodes.Status409Conflict, ex.Message),
            NotFoundException ex => (StatusCodes.Status404NotFound, ex.Message),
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

public sealed class DomainException(string message) : Exception(message);

public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Registro alterado por outra pessoa desde que foi carregado (409).</summary>
public sealed class ConflictException(string message) : Exception(message);
