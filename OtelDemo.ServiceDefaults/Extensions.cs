using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

public static class Extensions
{
    private const string AspireOtlpEndpointName = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string DatadogOtlpEndpointName = "OTELDEMO_DATADOG_OTLP_ENDPOINT";
    private const string WeatherMeterName = "OtelDemo.Weather";

    public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
    {
        builder.ConfigureOpenTelemetry();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
            http.AddServiceDiscovery();
        });

        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapHealthChecks("/health");
            app.MapHealthChecks("/alive", new HealthCheckOptions
            {
                Predicate = registration => registration.Tags.Contains("live")
            });
        }

        return app;
    }

    private static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;

            AddLogExporter(logging, builder.Configuration, AspireOtlpEndpointName);
            AddLogExporter(logging, builder.Configuration, DatadogOtlpEndpointName);
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource =>
            {
                resource.AddService(
                    serviceName: builder.Environment.ApplicationName,
                    serviceInstanceId: Environment.MachineName);
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(WeatherMeterName);

                AddMetricExporter(metrics, builder.Configuration, AspireOtlpEndpointName);
                AddMetricExporter(metrics, builder.Configuration, DatadogOtlpEndpointName);
            })
            .WithTracing(tracing =>
            {
                if (builder.Environment.IsDevelopment())
                {
                    tracing.SetSampler<AlwaysOnSampler>();
                }

                tracing.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                AddTraceExporter(tracing, builder.Configuration, AspireOtlpEndpointName);
                AddTraceExporter(tracing, builder.Configuration, DatadogOtlpEndpointName);
            });

        return builder;
    }

    private static void AddLogExporter(OpenTelemetryLoggerOptions logging, IConfiguration configuration, string endpointName)
    {
        var endpoint = configuration[endpointName];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            return;
        }

        logging.AddOtlpExporter(options => ConfigureOtlp(options, uri));
    }

    private static void AddMetricExporter(MeterProviderBuilder metrics, IConfiguration configuration, string endpointName)
    {
        var endpoint = configuration[endpointName];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            return;
        }

        metrics.AddOtlpExporter(options => ConfigureOtlp(options, uri));
    }

    private static void AddTraceExporter(TracerProviderBuilder tracing, IConfiguration configuration, string endpointName)
    {
        var endpoint = configuration[endpointName];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            return;
        }

        tracing.AddOtlpExporter(options => ConfigureOtlp(options, uri));
    }

    private static void ConfigureOtlp(OtlpExporterOptions options, Uri endpoint)
    {
        options.Endpoint = endpoint;
        options.Protocol = OtlpExportProtocol.Grpc;
    }
}
