using System;
using System.Reflection;

namespace Krynetic.Database.PluginSystem;

/// <summary>Provides information about the current plugin instance.</summary>
[Obfuscation(Exclude = true)]
public interface IPluginContext
{
    /// <summary>Gets the plugin identifier.</summary>
    string Name { get; }

    /// <summary>Gets the configured mount path.</summary>
    /// <exception cref="InvalidOperationException">The plugin has no mount path.</exception>
    string MountPath { get; }
}

/// <summary>Provides Krynetic path operations.</summary>
[Obfuscation(Exclude = true)]
public interface IKryneticPath
{
    /// <summary>Combines Krynetic path segments.</summary>
    string PathCombine(params string?[] parts);

    /// <summary>Gets the parent of a Krynetic path.</summary>
    string PathParent(string path);

    /// <summary>Gets the final segment of a Krynetic path.</summary>
    string PathChild(string path);

    /// <summary>Gets the parent path and final segment together.</summary>
    (string ParentPath, string Identifier) PathParentAndIdentifier(string path);

    /// <summary>Splits a Krynetic path into its segments.</summary>
    string[] PathParts(string path);
}
