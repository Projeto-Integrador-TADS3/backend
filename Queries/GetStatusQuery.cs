namespace Queries;

using MediatR;

public record GetStatusQuery() : IRequest<StatusResponse>;

public record StatusResponse(
    string Environment,
    string Version,
    string DatabaseStatus,
    DateTime Timestamp);

public class GetStatusQueryHandler : IRequestHandler<GetStatusQuery, StatusResponse>
{
    private readonly IHostEnvironment _env;

    public GetStatusQueryHandler(IHostEnvironment env)
    {
        _env = env;
    }

    public Task<StatusResponse> Handle(GetStatusQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new StatusResponse(
            Environment: _env.EnvironmentName,
            Version: "1.0.0",
            DatabaseStatus: "Connected",
            Timestamp: DateTime.UtcNow
        ));
    }
}
