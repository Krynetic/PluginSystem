using System.Reflection;

namespace Krynetic.Database.PluginSystem;

/// <summary>Provides access to the store hosting a plugin.</summary>
[Obfuscation(Exclude = true)]
public interface IKryneticStore
{
    /// <summary>Reads a value from a database path.</summary>
    T? GetData<T>(string path);

    /// <summary>Writes a value to a database path.</summary>
    void SetData(string path, object? value);

    /// <summary>Determines whether a database path exists.</summary>
    bool ContainsKey(string path);
}
