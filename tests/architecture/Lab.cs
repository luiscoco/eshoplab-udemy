global using System.Net;
global using System.Net.Http.Json;
global using System.Text;
global using System.Text.Json;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Npgsql;
global using Polly;
global using Polly.CircuitBreaker;
global using Polly.Retry;
global using Polly.Timeout;
global using RabbitMQ.Client;
global using RabbitMQ.Client.Events;
global using Yarp.ReverseProxy.Configuration;

internal static class Lab
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public static readonly DateTimeOffset Now = new(2031, 2, 8, 12, 0, 0, TimeSpan.Zero);

    public static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static byte[] Json<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
    public static T Read<T>(ReadOnlySpan<byte> payload) =>
        JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("A workshop message had no content.");

    public static WebApplicationBuilder HttpBuilder()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        return builder;
    }

    public static HttpClient Client(WebApplication app) => new()
    {
        BaseAddress = new Uri(app.Urls.Single()),
        Timeout = TimeSpan.FromSeconds(15),
    };

    public static Task<IConnection> Broker()
    {
        var uri = new Uri(Environment.GetEnvironmentVariable("ARCH_WORKSHOP_RABBIT")
            ?? throw new InvalidOperationException("Start the workshop RabbitMQ with run.cjs."));
        Check(uri.Host == "127.0.0.1", "Only the local workshop broker can be used.");
        return new ConnectionFactory { Uri = uri, AutomaticRecoveryEnabled = false }.CreateConnectionAsync();
    }

    public static NpgsqlCommand Sql(NpgsqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }

    public static async Task<int> Execute(NpgsqlConnection connection, string sql, params (string, object)[] parameters)
    {
        await using var command = Sql(connection, sql, parameters);
        return await command.ExecuteNonQueryAsync();
    }

    public static async Task<T> Scalar<T>(NpgsqlConnection connection, string sql, params (string, object)[] parameters)
    {
        await using var command = Sql(connection, sql, parameters);
        return (T)(await command.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("The workshop query returned no result."));
    }
}

internal sealed class WorkshopDatabase : IAsyncDisposable
{
    private readonly string _admin;
    private readonly string _schema = $"workshop_{Guid.NewGuid():N}";
    private readonly NpgsqlDataSource _source;

    private WorkshopDatabase(string admin)
    {
        _admin = admin;
        var scope = new NpgsqlConnectionStringBuilder(admin) { SearchPath = _schema };
        _source = NpgsqlDataSource.Create(scope.ConnectionString);
    }

    public static async Task<WorkshopDatabase> Create()
    {
        var admin = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ARCH_WORKSHOP_POSTGRES")
            ?? throw new InvalidOperationException("Start the workshop Postgres with run.cjs."));
        Lab.Check(admin.Host == "127.0.0.1" && admin.Database == "workshop", "Use the local workshop database.");
        var database = new WorkshopDatabase(admin.ConnectionString);
        try
        {
            await using var connection = new NpgsqlConnection(admin.ConnectionString);
            await connection.OpenAsync();
            await Lab.Execute(connection, $"CREATE SCHEMA {database._schema}");
            return database;
        }
        catch
        {
            await database._source.DisposeAsync();
            throw;
        }
    }

    public ValueTask<NpgsqlConnection> OpenAsync() => _source.OpenConnectionAsync();

    public async ValueTask DisposeAsync()
    {
        await _source.DisposeAsync();
        await using var connection = new NpgsqlConnection(_admin);
        await connection.OpenAsync();
        await Lab.Execute(connection, $"DROP SCHEMA IF EXISTS {_schema} CASCADE");
    }
}
