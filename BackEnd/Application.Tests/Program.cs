using Application.Abstractions.Behaviors;
using Application.Abstractions.Pageination;
using Application.Abstractions.Persistence;
using Domain.Common;
using MediatR;
using Domain.Abstractions.Contracts;
using Domain.Entities.Departments;
using Infrastructure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Application.Extensions;
using AutoMapper;

// Match the API bootstrap for the existing Project<TResponse>() extension.
var mapperServices = new ServiceCollection();
mapperServices.AddLogging();
mapperServices.AddAutoMapper(configuration => configuration.AddMaps(typeof(Application.DependencyInjection).Assembly));
using var mapperProvider = mapperServices.BuildServiceProvider();
AutoMapperExtensions.Mapper = mapperProvider.GetRequiredService<IMapper>();
AutoMapperExtensions.Mapper.ConfigurationProvider.AssertConfigurationIsValid();

// The SQL integration check is explicit and separate from the default regressions.
if (args.Contains("--sql-auth-acceptance")) return await AuthSeedTests.SqlRoleAcceptance();
if (args.Contains("--sql-component-acceptance")) return await EmployeeCreateTests.SqlAcceptance();
if (args.Contains("--sql-department-acceptance")) return await EmployeeBrowseTests.SqlAcceptance();

// Run all tests with dotnet run --project BackEnd/Application.Tests.
var tests = new (string Name, Func<Task> Run)[]
{
    ("Successful command saves once before committing", Success),
    ("Failed Result rolls back without saving", () => Failure(Result.Failure(Error.NullValue))),
    ("Failed generic Result rolls back without saving", () => Failure(Result.Failure<int>(Error.NullValue))),
    ("Query bypasses persistence", Query),
    ("Nested command leaves transaction ownership to outer pipeline", Nested),
    ("Handler exception propagates after rollback", () => ExceptionCase("handler")),
    ("Save exception propagates after rollback", () => ExceptionCase("save")),
    ("Commit exception propagates after rollback", () => ExceptionCase("commit")),
    ("Cancellation rolls back with an uncancelled token", Cancellation),
    ("Cancellation before save prevents commit", () => PersistenceCancellation(false)),
    ("Cancellation before commit rolls back", () => PersistenceCancellation(true)),
    ("Rollback failure preserves original exception", RollbackFailure),
    ("Begin failure propagates without running handler", BeginFailure),
    ("Non-Result command commits", NonResult),
    ("Failed command cannot leak changes into a later command", FailedThenSuccessful),
    ("Nested failed Result discards pending changes", () => NestedFailure(false)),
    ("Nested exception discards pending changes", () => NestedFailure(true)),
    ("Scoped manager discards changes tracked by both repositories", ScopedPersistence),
    ("Pagination response contract is unchanged", Pagination)
};
var failures = 0;
var allTests = tests.Concat(PersistenceTests.Cases).Concat(ErrorHandlingTests.Cases).Concat(EmployeeBrowseTests.Cases).Concat(EmployeeCreateTests.Cases).Concat(EmployeeUpdateTests.Cases).Concat(EmployeeDeleteTests.Cases).Concat(EmployeePayslipApiTests.Cases).Concat(AuthSeedTests.Cases).Concat(AuthApiTests.Cases).Concat(EmployeeListQueryTests.Cases).ToArray();
foreach (var test in allTests)
{
    try { await test.Run(); Console.WriteLine($"PASS {test.Name}"); }
    catch (Exception exception) { failures++; Console.Error.WriteLine($"FAIL {test.Name}: {exception}"); }
}
Console.WriteLine($"{allTests.Length - failures}/{allTests.Length} tests passed.");
return failures == 0 ? 0 : 1;

static void Check(bool condition, string message = "Assertion failed")
{
    if (!condition) throw new InvalidOperationException(message);
}

static async Task Success()
{
    var mock = new PersistenceMock();
    using var cts = new CancellationTokenSource();
    var response = Result.Success();
    var actual = await new TransactionBehavior<TestCommand, Result>(mock).Handle(
        new(), () => { mock.Events.Add("handler"); return Task.FromResult(response); }, cts.Token);
    Check(ReferenceEquals(actual, response));
    Check(string.Join(",", mock.Events) == "begin,handler,save,commit,dispose");
    Check(mock.BeginToken == cts.Token && mock.SaveToken == cts.Token && mock.CommitToken == cts.Token);
}

