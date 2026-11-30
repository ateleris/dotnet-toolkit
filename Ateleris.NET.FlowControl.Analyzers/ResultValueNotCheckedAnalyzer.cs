using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Ateleris.NET.FlowControl.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ResultValueNotCheckedAnalyzer : DiagnosticAnalyzer
{
    public const string NotCheckedDiagnosticId = "ATFC001";
    public const string NotVariableDiagnosticId = "ATFC002";

    private const string Category = "Usage";
    private const string ResultNamespace = "Ateleris.NET.FlowControl";
    private const string ResultTypeName = "Result";
    private const string ValuePropertyName = "Val";

    private static readonly DiagnosticDescriptor NotCheckedRule = new(
        NotCheckedDiagnosticId,
        title: "Result used as value without error check",
        messageFormat: "'{0}' is used as its value without a preceding 'if ({0} is Error) {{ return {0}.Err; }}' check",
        category: Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "'Val' and the implicit conversion of a Result to its value throw when the Result holds an error. The variable must be checked with 'if (result is Error)' in an if statement that exits before the value is used, and must not be reassigned in between. The value may also be used in the else branch of that check.");

    private static readonly DiagnosticDescriptor NotVariableRule = new(
        NotVariableDiagnosticId,
        title: "Result used as value without being stored in a variable",
        messageFormat: "Store the Result in a variable and check it with 'if (result is Error) {{ return result.Err; }}' before using its value",
        category: Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "'Val' and the implicit conversion of a Result to its value throw when the Result holds an error. Only a local variable or parameter that was checked with 'is Error' may be used as its value.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(NotCheckedRule, NotVariableRule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeConversion, OperationKind.Conversion);
        context.RegisterOperationAction(AnalyzeValueProperty, OperationKind.PropertyReference);
    }

    private static void AnalyzeConversion(OperationAnalysisContext context)
    {
        var conversion = (IConversionOperation)context.Operation;
        if (IsResultToValueConversion(conversion.OperatorMethod))
        {
            AnalyzeValueAccess(context, conversion.Operand);
        }
    }

    private static void AnalyzeValueProperty(OperationAnalysisContext context)
    {
        var reference = (IPropertyReferenceOperation)context.Operation;
        if (reference.Instance != null &&
            reference.Property.Name == ValuePropertyName &&
            IsResultType(reference.Property.ContainingType))
        {
            AnalyzeValueAccess(context, reference.Instance);
        }
    }

    private static void AnalyzeValueAccess(OperationAnalysisContext context, IOperation result)
    {
        if (IsResultType(context.ContainingSymbol.ContainingType))
        {
            return;
        }

        var variable = GetVariable(result);
        if (variable == null)
        {
            context.ReportDiagnostic(Diagnostic.Create(NotVariableRule, result.Syntax.GetLocation()));
            return;
        }

        var semanticModel = result.SemanticModel;
        if (semanticModel == null || IsCheckedBefore(result.Syntax, variable, semanticModel, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(NotCheckedRule, result.Syntax.GetLocation(), variable.Name));
    }

    private static bool IsResultToValueConversion(IMethodSymbol? method) =>
        method is { MethodKind: MethodKind.Conversion, Parameters.Length: 1 } &&
        IsResultType(method.ContainingType) &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, method.ContainingType);

    private static bool IsResultType(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: ResultTypeName, Arity: 2 } &&
        type.ContainingNamespace.ToDisplayString() == ResultNamespace;

    private static ISymbol? GetVariable(IOperation operation) => operation switch
    {
        ILocalReferenceOperation local => local.Local,
        IParameterReferenceOperation parameter => parameter.Parameter,
        _ => null
    };

    private static bool IsCheckedBefore(SyntaxNode usage, ISymbol variable, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        for (var node = usage; node != null && node is not MemberDeclarationSyntax; node = node.Parent)
        {
            if (node is ElseClauseSyntax { Parent: IfStatementSyntax checkedIf } elseClause &&
                IsErrorCheck(checkedIf, variable, semanticModel, cancellationToken))
            {
                var dataFlow = semanticModel.AnalyzeDataFlow(elseClause.Statement);
                return dataFlow != null && dataFlow.Succeeded && !dataFlow.WrittenInside.Contains(variable, SymbolEqualityComparer.Default);
            }

            if (node is not StatementSyntax statement)
            {
                continue;
            }

            var statements = statement.Parent switch
            {
                BlockSyntax block => block.Statements,
                SwitchSectionSyntax switchSection => switchSection.Statements,
                _ => default
            };

            for (var i = statements.IndexOf(statement) - 1; i >= 0; i--)
            {
                if (statements[i] is IfStatementSyntax ifStatement &&
                    IsExitingErrorCheck(ifStatement, variable, semanticModel, cancellationToken))
                {
                    var dataFlow = semanticModel.AnalyzeDataFlow(statements[i + 1], statement);
                    return dataFlow != null && dataFlow.Succeeded && !dataFlow.WrittenInside.Contains(variable, SymbolEqualityComparer.Default);
                }
            }
        }

        return false;
    }

    private static bool IsExitingErrorCheck(IfStatementSyntax ifStatement, ISymbol variable, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (!IsErrorCheck(ifStatement, variable, semanticModel, cancellationToken))
        {
            return false;
        }

        var controlFlow = semanticModel.AnalyzeControlFlow(ifStatement.Statement);
        return controlFlow != null && controlFlow.Succeeded && !controlFlow.EndPointIsReachable;
    }

    private static bool IsErrorCheck(IfStatementSyntax ifStatement, ISymbol variable, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (semanticModel.GetOperation(ifStatement.Condition, cancellationToken) is not IIsPatternOperation isPattern ||
            !SymbolEqualityComparer.Default.Equals(GetVariable(isPattern.Value), variable))
        {
            return false;
        }

        var matchedType = isPattern.Pattern switch
        {
            IDeclarationPatternOperation declaration => declaration.MatchedType,
            ITypePatternOperation type => type.MatchedType,
            _ => null
        };

        return matchedType != null &&
            isPattern.Value.Type is INamedTypeSymbol { TypeArguments.Length: 2 } resultType &&
            IsCoveredBy(resultType.TypeArguments[1], matchedType);
    }

    private static bool IsCoveredBy(ITypeSymbol errorType, ITypeSymbol matchedType)
    {
        if (SymbolEqualityComparer.Default.Equals(errorType, matchedType))
        {
            return true;
        }

        if (errorType is ITypeParameterSymbol typeParameter)
        {
            return typeParameter.ConstraintTypes.Any(constraint => IsCoveredBy(constraint, matchedType));
        }

        return errorType.BaseType is { SpecialType: not SpecialType.System_Object } baseType &&
            IsCoveredBy(baseType, matchedType);
    }
}
