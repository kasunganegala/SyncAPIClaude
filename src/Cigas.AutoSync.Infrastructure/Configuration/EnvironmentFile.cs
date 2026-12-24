using System.Globalization;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.Configuration;

/// <summary>
/// Environment-specific values (database login, certificates, gateway nodes, logging) live in one .env file
/// per environment (development, QA, UAT, production) instead of in appsettings.
/// <see cref="Load"/> reads the file into environment variables before the host starts; a variable that
/// is already set (for example on the IIS app pool or the Windows service) wins over the file.
/// <see cref="AddEnvironmentFileSettings"/> then maps those variables onto the configuration keys the app binds.
/// </summary>
public static class EnvironmentFile
{
    /// <summary>Full path of the loaded .env file, or null when none was found.</summary>
    public static string? LoadedPath { get; private set; }

    /// <summary>
    /// Finds the .env file (CIGAS_ENV_FILE, else the first .env in the app folder or a parent folder, else in
    /// the current folder or a parent) and copies its values into environment variables that are not set yet.
    /// Call it before WebApplication.CreateBuilder so that ASPNETCORE_ENVIRONMENT in the file is honoured.
    /// </summary>
    public static string? Load()
    {
        string? path = Find();
        if (path is null)
        {
            return null;
        }

        foreach ((string key, string value) in Parse(File.ReadAllLines(path)))
        {
            if (Environment.GetEnvironmentVariable(key) is null)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }

        LoadedPath = path;
        return path;
    }

    /// <summary>
    /// Adds the environment-specific values to configuration, on top of appsettings. Empty values are skipped,
    /// so the defaults in appsettings and the settings classes apply. Relative paths are resolved against the
    /// folder of the .env file, so every app (and a Windows service, which starts in System32) finds the same files.
    /// </summary>
    public static IConfigurationManager AddEnvironmentFileSettings(this IConfigurationManager configuration)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        AddConnectionString(values);
        Map(values, EnvironmentVariableNames.LogMinimumLevel, EnvironmentConfigurationKeys.SerilogMinimumLevel);
        AddLogDirectory(values, configuration);

        MapPath(values, EnvironmentVariableNames.AgentCaCertificatePath, EnvironmentConfigurationKeys.EnrolmentCaCertificatePath);
        Map(values, EnvironmentVariableNames.AgentCaCertificatePassword, EnvironmentConfigurationKeys.EnrolmentCaCertificatePassword);
        Map(values, EnvironmentVariableNames.AgentDevelopmentCaEnabled, EnvironmentConfigurationKeys.EnrolmentAllowDevelopmentCa);
        values[EnvironmentConfigurationKeys.EnrolmentDevelopmentCaPath] = ResolvePath(
            Get(EnvironmentVariableNames.AgentDevelopmentCaPath)
            ?? configuration[EnvironmentConfigurationKeys.EnrolmentDevelopmentCaPath]
            ?? new EnrolmentSettings().DevelopmentCaPath);

        Map(values, EnvironmentVariableNames.AgentCertificateForwardingEnabled, EnvironmentConfigurationKeys.AllowForwardedCertificate);
        Map(values, EnvironmentVariableNames.AgentCertificateForwardingHeader, EnvironmentConfigurationKeys.CertificateForwardingHeader);

        AddGatewayNodes(values);
        Map(values, EnvironmentVariableNames.GatewayInternalApiKey, EnvironmentConfigurationKeys.GatewayInternalApiKey);
        Map(values, EnvironmentVariableNames.GatewayRequireServiceCertificate, EnvironmentConfigurationKeys.GatewayRequireServiceCertificate);
        MapPath(values, EnvironmentVariableNames.GatewayServiceCertificatePath, EnvironmentConfigurationKeys.GatewayServiceCertificatePath);
        Map(values, EnvironmentVariableNames.GatewayServiceCertificatePassword, EnvironmentConfigurationKeys.GatewayServiceCertificatePassword);
        Map(values, EnvironmentVariableNames.GatewayNodeName, EnvironmentConfigurationKeys.GatewayNodeName);
        Map(values, EnvironmentVariableNames.GatewayAgentPort, EnvironmentConfigurationKeys.GatewayAgentPort);
        Map(values, EnvironmentVariableNames.GatewayInternalPort, EnvironmentConfigurationKeys.GatewayInternalPort);
        MapPath(values, EnvironmentVariableNames.GatewayServerCertificatePath, EnvironmentConfigurationKeys.GatewayServerCertificatePath);
        Map(values, EnvironmentVariableNames.GatewayServerCertificatePassword, EnvironmentConfigurationKeys.GatewayServerCertificatePassword);
        AddList(values, EnvironmentVariableNames.GatewayAllowedServiceThumbprints, EnvironmentConfigurationKeys.GatewayAllowedServiceThumbprints);

