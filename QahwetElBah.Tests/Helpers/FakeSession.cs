using Microsoft.AspNetCore.Http;

namespace QahwetElBah.Tests.Helpers;

public sealed class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> _values = new();
    public bool IsAvailable => true;
    public string Id { get; } = Guid.NewGuid().ToString();
    public IEnumerable<string> Keys => _values.Keys;

    public void Clear() => _values.Clear();
    public void Remove(string key) => _values.Remove(key);
    public void Set(string key, byte[] value) => _values[key] = value.ToArray();
    public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value!);
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
