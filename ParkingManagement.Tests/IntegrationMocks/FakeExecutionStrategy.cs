using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ParkingManagement.Tests.IntegrationMocks;

public class FakeExecutionStrategy : IExecutionStrategy
{
    public bool RetriesOnFailure => false;

    public TResult Execute<TState, TResult>(
        TState state, 
        Func<DbContext, TState, TResult> operation, 
        Func<DbContext, TState, ExecutionResult<TResult>>? verifySucceeded)
    {
        return operation(null!, state);
    }

    public Task<TResult> ExecuteAsync<TState, TResult>(
        TState state, 
        Func<DbContext, TState, CancellationToken, Task<TResult>> operation, 
        Func<DbContext, TState, CancellationToken, Task<ExecutionResult<TResult>>>? verifySucceeded, 
        CancellationToken cancellationToken)
    {
        return operation(null!, state, cancellationToken);
    }
}
