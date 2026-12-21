using System;
using System.Reflection;
using System.Threading;

namespace Krynetic.Database.PluginSystem;

/// <summary>Provides access to the store hosting a plugin.</summary>
[Obfuscation(Exclude = true)]
public interface IKryneticStore
{
    /// <summary>Gets the token canceled when the hosting store shuts down.</summary>
    CancellationToken ShutdownToken { get; }

    /// <summary>Reads a value from a database path.</summary>
    T? GetData<T>(string path);

    /// <summary>Attempts to read a value of the specified type.</summary>
    bool TryGetValue<T>(string path, out T value) where T : notnull;

    /// <summary>Writes a value to a database path.</summary>
    void SetData(string path, object? value);

    /// <summary>Determines whether a database path exists.</summary>
    bool ContainsKey(string path);

    /// <summary>Removes a path and returns whether data was removed.</summary>
    bool RemoveData(string path);

    /// <summary>Subscribes to changes at or below a path. Dispose the returned subscription to stop listening.</summary>
    IDisposable Subscribe(string path, Action<string> onChanged);

    /// <summary>Subscribes to typed values at a path, optionally emitting the current value first.</summary>
    /// <remarks>Missing or incompatible values are skipped.</remarks>
    IDisposable Subscribe<T>(string path, Action<T> onChanged, bool emitInitialValue = false) where T : notnull;

    /// <summary>Observes values at a path when it changes. No initial value is emitted.</summary>
    IObservable<object?> SubscribeObserver(string path);
}

