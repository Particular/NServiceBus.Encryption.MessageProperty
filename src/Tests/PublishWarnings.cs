#nullable enable

namespace NServiceBus.Encryption.MessageProperty.Tests;

using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

static partial class PublishWarnings
{
    public static void AssertNoWarnings(string output) =>
        Assert.That(FindWarnings(output), Is.Empty, "The publish emitted IL warnings.");

    public static string[] FindWarnings(string output) => [.. Find(output, WarningCode()).Where(line => !IsKnownCoreWarning(line))];

    public static void AssertNoComponentWarnings(string output) =>
        Assert.That(FindComponentWarnings(output), Is.Empty, "NServiceBus.Encryption.MessageProperty emitted trim or Native AOT warnings.");

    public static string[] FindComponentWarnings(string output) => Find(output, ComponentWarning());

    public static string[] FindConsumerWarnings(string output, string projectDirectory, params string[] warningCodes)
    {
        var comparison = projectDirectory.Contains('\\')
            ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var directory = NormalizePath(projectDirectory).TrimEnd('/') + "/";
        return [.. Lines(output).Where(line =>
        {
            var file = WarningFilePath().Match(line);
            var warning = WarningCode().Match(line);
            return file.Success && warning.Success && warningCodes.Contains(warning.Groups["code"].Value, StringComparer.OrdinalIgnoreCase)
                && NormalizePath(file.Groups["path"].Value).StartsWith(directory, comparison);
        }).Distinct()];
    }

    // The referenced Core alpha predates https://github.com/Particular/NServiceBus/pull/8115, which removes these warnings.
    static bool IsKnownCoreWarning(string line) =>
        CoreWarning().IsMatch(line) && WarningCode().Match(line).Groups["code"].Value is "IL2057" or "IL2110";

    static string[] Find(string output, Regex warning) => [.. Lines(output).Where(line => warning.IsMatch(line)).Distinct()];

    static string[] Lines(string output) => output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    // On macOS the compiler can resolve the /var symlink in a temporary project path.
    static string NormalizePath(string path) =>
        path.StartsWith("/private/var/", StringComparison.Ordinal) ? path["/private".Length..] : path.Replace('\\', '/');

    [GeneratedRegex(@"warning (?<code>IL\d{4}):", RegexOptions.IgnoreCase)]
    private static partial Regex WarningCode();

    [GeneratedRegex(@"^\s*(?<path>.+?)\(\d+(,\d+)*\): ")]
    private static partial Regex WarningFilePath();

    // ILLink can report a Core member without a source location or attribute it to a source package.
    [GeneratedRegex("""
        (?:
            (?:\bNServiceBus\.Core(?:[/\\]|\.dll\b)|fastexpressioncompiler\.internal\.src|particular\.licensing\.sources)
            .*? warning\s IL[23]\d{3}:
          | ^\s* (?:NServiceBus\.(?!Encryption\.MessageProperty\b)|FastExpressionCompiler\.|Particular\.Licensing\.) .*? :\s*
            (?:(?:Trim|AOT)\s analysis\s)? warning\s IL[23]\d{3}:
          | warning\s IL[23]\d{3}: \s* (?:(?:Method|Field|Type)\s+'?)?
            (?:NServiceBus\.(?!Encryption\.MessageProperty\b)|FastExpressionCompiler\.|Particular\.Licensing\.|Assembly\s 'NServiceBus\.Core')
        )
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex CoreWarning();

    // Source paths are matched from src/ because CI builds report them as /_/src/...; ILLink can also report a member without a source location.
    [GeneratedRegex("""
        (?:
            (?:[/\\]src[/\\]MessageProperty[/\\]|\bNServiceBus\.Encryption\.MessageProperty\.dll\b)
            .*? warning\s IL[23]\d{3}:
          | ^\s* NServiceBus\.Encryption\.MessageProperty\. .*? :\s*
            (?:(?:Trim|AOT)\s analysis\s)? warning\s IL[23]\d{3}:
          | warning\s IL[23]\d{3}: \s* (?:(?:Method|Field|Type)\s+'?)?
            (?:NServiceBus\.Encryption\.MessageProperty\.|Assembly\s 'NServiceBus\.Encryption\.MessageProperty')
        )
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex ComponentWarning();
}
