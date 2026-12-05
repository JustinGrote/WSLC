using System.Text.Json;
using System.Text.Json.Serialization;

namespace WSLC.PowerShell;

public sealed record ContainerInfo(
    [property: JsonPropertyName("Config")] ContainerConfig? Config,
    [property: JsonPropertyName("Created")] DateTimeOffset? Created,
    [property: JsonPropertyName("HostConfig")] ContainerHostConfig? HostConfig,
    [property: JsonPropertyName("Id")] string? Id,
    [property: JsonPropertyName("Image")] string? Image,
    [property: JsonPropertyName("Labels")] Dictionary<string, string?>? Labels,
    [property: JsonPropertyName("Mounts")] JsonElement? Mounts,
    [property: JsonPropertyName("Name")] string? Name,
    [property: JsonPropertyName("NetworkSettings")] ContainerNetworkSettings? NetworkSettings,
    [property: JsonPropertyName("Ports")] Dictionary<string, JsonElement>? Ports,
    [property: JsonPropertyName("SizeRootFs")] long? SizeRootFs,
    [property: JsonPropertyName("SizeRw")] long? SizeRw,
    [property: JsonPropertyName("State")] ContainerStateInfo? State);

public sealed record ContainerConfig(
    [property: JsonPropertyName("Cmd")] string[]? Cmd,
    [property: JsonPropertyName("Entrypoint")] JsonElement? Entrypoint,
    [property: JsonPropertyName("Env")] string[]? Env,
    [property: JsonPropertyName("Healthcheck")] JsonElement? Healthcheck,
    [property: JsonPropertyName("Image")] string? Image,
    [property: JsonPropertyName("Labels")] Dictionary<string, string?>? Labels,
    [property: JsonPropertyName("StopTimeout")] int? StopTimeout,
    [property: JsonPropertyName("User")] string? User,
    [property: JsonPropertyName("WorkingDir")] string? WorkingDir);

public sealed record ContainerHostConfig(
    [property: JsonPropertyName("CapAdd")] JsonElement? CapAdd,
    [property: JsonPropertyName("CapDrop")] JsonElement? CapDrop,
    [property: JsonPropertyName("Memory")] long Memory,
    [property: JsonPropertyName("NanoCpus")] long NanoCpus,
    [property: JsonPropertyName("NetworkMode")] string? NetworkMode,
    [property: JsonPropertyName("RestartPolicy")] ContainerRestartPolicy? RestartPolicy,
    [property: JsonPropertyName("Ulimits")] JsonElement? Ulimits);

public sealed record ContainerRestartPolicy(
    [property: JsonPropertyName("MaximumRetryCount")] int MaximumRetryCount,
    [property: JsonPropertyName("Name")] string? Name);

public sealed record ContainerNetworkSettings(
    [property: JsonPropertyName("Networks")] Dictionary<string, ContainerNetworkInfo>? Networks);

public sealed record ContainerNetworkInfo(
    [property: JsonPropertyName("Aliases")] string[]? Aliases,
    [property: JsonPropertyName("DriverOpts")] Dictionary<string, string?>? DriverOpts,
    [property: JsonPropertyName("Gateway")] string? Gateway,
    [property: JsonPropertyName("IPAMConfig")] JsonElement? IPAMConfig,
    [property: JsonPropertyName("IPAddress")] string? IPAddress,
    [property: JsonPropertyName("IPPrefixLen")] int IPPrefixLen,
    [property: JsonPropertyName("Links")] string[]? Links,
    [property: JsonPropertyName("MacAddress")] string? MacAddress);

public sealed record ContainerStateInfo(
    [property: JsonPropertyName("ExitCode")] int ExitCode,
    [property: JsonPropertyName("FinishedAt")] DateTimeOffset? FinishedAt,
    [property: JsonPropertyName("Health")] JsonElement? Health,
    [property: JsonPropertyName("Running")] bool Running,
    [property: JsonPropertyName("StartedAt")] DateTimeOffset? StartedAt,
    [property: JsonPropertyName("Status")] string? Status);
