using System.Text.Json;
using Herkules.Infrastructure.Contexts;
using Herkules.Infrastructure.Entities;
using Herkules.Platform.Application.Core.Common;
using Herkules.Platform.Application.Core.Simulation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Herkules.Platform.Application.Core.Behaviours;

public class CqrsLoggingBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> 
    where TRequest : IMessage
    where TResponse : IResultBase
{
    private readonly ILogger _logger;
    private readonly IDbContextFactory<HerkulesDbContext> _dbContextFactory;
    private readonly ISimulation _simulation;
    private readonly IOptionsSnapshot<CqrsLoggingOptions> _options;

    public CqrsLoggingBehaviour(ILogger<CqrsLoggingBehaviour<TRequest, TResponse>> logger, IDbContextFactory<HerkulesDbContext> dbContextFactory, ISimulation simulation, IOptionsSnapshot<CqrsLoggingOptions> options)
    {
        _logger = logger;
        _dbContextFactory = dbContextFactory;
        _simulation = simulation;
        _options = options;
    }

    public async ValueTask<TResponse> Handle(TRequest request, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var response = await next(request, cancellationToken);
        stopwatch.Stop();
        
        // Skip logging for excluded namespaces
        if (_options.Value.ExcludedNamespaces?.Any(ns => typeof(TRequest).Namespace?.StartsWith(ns, StringComparison.OrdinalIgnoreCase) == true) == true)
            return response;
        
        // Skip logging for excluded names
        if (_options.Value.ExcludedNames?.Any(name => typeof(TRequest).Name.Contains(name, StringComparison.OrdinalIgnoreCase)) == true)
            return response;

        var cqrsLog = new CqrsLog
        {
            Timestamp = DateTimeOffset.UtcNow,
            Namespace = typeof(TRequest).Namespace ?? "Unknown",
            Name = typeof(TRequest).Name,
            DurationMilliseconds = stopwatch.ElapsedMilliseconds,
            IsSuccess = response.IsSuccess,
            IsSimulation = _simulation.IsEnabled
        };

        var requestJsonResult = Result.Try(() => JsonSerializer.Serialize(request, CqrsJsonSerializerOptions.Default));
        if (requestJsonResult.IsFailed)
            return response;
        cqrsLog.InputJson = requestJsonResult.Value;
        
        if (cqrsLog.IsSuccess)
        {
            var responseValue = response.GetType().GetProperty("Value")?.GetValue(response);
            if (responseValue is not null)
            {
                var responseValueSerializationResult = Result.Try(() => JsonSerializer.Serialize(responseValue, CqrsJsonSerializerOptions.Default));
                if (responseValueSerializationResult.IsFailed)
                {
                    _logger.LogWarning("Failed to serialize response for logging: {@Result}", responseValueSerializationResult);
                    cqrsLog.OutputJson = null;
                }
                else
                {
                    var responseJson = responseValueSerializationResult.Value;
                    cqrsLog.OutputJson = responseJson;
                }
            }
        }
        else
        {
            var errorSerializationResult = Result.Try(() => JsonSerializer.Serialize(response.Errors, CqrsJsonSerializerOptions.Default));
            if (errorSerializationResult.IsFailed)
            {
                _logger.LogWarning("Failed to serialize errors for logging: {@Result}", errorSerializationResult);
                cqrsLog.OutputJson = null;
                cqrsLog.Errors = null;
            }
            else
            {
                cqrsLog.OutputJson = null;
                cqrsLog.Errors = errorSerializationResult.Value;
            }
        }
        
        var createDbContextResult = await Result.Try(() => _dbContextFactory.CreateDbContextAsync(CancellationToken.None));
        if (createDbContextResult.IsFailed)
        {
            _logger.LogWarning("Failed to create DbContext for CQRS logging: {@Result}", createDbContextResult);
            return response;
        }
        await using var dbContext = createDbContextResult.Value;
        
        try
        {
            dbContext.CqrsLogs.Add(cqrsLog);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Failed to save CQRS log to database");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while saving CQRS log to database");
        }
        
        return response;
    }
    
    
}