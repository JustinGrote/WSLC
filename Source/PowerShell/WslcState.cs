using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.WSL.Containers;

namespace WSLC.PowerShell;

public sealed record ContainerRegistration(Session Session, string? Name, Container Container);
public sealed record WslcSession(Session Session, string Name, string StoragePath, string DefaultRepositoryUrl = "docker.io");

public static class WslcSessionState
{
    private const int ErrorAlreadyExists = unchecked((int)0x800700b7);
    private static readonly object SyncRoot = new();

    public static WslcSession? Default { get; private set; }

    public static WslcSession Connect(
        string? requestedName,
        string? requestedStoragePath,
        string defaultRepositoryUrl = "docker.io")
    {
        lock (SyncRoot)
        {
            var useAutomaticName = string.IsNullOrWhiteSpace(requestedName);
            var suffix = 1;

            while (true)
            {
                var name = requestedName?.Trim();
                if (useAutomaticName)
                {
                    name = suffix == 1 ? "pwsh" : $"pwsh-{suffix}";
                }

                var storagePath = requestedStoragePath ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "wslc",
                    name!);

                Session? candidate = null;
                try
                {
                    candidate = new Session(new SessionSettings(name!, storagePath));
                    candidate.Start();
                    var result = new WslcSession(candidate, name!, storagePath, defaultRepositoryUrl);
                    Default = result;
                    return result;
                }
                catch (Exception exception) when (useAutomaticName && exception.HResult == ErrorAlreadyExists)
                {
                    candidate?.Dispose();
                    suffix++;
                }
                catch
                {
                    candidate?.Dispose();
                    throw;
                }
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
            finally
            {
                if (ReferenceEquals(Default, wslcSession))
                {
                    Default = null;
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
