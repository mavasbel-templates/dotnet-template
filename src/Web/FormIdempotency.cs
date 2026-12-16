using System.Collections.Concurrent;

namespace Web;

// In-memory duplicate-submit guard for the Razor create form, the
// server-side companion to Post/Redirect/Get and the client-side
// disable-on-submit. Keys are single-use: TryReserve wins exactly once per
// key, success consumes the key, validation or store failure releases it so
// correction and retry post with the same key.
public sealed class FormIdempotency
{
    private readonly ConcurrentDictionary<string, byte> _reserved = new();

    public bool TryReserve(string key) => _reserved.TryAdd(key, 0);

    public void Release(string key) => _reserved.TryRemove(key, out _);
}
