using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

public sealed record ContainerRegistration(Session Session, string? Name, Container Container);
public sealed record WslcSession(Session Session, string Name, string StoragePath, string DefaultRepositoryUrl = "docker.io");

public static class WslcSessionState
{
    private static readonly object SyncRoot = new();
    private static readonly HashSet<WslcSession> Sessions = [];

    public static WslcSession? Default { get; private set; }
    public static IReadOnlyCollection<WslcSession> GetAll()
    {
        lock (SyncRoot)
        {
            return Sessions.ToArray();
        }
    }

    public static COMException TranslateComException(COMException exception)
    {
        var errorName = Enum.GetName(typeof(Error), exception.HResult);
        if (errorName is null)
        {
            return exception;
        }

        var error = (Error)exception.HResult;
        var localizedMessage = GetEnglishErrorMessage(error);
        var detailMessage = exception.Message.Trim();
        const string missingTextMessage =
            "The text associated with this error code could not be found.";
        if (detailMessage.Contains(missingTextMessage, StringComparison.OrdinalIgnoreCase))
        {
            detailMessage = string.Empty;
        }

        var message = localizedMessage is null
            ? $"{errorName}: {detailMessage}"
            : string.IsNullOrEmpty(detailMessage)
                ? $"{errorName}: {localizedMessage}"
                : string.Equals(localizedMessage, detailMessage, StringComparison.Ordinal)
                ? $"{errorName}: {detailMessage}"
                : $"{errorName}: {localizedMessage} {detailMessage}";

        return new COMException(message, exception.HResult);
    }

    private static string? GetEnglishErrorMessage(Error error)
    {
        return error switch
        {
            Error.ImageNotFound => "The image was not found.",
            Error.ContainerPrefixAmbiguous => "The container name prefix is ambiguous.",
            Error.ContainerNotFound => "The container was not found.",
            Error.VolumeNotFound => "The volume was not found.",
            Error.ContainerNotRunning => "The container is not running.",
            Error.ContainerIsRunning => "The container is already running.",
            Error.SessionReserved => "The session name is reserved.",
            Error.InvalidSessionName => "The session name is invalid.",
            Error.NetworkNotFound => "The network was not found.",
            Error.WindowsUpdateSearchFailed => "The search for Windows updates failed.",
            Error.SdkUpdateNeeded => "An SDK update is required.",
            Error.ContainerDisabled => "Containers are disabled.",
            Error.RegistryBlockedByPolicy => "The container registry is blocked by policy.",
            Error.VolumeNotAvailable => "The volume is not available.",
            Error.ContainerDeleted => "The container was deleted.",
            Error.CapabilityAdditionsDisabled => "Capability additions are disabled.",
            Error.RuntimeUpdateNeeded => "A runtime update is required.",
            Error.NetworkPrefixAmbiguous => "The network name prefix is ambiguous.",
            _ => null
        };
    }

    public static WslcSession Connect(
        string? requestedName,
        string? requestedStoragePath,
        string defaultRepositoryUrl = "docker.io")
    {
        lock (SyncRoot)
        {
            var name = requestedName?.Trim() ?? "pwsh";
            var storagePath = requestedStoragePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "wslc",
                "sessions",
                name);

            var existing = Sessions.FirstOrDefault(session =>
                string.Equals(session.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                Default = existing;
                return existing;
            }

            Session? candidate = null;
            try
            {
                candidate = new Session(new SessionSettings(name!, storagePath));
                candidate.Start();
                var result = new WslcSession(candidate, name!, storagePath, defaultRepositoryUrl);
                Default = result;
                Sessions.Add(result);
                return result;
            }
            catch (COMException exception)
            {
                candidate?.Dispose();
                throw TranslateComException(exception);
            }
            catch
            {
                candidate?.Dispose();
                throw;
            }
        }
    }

    public static WslcSession EnsureDefault()
    {
        lock (SyncRoot)
        {
            return Default ?? Connect(null, null);
        }
    }

    public static void Disconnect(WslcSession wslcSession)
    {
        lock (SyncRoot)
        {
            var session = wslcSession.Session;
            try
            {
                session.Terminate();
            }
            catch (COMException exception)
            {
                throw TranslateComException(exception);
            }
            finally
            {
                if (ReferenceEquals(Default, wslcSession))
                {
                    Sessions.Remove(wslcSession);
                    Default = Sessions.FirstOrDefault();
                }
                else
                {
                    Sessions.Remove(wslcSession);
                }

                ContainerState.Remove(session);
                session.Dispose();
            }
        }
    }
}

public static class ContainerState
{
    private static readonly ConditionalWeakTable<Session, ConcurrentDictionary<string, ContainerRegistration>> Registrations = new();

    public static void Add(Session session, string? name, Container container)
    {
        var registrations = Registrations.GetValue(session, static _ => new());
        registrations[container.Id] = new ContainerRegistration(session, name, container);
    }

    public static IReadOnlyCollection<ContainerRegistration> GetAll(Session session)
    {
        return Registrations.TryGetValue(session, out var registrations)
            ? registrations.Values.ToArray()
            : [];
    }

    public static bool TryGet(Session session, string identity, out ContainerRegistration? registration)
    {
        registration = null;
        if (!Registrations.TryGetValue(session, out var registrations))
        {
            return false;
        }

        registration = registrations.Values.FirstOrDefault(item =>
            string.Equals(item.Name, identity, StringComparison.OrdinalIgnoreCase)
            || item.Container.Id.StartsWith(identity, StringComparison.OrdinalIgnoreCase));
        return registration is not null;
    }

    public static void Remove(Session session, Container container)
    {
        if (Registrations.TryGetValue(session, out var registrations))
        {
            registrations.TryRemove(container.Id, out _);
        }
    }

    public static void Remove(Session session)
    {
        if (Registrations.TryGetValue(session, out var registrations))
        {
            registrations.Clear();
        }

        Registrations.Remove(session);
    }
}
