using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Bookstore.IntegrationTests;

public sealed class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly Dictionary<string, string?> _settings;
    private readonly bool _ownsDatabase;

    public string? SqliteDatabasePath { get; }

    public TestAppFactory(
        string environment,
        Dictionary<string, string?> settings,
        string? sqliteDatabasePath = null)
    {
        _environment = environment;
        _settings = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase);

        if (sqliteDatabasePath is null)
        {
            SqliteDatabasePath = Path.Combine(
                Path.GetTempPath(),
                $"bookstore-tests-{Guid.NewGuid():N}.db");
            _ownsDatabase = true;
            _settings["Database:Provider"] = "Sqlite";
            _settings["ConnectionStrings:Sqlite"] = $"Data Source={SqliteDatabasePath}";
        }
        else
        {
            SqliteDatabasePath = sqliteDatabasePath;
            _ownsDatabase = false;
            _settings["Database:Provider"] = "Sqlite";
            _settings["ConnectionStrings:Sqlite"] = $"Data Source={SqliteDatabasePath}";
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        foreach (var setting in _settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(_settings);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _ownsDatabase && SqliteDatabasePath is not null)
        {
            TryDelete(SqliteDatabasePath);
            TryDelete(SqliteDatabasePath + "-shm");
            TryDelete(SqliteDatabasePath + "-wal");
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
