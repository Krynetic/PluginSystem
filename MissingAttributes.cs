#pragma warning disable IDE0130 // Namespace does not match folder structure

#if !NETSTANDARD2_1_OR_GREATER
namespace System.Runtime.CompilerServices
{
    using System.Diagnostics;
    using System.Diagnostics.CodeAnalysis;
    using System.Reflection;

    [ExcludeFromCodeCoverage]
    [DebuggerNonUserCode]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
    internal sealed class RequiredMemberAttribute : Attribute { }

    [ExcludeFromCodeCoverage]
    [DebuggerNonUserCode]
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
    internal sealed class CompilerFeatureRequiredAttribute(string featureName) : Attribute
    {
        public string FeatureName { get; } = featureName;

        public bool IsOptional { get; set; } // Originally, this was 'Init', but that does not seem necessary and may collide with the IsExternalInit package

        public const string RefStructs = nameof(RefStructs);
        public const string RequiredMembers = nameof(RequiredMembers);
    }
}
#endif

#if NETSTANDARD1_0
namespace System.Reflection
{
    /// <summary>
    /// Specifies that the attributed code should be excluded from code coverage information.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Constructor | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Event, Inherited = false, AllowMultiple = false)]
    internal sealed class ExcludeFromCodeCoverageAttribute : Attribute
    {
        /// <summary>
        /// Initializes a new instance of the System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute class.
        /// </summary>
        public ExcludeFromCodeCoverageAttribute() { }
    }

    /// <summary>
    /// Instructs obfuscation tools to take the specified actions for an assembly, type, or member.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event | AttributeTargets.Interface | AttributeTargets.Parameter | AttributeTargets.Delegate, AllowMultiple = true, Inherited = false)]
    internal sealed class ObfuscationAttribute : Attribute
    {
        /// <summary>
        /// Initializes a new instance of the System.Reflection.ObfuscationAttribute class.
        /// </summary>
        public ObfuscationAttribute() { }

        /// <summary>
        /// Gets or sets a System.Boolean value indicating whether the attribute of a type is to apply to the members of the type.
        /// </summary>
        /// <returns>
        /// true if the attribute is to apply to the members of the type; otherwise, false. The default is true.
        /// </returns>
        public bool ApplyToMembers { get; set; } = true;

        /// <summary>
        /// Gets or sets a System.Boolean value indicating whether the obfuscation tool should exclude the type or member from obfuscation.
        /// </summary>
        /// <returns>
        /// true if the type or member to which this attribute is applied should be excluded from obfuscation; otherwise, false. The default is true.
        /// </returns>
        public bool Exclude { get; set; } = true;

        /// <summary>
        /// Gets or sets a string value that is recognized by the obfuscation tool, and which specifies processing options.
        /// </summary>
        /// <returns>
        /// A string value that is recognized by the obfuscation tool, and which specifies processing options. The default is "all".
        /// </returns>
        public string Feature { get; set; } = "all";
        //
        // Summary:
        //     Gets or sets a System.Boolean value indicating whether the obfuscation tool should
        //     remove this attribute after processing.
        //
        // Returns:
        //     true if an obfuscation tool should remove the attribute after processing; otherwise,
        //     false. The default is true.

        /// <summary>
        /// Gets or sets a System.Boolean value indicating whether the obfuscation tool should remove this attribute after processing.
        /// </summary>
        /// <returns>
        /// true if an obfuscation tool should remove the attribute after processing; otherwise, false. The default is true.
        /// </returns>
        public bool StripAfterObfuscation { get; set; } = true;
    }
}
#endif