        configuration.AddInMemoryCollection(values);
        return configuration;
    }

    /// <summary>
    /// Limits the host names the app answers to (ALLOWED_HOSTS). Web API only: the Agent Gateway reads the same .env
    /// but is called by its own internal host name, which this list does not contain.
    /// </summary>
    public static IConfigurationManager AddAllowedHosts(this IConfigurationManager configuration)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        Map(values, EnvironmentVariableNames.AllowedHosts, EnvironmentConfigurationKeys.AllowedHosts);
        configuration.AddInMemoryCollection(values);
        return configuration;
    }

    private static string? Find()
    {
        string? explicitPath = Environment.GetEnvironmentVariable(EnvironmentVariableNames.EnvironmentFilePath);
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return File.Exists(explicitPath) ? Path.GetFullPath(explicitPath) : null;
        }

        return FindUpwards(AppContext.BaseDirectory) ?? FindUpwards(Directory.GetCurrentDirectory());
    }

    private static string? FindUpwards(string start)
    {
        for (DirectoryInfo? folder = new(start); folder is not null; folder = folder.Parent)
        {
            string candidate = Path.Combine(folder.FullName, EnvironmentFileSyntax.FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>KEY=value lines; # starts a comment; values may be quoted; "export " is allowed.</summary>
    private static IEnumerable<(string Key, string Value)> Parse(IEnumerable<string> lines)
    {
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(EnvironmentFileSyntax.Comment, StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith(EnvironmentFileSyntax.ExportPrefix, StringComparison.Ordinal))
            {
                line = line[EnvironmentFileSyntax.ExportPrefix.Length..].TrimStart();
            }

            int equals = line.IndexOf(EnvironmentFileSyntax.Assignment);
            if (equals <= 0)
            {
                continue;
            }

            string key = line[..equals].Trim();
            string value = line[(equals + 1)..].Trim();
            if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
            {
                value = value[1..^1];
            }
            else
            {
                int comment = value.IndexOf(EnvironmentFileSyntax.InlineComment, StringComparison.Ordinal);
                if (comment >= 0)
                {
                    value = value[..comment].TrimEnd();
                }
            }

            yield return (key, value);
        }
    }

    private static string? Get(string name)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void Map(Dictionary<string, string?> values, string name, string key)
    {
        if (Get(name) is { } value)
        {
            values[key] = value;
        }
    }

    private static void MapPath(Dictionary<string, string?> values, string name, string key)
    {
        if (Get(name) is { } value)
        {
            values[key] = ResolvePath(value);
        }
    }

    private static string ResolvePath(string path)
    {
        string baseFolder = LoadedPath is null ? AppContext.BaseDirectory : Path.GetDirectoryName(LoadedPath)!;
        return Path.GetFullPath(path, baseFolder);
    }

    private static void AddConnectionString(Dictionary<string, string?> values)
    {
        string? host = Get(EnvironmentVariableNames.StagingDbHost);
        if (host is null)
        {
            return;
        }

        var builder = new NpgsqlConnectionStringBuilder(Get(EnvironmentVariableNames.StagingDbOptions) ?? string.Empty)
        {
            Host = host,
            Database = Get(EnvironmentVariableNames.StagingDbName),
            Username = Get(EnvironmentVariableNames.StagingDbUser),
            Password = Get(EnvironmentVariableNames.StagingDbPassword)
        };
        if (Get(EnvironmentVariableNames.StagingDbPort) is { } port)
        {
            builder.Port = int.Parse(port, CultureInfo.InvariantCulture);
        }

        values[EnvironmentConfigurationKeys.StagingDbConnectionString] = builder.ConnectionString;
    }

    /// <summary>
    /// LOG_DIRECTORY keeps each app's log file name and moves it into that folder. Without it, the path in appsettings
    /// is resolved like every other path, not against the current folder (System32 for a Windows service).
    /// </summary>
    private static void AddLogDirectory(Dictionary<string, string?> values, IConfiguration configuration)
    {
        string? directory = Get(EnvironmentVariableNames.LogDirectory);
        foreach (IConfigurationSection sink in configuration.GetSection(EnvironmentConfigurationKeys.SerilogWriteTo).GetChildren())
        {
            string? path = sink[EnvironmentConfigurationKeys.SerilogPathArgument];
            if (string.Equals(sink[EnvironmentConfigurationKeys.SerilogSinkName], EnvironmentConfigurationKeys.SerilogFileSinkName, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(path))
            {
                values[sink.Path + EnvironmentFileSyntax.ConfigurationSeparator + EnvironmentConfigurationKeys.SerilogPathArgument] =
                    directory is null ? ResolvePath(path) : Path.Combine(ResolvePath(directory), Path.GetFileName(path));
            }
        }
    }

    /// <summary>AGENT_GATEWAY_NODES = "gateway-1=https://host-1:7300/;gateway-2=https://host-2:7300/".</summary>
    private static void AddGatewayNodes(Dictionary<string, string?> values)
    {
        if (Get(EnvironmentVariableNames.GatewayNodes) is not { } nodes)
        {
            return;
        }

        foreach (string node in nodes.Split(EnvironmentFileSyntax.NodeSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int equals = node.IndexOf(EnvironmentFileSyntax.Assignment);
            if (equals > 0)
            {
                values[EnvironmentConfigurationKeys.GatewayNodes + EnvironmentFileSyntax.ConfigurationSeparator + node[..equals].Trim()] =
                    node[(equals + 1)..].Trim();
            }
        }
    }

    private static void AddList(Dictionary<string, string?> values, string name, string key)
    {
        if (Get(name) is not { } list)
        {
            return;
        }

        string[] items = list.Split(EnvironmentFileSyntax.ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < items.Length; i++)
        {
            values[key + EnvironmentFileSyntax.ConfigurationSeparator + i.ToString(CultureInfo.InvariantCulture)] = items[i];
        }
    }
}