static async Task Failure(Result response)
{
    var mock = new PersistenceMock { PendingChanges = 1 };
    var actual = await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () => Task.FromResult(response), default);
    Check(ReferenceEquals(actual, response));
    Check(string.Join(",", mock.Events) == "begin,rollback,dispose");
    Check(mock.PendingChanges == 0 && mock.Discards == 1);
}

static async Task Query()
{
    var mock = new PersistenceMock();
    await new TransactionBehavior<TestQuery, Result>(mock).Handle(new(), () => Task.FromResult(Result.Success()), default);
    Check(mock.Events.Count == 0 && mock.ActiveChecks == 0);
}

static async Task Nested()
{
    var mock = new PersistenceMock { HasActiveTransaction = true };
    await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () => Task.FromResult(Result.Success()), default);
    Check(mock.Events.Count == 0 && mock.ActiveChecks == 1);
}

static async Task ExceptionCase(string stage)
{
    var expected = new InvalidOperationException(stage);
    var mock = new PersistenceMock { FailureStage = stage, Exception = expected, PendingChanges = 1 };
    try
    {
        await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(),
            () => stage == "handler" ? Task.FromException<Result>(expected) : Task.FromResult(Result.Success()), default);
        throw new Exception("Expected exception");
    }
    catch (InvalidOperationException actual) { Check(ReferenceEquals(actual, expected)); }
    var expectedEvents = stage switch
    {
        "save" => "begin,save,rollback,dispose",
        "commit" => "begin,save,commit,rollback,dispose",
        _ => "begin,rollback,dispose"
    };
    Check(string.Join(",", mock.Events) == expectedEvents);
    Check(mock.PendingChanges == 0 && mock.Discards == 1);
}

static async Task Cancellation()
{
    using var cts = new CancellationTokenSource();
    var mock = new PersistenceMock();
    try
    {
        await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () =>
        {
            cts.Cancel();
            return Task.FromCanceled<Result>(cts.Token);
        }, cts.Token);
        throw new Exception("Expected cancellation");
    }
    catch (OperationCanceledException actual) { Check(actual.CancellationToken == cts.Token); }
    Check(string.Join(",", mock.Events) == "begin,rollback,dispose");
    Check(mock.RollbackToken == CancellationToken.None);
}

static async Task RollbackFailure()
{
    var expected = new InvalidOperationException("handler");
    var mock = new PersistenceMock { FailureStage = "rollback" };
    try
    {
        await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () => Task.FromException<Result>(expected), default);
        throw new Exception("Expected exception");
    }
    catch (InvalidOperationException actual) { Check(ReferenceEquals(expected, actual)); }
    Check(mock.Events.Last() == "dispose");
    Check(mock.Discards == 1);
}

static async Task PersistenceCancellation(bool duringSave)
{
    using var cts = new CancellationTokenSource();
    var mock = new PersistenceMock { AfterSave = duringSave ? () => cts.Cancel() : null };
    try
    {
        await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () =>
        {
            if (!duringSave) cts.Cancel();
            return Task.FromResult(Result.Success());
        }, cts.Token);
        throw new Exception("Expected cancellation");
    }
    catch (OperationCanceledException actual) { Check(actual.CancellationToken == cts.Token); }
    Check(string.Join(",", mock.Events) == (duringSave
        ? "begin,save,commit,rollback,dispose" : "begin,save,rollback,dispose"));
    Check(mock.RollbackToken == CancellationToken.None);
}

static async Task BeginFailure()
{
    var expected = new InvalidOperationException("begin");
    var mock = new PersistenceMock { FailureStage = "begin", Exception = expected };
    try
    {
        await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(), () => throw new Exception("Handler must not run"), default);
        throw new Exception("Expected exception");
    }
    catch (InvalidOperationException actual) { Check(ReferenceEquals(expected, actual)); }
    Check(string.Join(",", mock.Events) == "begin");
    Check(mock.Discards == 1);
}

static async Task NonResult()
{
    var mock = new PersistenceMock();
    var result = await new TransactionBehavior<ValueCommand, int>(mock).Handle(new(), () => Task.FromResult(42), default);
    Check(result == 42 && string.Join(",", mock.Events) == "begin,save,commit,dispose");
}

static Task Pagination()
{
    var page = new PageinatedList<int>([1, 2], 2, 2, 5);
    Check(page.Items.SequenceEqual([1, 2]) && page.PageNumber == 2 && page.PageCount == 3);
    Check(page.HasPreviousPage && page.HasNextPage);
    var empty = new PageinatedList<int>([], 1, 2, 0);
    Check(empty.PageCount == 0 && !empty.HasPreviousPage && !empty.HasNextPage);
    return Task.CompletedTask;
}

