using System.Reflection;

namespace Krynetic.Database.PluginSystem;

/// <summary>Exports a live data source at a configurable database path.</summary>
[Obfuscation(Exclude = true)]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PluginMountAttribute(string identifier) : PluginAttribute(identifier)
{
    /// <summary>Gets or sets the default database path.</summary>
    public string DefaultPath { get; set; } = "/" + identifier;

    /// <summary>Gets or sets whether database writes are prohibited.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Gets or sets whether the mount is enabled by default.</summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>Allows a public writable property to be configured at startup.</summary>
[Obfuscation(Exclude = true)]
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
public sealed class PluginMountOptionAttribute : Attribute { }


/// <summary>Exposes a read-only indexed list as a child of a notifying mount.</summary>
[Obfuscation(Exclude = true)]
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
public sealed class PluginMountCollectionAttribute : Attribute { }
