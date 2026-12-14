using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Resolves the checked projects and sources from explicit build metadata so that the
    /// architecture tests remain cross-platform and independent of the current directory.
    /// </summary>
    internal static class RepositoryFacts
    {
        private const string TestSuffix = "Tests";

        private static readonly Regex PreprocessorSymbolPattern = new(
            @"#(?:if|elif|define)\s+(?<symbols>[A-Za-z0-9_!\s()&|]+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        internal static string RootNamespace => "ProductKeyManager";

        internal static string ProductionProjectName => RootNamespace;

        internal static string UnitTestsProjectName => $"{RootNamespace}.UnitTests";

        internal static string IntegrationTestsProjectName => $"{RootNamespace}.IntegrationTests";

        internal static string ArchitectureTestsProjectName => $"{RootNamespace}.ArchitectureTests";

        internal static string ProjectSuffix => "csproj";

        internal static int MaximumParameterCount => 7;

        internal static int MaximumCognitiveComplexity => 15;

        internal static int MaximumAccessorCognitiveComplexity => 3;

        internal static int MaximumArgumentLength => 96;

        internal static int MaximumConditionalLength => 72;

        internal static int MaximumInheritanceDepth => 5;

        internal static string RepositoryRoot => Normalise(ReadMetadata("RepositoryRoot"));

        internal static string ProductionDirectory => Normalise(ReadMetadata("ProductionProjectDirectory"));

        internal static string UnitTestsDirectory => Normalise(ReadMetadata("UnitTestsDirectory"));

        internal static string IntegrationTestsDirectory
            => Normalise(ReadMetadata("IntegrationTestsDirectory"));

        internal static string SolutionFilePath => Normalise(ReadMetadata("SolutionPath"));

        internal static string ProductionProjectFilePath
            => Path.Combine(ProductionDirectory, $"{ProductionProjectName}.{ProjectSuffix}");

        internal static IReadOnlyList<string> ProductionSources => EnumerateSources(ProductionDirectory);

        internal static IReadOnlyList<string> UnitTestSources => EnumerateSources(UnitTestsDirectory);

        internal static IReadOnlyList<string> IntegrationTestSources
            => EnumerateSources(IntegrationTestsDirectory);

        internal static IReadOnlyList<string> TestSources
            => UnitTestSources
                .Concat(IntegrationTestSources)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

        internal static IReadOnlyList<string> ProjectFiles
            => Directory.EnumerateFiles(RepositoryRoot, $"*.{ProjectSuffix}", SearchOption.AllDirectories)
                .Where(IsAuthoredPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

        internal static bool IsAuthoredPath(string path)
            => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal) &&
                !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal) &&
                !path.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal);

        internal static bool IsGeneratedPath(string path)
        {
            string fileName = Path.GetFileName(path);

            return fileName.EndsWith(".g.cs", StringComparison.Ordinal) ||
                fileName.EndsWith(".g.i.cs", StringComparison.Ordinal) ||
                fileName.EndsWith(".Designer.cs", StringComparison.Ordinal) ||
                fileName.EndsWith(".generated.cs", StringComparison.Ordinal) ||
                fileName.EndsWith(".AssemblyInfo.cs", StringComparison.Ordinal) ||
                fileName.EndsWith(".AssemblyAttributes.cs", StringComparison.Ordinal) ||
                fileName.EndsWith("GlobalUsings.cs", StringComparison.Ordinal);
        }

        internal static bool IsTestProjectPath(string projectFile)
            => projectFile.Contains($"{Path.DirectorySeparatorChar}{RootNamespace}.",
                    StringComparison.Ordinal) &&
                Path.GetFileNameWithoutExtension(projectFile).EndsWith(TestSuffix, StringComparison.Ordinal);

        internal static CompilationUnitSyntax Parse(string sourceFile)
            => (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(
                File.ReadAllText(sourceFile),
                CreateOptions(sourceFile),
                path: sourceFile).GetRoot();

        internal static IEnumerable<TypeDeclarationSyntax> GetTypeDeclarations(CompilationUnitSyntax root)
            => root.DescendantNodes().OfType<TypeDeclarationSyntax>();

        internal static IEnumerable<BaseTypeDeclarationSyntax> GetTopLevelDeclarations(CompilationUnitSyntax root)
            => root.DescendantNodes()
                .OfType<BaseTypeDeclarationSyntax>()
                .Where(declaration => declaration.Parent is CompilationUnitSyntax ||
                    declaration.Parent is NamespaceDeclarationSyntax);

        internal static IEnumerable<DelegateDeclarationSyntax> GetTopLevelDelegates(CompilationUnitSyntax root)
            => root.DescendantNodes()
                .OfType<DelegateDeclarationSyntax>()
                .Where(declaration => declaration.Parent is CompilationUnitSyntax ||
                    declaration.Parent is NamespaceDeclarationSyntax);

        internal static string GetDeclaredIdentifier(BaseTypeDeclarationSyntax declaration)
            => declaration.Identifier.ValueText;

        internal static string GetDeclaredIdentifier(DelegateDeclarationSyntax declaration)
            => declaration.Identifier.ValueText;

        internal static string ToRelativePath(string path)
            => Path.GetRelativePath(RepositoryRoot, path).Replace(Path.DirectorySeparatorChar, '/');

        internal static int GetLineNumber(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        internal static string Describe(SyntaxNode node)
            => $"{ToRelativePath(node.SyntaxTree.FilePath)}:{GetLineNumber(node)}";

        /// <summary>
        /// Creates parse options that activate every preprocessor branch declared in the file so that
        /// conventions are enforced against inactive branches as well.
        /// </summary>
        internal static CSharpParseOptions CreateOptions(string sourceFile)
        {
            string text = File.ReadAllText(sourceFile);
            HashSet<string> symbols = new(StringComparer.Ordinal);

            foreach (Match match in PreprocessorSymbolPattern.Matches(text))
            {
                foreach (string candidate in Regex.Split(match.Groups["symbols"].Value, @"[^A-Za-z0-9_]+"))
                {
                    if (candidate.Length > 0 && !IsConstant(candidate))
                    {
                        symbols.Add(candidate);
                    }
                }
            }

            return new CSharpParseOptions(
                LanguageVersion.Latest,
                DocumentationMode.Parse,
                SourceCodeKind.Regular,
                symbols);
        }

        internal static void AssertSourcesExist(IReadOnlyList<string> sources, string description)
            => Assert.That(sources, Is.Not.Empty, $"No {description} sources were found.");

        private static bool IsConstant(string candidate)
            => candidate is "if" or "elif" or "define" or "true" or "false";

        private static IReadOnlyList<string> EnumerateSources(string projectDirectory)
        {
            if (!Directory.Exists(projectDirectory))
            {
                throw new DirectoryNotFoundException(
                    $"The configured project directory '{projectDirectory}' does not exist.");
            }

            return Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
                .Where(IsAuthoredPath)
                .Where(path => !IsGeneratedPath(path))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        private static string ReadMetadata(string key)
        {
            AssemblyMetadataAttribute? attribute = typeof(RepositoryFacts).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .SingleOrDefault(metadata => string.Equals(metadata.Key, key, StringComparison.Ordinal));

            if (attribute is null || string.IsNullOrWhiteSpace(attribute.Value))
            {
                throw new InvalidOperationException(
                    $"The architecture test project must declare the '{key}' assembly metadata value.");
            }

            return attribute.Value;
        }

        private static string Normalise(string path)
        {
            string normalised = Path.GetFullPath(path);
            string separator = $"{Path.DirectorySeparatorChar}";

            while (normalised.Length > separator.Length &&
                normalised.EndsWith(separator, StringComparison.Ordinal))
            {
                normalised = normalised[..^1];
            }

            return normalised;
        }
    }
}