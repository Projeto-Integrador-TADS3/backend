namespace Commands;

using MediatR;

public record HealthCheckCommand() : IRequest<HealthCheckResponse>;

public record HealthCheckResponse(
    string Status,
    string Message,
    DateTime Timestamp);

public class HealthCheckCommandHandler : IRequestHandler<HealthCheckCommand, HealthCheckResponse>
{
    private readonly ILogger<HealthCheckCommandHandler> _logger;

    public HealthCheckCommandHandler(ILogger<HealthCheckCommandHandler> logger)
    {
        _logger = logger;
    }

    public Task<HealthCheckResponse> Handle(HealthCheckCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Health check executado");

        return Task.FromResult(new HealthCheckResponse(
            Status: "Healthy",
            Message: "Aplicação rodando normalmente",
            Timestamp: DateTime.UtcNow
        ));
    }
}
