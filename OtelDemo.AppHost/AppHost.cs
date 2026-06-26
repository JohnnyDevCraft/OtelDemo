using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);
var repoRoot = FindRepoRoot();

LoadDotEnv(Path.Combine(repoRoot, ".env"));

var datadogApiKey = EnvironmentValue("DD_API_KEY", string.Empty);
var datadogRemoteEnabled = IsRealDatadogApiKey(datadogApiKey);
var datadogApiKeyForContainer = datadogRemoteEnabled
    ? datadogApiKey
    : "00000000000000000000000000000000";

var sqlServer = builder.AddSqlServer("sqlserver")
    .WithDataVolume("oteldemo-sqlserver-data");

var weatherData = sqlServer.AddDatabase("WeatherData");

var datadogConfigPath = Path.Combine(repoRoot, "config", "datadog-agent");
var datadogCertStorePath = Path.Combine(datadogConfigPath, "cert-stores", "empty");
var datadogAgent = builder.AddContainer("datadog-agent", "registry.datadoghq.com/agent", "7")
    .WithEnvironment("DD_API_KEY", datadogApiKeyForContainer)
    .WithEnvironment("DD_SITE", EnvironmentValue("DD_SITE", "us5.datadoghq.com"))
    .WithEnvironment("DD_ENV", EnvironmentValue("DD_ENV", "local"))
    .WithEnvironment("DD_DOGSTATSD_NON_LOCAL_TRAFFIC", EnvironmentValue("DD_DOGSTATSD_NON_LOCAL_TRAFFIC", "true"))
    .WithEnvironment("DD_APM_ENABLED", DatadogRemoteValue(datadogRemoteEnabled, "DD_APM_ENABLED", "true"))
    .WithEnvironment("DD_LOGS_ENABLED", DatadogRemoteValue(datadogRemoteEnabled, "DD_LOGS_ENABLED", "true"))
    .WithEnvironment("DD_OTLP_CONFIG_LOGS_ENABLED", DatadogRemoteValue(datadogRemoteEnabled, "DD_OTLP_CONFIG_LOGS_ENABLED", "true"))
    .WithEnvironment("DD_ENABLE_PAYLOADS_EVENTS", DatadogRemoteValue(datadogRemoteEnabled, "DD_ENABLE_PAYLOADS_EVENTS", "true"))
    .WithEnvironment("DD_ENABLE_PAYLOADS_SERIES", DatadogRemoteValue(datadogRemoteEnabled, "DD_ENABLE_PAYLOADS_SERIES", "true"))
    .WithEnvironment("DD_ENABLE_PAYLOADS_SERVICE_CHECKS", DatadogRemoteValue(datadogRemoteEnabled, "DD_ENABLE_PAYLOADS_SERVICE_CHECKS", "true"))
    .WithEnvironment("DD_ENABLE_PAYLOADS_SKETCHES", DatadogRemoteValue(datadogRemoteEnabled, "DD_ENABLE_PAYLOADS_SKETCHES", "true"))
    .WithEnvironment("DD_OTLP_CONFIG_RECEIVER_PROTOCOLS_GRPC_ENDPOINT", "0.0.0.0:4317")
    .WithEnvironment("DD_OTLP_CONFIG_RECEIVER_PROTOCOLS_HTTP_ENDPOINT", "0.0.0.0:4318")
    .WithBindMount(Path.Combine(datadogConfigPath, "datadog.yaml"), "/etc/datadog-agent/datadog.yaml", isReadOnly: true)
    .WithBindMount(datadogCertStorePath, "/usr/local/share/ca-certificates", isReadOnly: true)
    .WithBindMount(datadogCertStorePath, "/etc/pki/tls/certs", isReadOnly: true)
    .WithEndpoint(targetPort: 4317, port: 4317, scheme: "http", name: "otlp-grpc")
    .WithEndpoint(targetPort: 4318, port: 4318, scheme: "http", name: "otlp-http");

BindIfExists(datadogAgent, "/var/run/docker.sock", "/var/run/docker.sock", isReadOnly: true);
BindIfExists(datadogAgent, "/proc", "/host/proc", isReadOnly: true);
BindIfExists(datadogAgent, "/sys/fs/cgroup", "/host/sys/fs/cgroup", isReadOnly: true);
BindIfExists(datadogAgent, "/var/lib/docker/containers", "/var/lib/docker/containers", isReadOnly: true);

var webApi = builder.AddProject<Projects.OtelDemo_WebApi>("webapi")
    .WithHttpEndpoint(targetPort: 5000, name: "http")
    .WithReference(weatherData)
    .WaitFor(weatherData)
    .WaitFor(datadogAgent);

if (Environment.GetEnvironmentVariable("OTELDEMO_DATADOG_OTLP_ENDPOINT") is { Length: > 0 } datadogOtlpOverride)
{
    webApi.WithEnvironment("OTELDEMO_DATADOG_OTLP_ENDPOINT", datadogOtlpOverride);
}
else
{
    webApi.WithEnvironment("OTELDEMO_DATADOG_OTLP_ENDPOINT", datadogAgent.GetEndpoint("otlp-grpc"));
}

var angularApp = builder.AddNpmApp("angularapp", Path.Combine(repoRoot, "OtelDemo.AngularApp"), "start")
    .WithReference(webApi)
    .WaitFor(webApi)
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints()
    .WithEnvironment("OTELDEMO_APP_ENV", "LocalAspire");

if (Environment.GetEnvironmentVariable("OTELDEMO_API_BASE_URL") is { Length: > 0 } apiBaseUrlOverride)
{
    angularApp.WithEnvironment("OTELDEMO_API_BASE_URL", apiBaseUrlOverride);
}
else
{
    angularApp.WithEnvironment("OTELDEMO_API_BASE_URL", webApi.GetEndpoint("http"));
}

builder.Build().Run();

static string EnvironmentValue(string name, string fallback)
{
    return Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : fallback;
}

static string DatadogRemoteValue(bool remoteEnabled, string name, string fallback)
{
    return remoteEnabled ? EnvironmentValue(name, fallback) : "false";
}

static bool IsRealDatadogApiKey(string value)
{
    return value.Length == 32
        && !value.Equals("00000000000000000000000000000000", StringComparison.OrdinalIgnoreCase)
        && value.All(Uri.IsHexDigit);
}

static void BindIfExists(IResourceBuilder<ContainerResource> container, string source, string target, bool isReadOnly)
{
    if (File.Exists(source) || Directory.Exists(source))
    {
        container.WithBindMount(source, target, isReadOnly);
    }
}

static void LoadDotEnv(string path)
{
    if (!File.Exists(path))
    {
        return;
    }

    foreach (var line in File.ReadAllLines(path))
    {
        var trimmed = line.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#'))
        {
            continue;
        }

        var separatorIndex = trimmed.IndexOf('=');
        if (separatorIndex <= 0)
        {
            continue;
        }

        var key = trimmed[..separatorIndex].Trim();
        var value = trimmed[(separatorIndex + 1)..].Trim().Trim('"');

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

    while (directory is not null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "OtelDemo.sln")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    return Directory.GetCurrentDirectory();
}
