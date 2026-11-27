using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class NullabilityCompilerTests
{
    private const string ObsoleteError = "CS0619";
    private const string PossibleNullDereference = "CS8602";
    private const string NullableTypeInPattern = "CS8116";
    private const string SwitchNotExhaustive = "CS8509";
    private const string SwitchDoesNotHandleNull = "CS8655";

    private static readonly Lazy<MetadataReference[]> References = new(BuildReferences);

    [Test]
    public void Sanity_UnionFromMetadata_CompilesWithoutDiagnostics()
    {
        AssertDiagnostics(
            """
            public static ResultOrError<int, DbError> Value() => 1;
            public static ResultOrError<int, DbError> Failure() => new DbError();
            public static bool IsError(ResultOrError<int, DbError> r) => r is DbError;
            """);
    }

    [Test]
    public void Deconstruct_IsAnObsoleteError()
    {
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string, DbError> r)
            {
                var (value, error) = r;
                return error is null ? value!.Length : -1;
            }
            """,
            ObsoleteError);
    }

    [Test]
    public void EarlyReturn_ErrorTypePattern_BindsNonNullError()
    {
        AssertDiagnostics(
            """
            public static ResultOrError<int, DbError> Run(ResultOrError<string, DbError> r)
            {
                if (r is DbError err) return err;
                return 0;
            }
            """);
    }

    [Test]
    public void EarlyReturn_ThenValueTypePattern_BindsNonNullValue()
    {
        AssertDiagnostics(
            """
            public static ResultOrError<int, DbError> Run(ResultOrError<string?, DbError> r)
            {
                if (r is DbError err) return err;
                if (r is not string value) return -1;
                return value.Length;
            }
            """);
    }

    [Test]
    public void Then_Instance_NullableT_WarnsOnDereference()
    {
        AssertDiagnostics(
            """
            public static ResultOrError<int, DbError> Run(ResultOrError<string?, DbError> r)
                => r.Then(v => (ResultOrError<int, DbError>)v.Length);
            """,
            PossibleNullDereference);
    }

    [Test]
    public void Then_Instance_NonNullableT_DoesNotWarn()
    {
        AssertDiagnostics(
            """
            public static ResultOrError<int, DbError> Run(ResultOrError<string, DbError> r)
                => r.Then(v => (ResultOrError<int, DbError>)v.Length);
            """);
    }

    [Test]
    public void Then_TaskExtension_NullableT_WarnsOnDereference()
    {
        AssertDiagnostics(
            """
            public static Task<ResultOrError<int, DbError>> Run(Task<ResultOrError<string?, DbError>> t)
                => t.Then(v => (ResultOrError<int, DbError>)v.Length);
            """,
            PossibleNullDereference);
    }

    [Test]
    public void Then_TaskExtension_NonNullableT_DoesNotWarn()
    {
        AssertDiagnostics(
            """
            public static Task<ResultOrError<int, DbError>> Run(Task<ResultOrError<string, DbError>> t)
                => t.Then(v => (ResultOrError<int, DbError>)v.Length);
            """);
    }

    [Test]
    public void FirstOrDefault_ThroughGenericTaskWrapper_InfersNullableT()
    {
        // Assumption: Task<string?> from FirstOrDefault flows into the generic wrapper as T = string?,
        // so dereferencing the value in Then warns.
        AssertDiagnostics(
            """
            public static Task<ResultOrError<T, DbError>> WrapErrors<T>(this Task<T> task) => throw null!;

            public static Task<ResultOrError<int, DbError>> Run(string[] items)
                => Task.FromResult(items.FirstOrDefault())
                    .WrapErrors()
                    .Then(v => (ResultOrError<int, DbError>)v.Length);
            """,
            PossibleNullDereference);
    }

    [Test]
    public void IsPattern_NullableT_TypePatternYieldsNonNullVariable()
    {
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string?, DbError> r)
            {
                if (r is DbError) return -1;
                if (r is not string v) return 0;
                return v.Length;
            }
            """);
    }

    [Test]
    public void IsPattern_NullableTypePattern_IsAnError()
    {
        AssertDiagnostics(
            """
            public static bool Run(ResultOrError<string?, DbError> r) => r is string? v;
            """,
            NullableTypeInPattern);
    }

    [Test]
    public void Switch_NonNullableT_AllCasesHandled_DoesNotWarn()
    {
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string, DbError> r) => r switch
            {
                string v => v.Length,
                DbError => -1,
            };
            """);
    }

    [Test]
    public void Switch_NonNullableT_MissingErrorCase_WarnsNotExhaustive()
    {
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string, DbError> r) => r switch
            {
                string v => v.Length,
            };
            """,
            SwitchNotExhaustive);
    }

    [Test]
    public void Switch_NullableT_WithoutNullArm_WarnsNullNotHandled()
    {
        // Assumption: with a nullable case type, null is a possible value and the compiler
        // forces the null case in a switch expression.
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string?, DbError> r) => r switch
            {
                string v => v.Length,
                DbError => -1,
            };
            """,
            SwitchDoesNotHandleNull);
    }

    [Test]
    public void Switch_NullableT_WithNullArm_DoesNotWarn()
    {
        AssertDiagnostics(
            """
            public static int Run(ResultOrError<string?, DbError> r) => r switch
            {
                string v => v.Length,
                DbError => -1,
                null => 0,
            };
            """);
    }

    [Test]
    public void Switch_NullableT_WithoutNullArm_ThrowsAtRuntimeOnNullValue()
    {
        ResultOrError<string?, TestError> result = (string?)null;

#pragma warning disable CS8655, CS8509
        Assert.Throws<SwitchExpressionException>(() => _ = result switch
        {
            string v => v.Length,
            TestError => -1,
        });
#pragma warning restore CS8655, CS8509
    }

    private static void AssertDiagnostics(string members, params string[] expectedIds)
    {
        var diagnostics = Compile(members);
        var actualIds = diagnostics.Select(d => d.Id).Distinct().Order().ToArray();

        Assert.That(
            actualIds,
            Is.EqualTo(expectedIds.Distinct().Order().ToArray()),
            () => "Compiler diagnostics:\n" + (diagnostics.IsEmpty
                ? "  (none)"
                : string.Join("\n", diagnostics.Select(d => "  " + d))));
    }

    private static ImmutableArray<Diagnostic> Compile(string members)
    {
        var source = $$"""
            #nullable enable
            using System;
            using System.Linq;
            using System.Threading.Tasks;
            using Ateleris.NET.FlowControl;

            public sealed class DbError : Error;

            public static class Probe
            {
            {{members}}
            }
            """;

        var syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.Latest),
            path: "Probe.cs");

        var compilation = CSharpCompilation.Create(
            "NullabilityProbe",
            [syntaxTree],
            References.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        return [.. compilation.GetDiagnostics()
            .Where(d => d.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error)];
    }

    private static MetadataReference[] BuildReferences()
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Append(typeof(ResultOrError<,>).Assembly.Location)
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return [.. paths.Select(p => MetadataReference.CreateFromFile(p))];
    }
}