static async Task FailedThenSuccessful()
{
    var mock = new PersistenceMock();
    var behavior = new TransactionBehavior<TestCommand, Result>(mock);
    await behavior.Handle(new(), () =>
    {
        mock.PendingChanges = 7;
        return Task.FromResult(Result.Failure(Error.NullValue));
    }, default);
    Check(mock.PendingChanges == 0);
    await behavior.Handle(new(), () =>
    {
        mock.PendingChanges++;
        return Task.FromResult(Result.Success());
    }, default);
    Check(mock.SavedChanges == 1 && mock.Events.Count(e => e == "save") == 1);
}

static async Task NestedFailure(bool throws)
{
    var mock = new PersistenceMock { HasActiveTransaction = true, PendingChanges = 1 };
    var expected = new InvalidOperationException("Nested failure");
    try
    {
        var response = await new TransactionBehavior<TestCommand, Result>(mock).Handle(new(),
            () => throws ? Task.FromException<Result>(expected) : Task.FromResult(Result.Failure(Error.NullValue)), default);
        Check(!throws && response.IsFailure);
    }
    catch (InvalidOperationException actual) { Check(throws && ReferenceEquals(actual, expected)); }
    Check(mock.PendingChanges == 0 && mock.Discards == 1 && mock.Events.Count == 0);
}

static async Task ScopedPersistence()
{
    var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=PersistenceTests;Trusted_Connection=True;TrustServerCertificate=True",
        ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters"
    }).Build();
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddInfrastructure(configuration);
    await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    await using var scope = provider.CreateAsyncScope();
    var manager = scope.ServiceProvider.GetRequiredService<ITransactionManager>();
    Check(ReferenceEquals(manager, scope.ServiceProvider.GetRequiredService<ITransactionManager>()));
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await scope.ServiceProvider.GetRequiredService<IDepartmentRepository>().AddAsync(new Department { Id = Guid.NewGuid(), Name = Guid.NewGuid().ToString() });
    await scope.ServiceProvider.GetRequiredService<IGenericRepository<Department>>().AddAsync(new Department { Id = Guid.NewGuid(), Name = Guid.NewGuid().ToString() });
    Check(context.ChangeTracker.Entries<Department>().Count() == 2);
    manager.DiscardChanges();
    Check(!context.ChangeTracker.Entries().Any());
    await using var otherScope = provider.CreateAsyncScope();
    Check(!ReferenceEquals(context, otherScope.ServiceProvider.GetRequiredService<ApplicationDbContext>()));
    Check(!ReferenceEquals(manager, otherScope.ServiceProvider.GetRequiredService<ITransactionManager>()));
}

sealed record TestCommand : IRequest<Result>;
sealed record TestQuery : IRequest<Result>;
sealed record ValueCommand : IRequest<int>;

sealed class PersistenceMock : ITransactionManager, ITransaction
{
    public List<string> Events { get; } = [];
    private bool _active;
    public int ActiveChecks { get; private set; }
    public bool HasActiveTransaction { get { ActiveChecks++; return _active; } init => _active = value; }
    public string? FailureStage { get; init; }
    public Exception Exception { get; init; } = new InvalidOperationException("Mock failure");
    public Action? AfterSave { get; init; }
    public CancellationToken BeginToken, SaveToken, CommitToken, RollbackToken;

    private void Record(string stage)
    {
        Events.Add(stage);
        if (FailureStage == stage) throw Exception;
    }

    public Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        BeginToken = cancellationToken;
        Record("begin");
        return Task.FromResult<ITransaction>(this);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveToken = cancellationToken;
        Record("save");
        cancellationToken.ThrowIfCancellationRequested();
        AfterSave?.Invoke();
        SavedChanges += PendingChanges;
        PendingChanges = 0;
        return Task.FromResult(1);
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        CommitToken = cancellationToken;
        Record("commit");
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        RollbackToken = cancellationToken;
        Record("rollback");
        return Task.CompletedTask;
    }

    public void DiscardChanges() { PendingChanges = 0; Discards++; }
    public int PendingChanges { get; set; }
    public int SavedChanges { get; private set; }
    public int Discards { get; private set; }

    public ValueTask DisposeAsync() { Record("dispose"); return ValueTask.CompletedTask; }
}
