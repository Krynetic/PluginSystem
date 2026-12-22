using System;
using System.Reflection;

namespace Krynetic.Database.PluginSystem;

/// <summary>Allows a public writable plugin property to be configured at startup.</summary>
[Obfuscation(Exclude = true)]
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
public sealed class PluginOptionAttribute : Attribute { }
