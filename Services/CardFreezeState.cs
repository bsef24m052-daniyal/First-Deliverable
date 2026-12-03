using System.Collections.Concurrent;

namespace Fundwise.Models.Services;

/// <summary>Demo-only card freeze state. Stored in process memory; resets on restart.</summary>
public static class CardFreezeState
{
    private static readonly ConcurrentDictionary<string, bool> States = new();
    private static string Key(int accountId, int? miniAccountId) => $"{accountId}:{miniAccountId?.ToString() ?? "main"}";
    public static bool IsFrozen(int accountId, int? miniAccountId) => States.GetOrAdd(Key(accountId, miniAccountId), false);
    public static bool Toggle(int accountId, int? miniAccountId)
    {
        var key = Key(accountId, miniAccountId);
        var next = !States.GetOrAdd(key, false);
        States[key] = next;
        return next;
    }
}
