using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Enforces the file-level, syntax, namespace, using, layout, and indentation conventions that
    /// are statically decidable from source text and trivia for both production and test sources.
    /// </summary>
    [TestFixture]
    public sealed class SourceFileConventionTests
    {
        private static readonly IReadOnlyList<string> CheckedSources = RepositoryFacts.ProductionSources
            .Concat(RepositoryFacts.TestSources)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        [Test]
        public void GivenCheckedSources_WhenEnumerating_ThenSourcesArePresent()
            => RepositoryFacts.AssertSourcesExist(CheckedSources, "authored");

        [Test]
        public void GivenSourceFiles_WhenCheckingStructure_ThenEachHoldsOneTypeMatchingItsFile()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                string[] identifiers = RepositoryFacts.GetTopLevelDeclarations(root)
                    .Select(RepositoryFacts.GetDeclaredIdentifier)
                    .Concat(RepositoryFacts.GetTopLevelDelegates(root).Select(RepositoryFacts.GetDeclaredIdentifier))
                    .ToArray();
                List<string> nestedTypes = RepositoryFacts.GetTypeDeclarations(root)
                    .Where(declaration => declaration.Parent is TypeDeclarationSyntax)
                    .Select(declaration => declaration.Identifier.ValueText)
                    .ToList();
                string expected = System.IO.Path.GetFileNameWithoutExtension(sourceFile);

                Assert.That(
                    identifiers,
                    Has.Length.EqualTo(1),
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must declare exactly one top-level type.");
                Assert.That(
                    StripArity(identifiers[0]),
                    Is.EqualTo(expected),
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must match its declared type name.");
                Assert.That(
                    nestedTypes,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not declare nested types.");
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingStructure_ThenNamespacesAreBlockScopedAndMatchFolders()
        {
            foreach (string sourceFile in CheckedSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                NamespaceDeclarationSyntax[] namespaces = root.Members
                    .OfType<NamespaceDeclarationSyntax>()
                    .ToArray();

                Assert.That(
                    root.DescendantNodes().OfType<FileScopedNamespaceDeclarationSyntax>(),
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must use a block namespace.");
                Assert.That(
                    namespaces,
                    Has.Length.EqualTo(1),
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must declare exactly one block namespace.");

                string actualNamespace = namespaces[0].Name.ToString();
                string projectDirectory = GetProjectDirectory(sourceFile);
                string relativePath = System.IO.Path.GetRelativePath(projectDirectory, sourceFile);
                string relativeDirectory = System.IO.Path.GetDirectoryName(relativePath) ?? string.Empty;
                string projectName = System.IO.Path.GetFileName(projectDirectory);
                string[] sanitizedDirectoryParts = relativeDirectory
                    .Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => part)
                    .ToArray();
                string expectedNamespace = sanitizedDirectoryParts.Length == 0
                    ? projectName
                    : $"{projectName}.{string.Join(".", sanitizedDirectoryParts)}";

                Assert.That(
                    actualNamespace,
                    Is.EqualTo(expectedNamespace),
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must match its folder namespace.");
                Assert.That(
                    actualNamespace.EndsWith(".Interfaces", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not use an .Interfaces namespace.");
                Assert.That(
                    actualNamespace.EndsWith(".Enums", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not use an .Enums namespace.");
                Assert.That(
                    actualNamespace.EndsWith(".Enumerations", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not use an .Enumerations namespace.");
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingSyntax_ThenProhibitedConstructsAreAbsent()
        {
            foreach (string sourceFile in CheckedSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                string path = RepositoryFacts.ToRelativePath(sourceFile);

                Assert.That(
                    root.DescendantNodes().OfType<GlobalStatementSyntax>(),
                    Is.Empty,
                    $"{path} must not use top-level statements.");
                Assert.That(
                    root.DescendantNodes(descendIntoTrivia: true).OfType<NullableDirectiveTriviaSyntax>(),
                    Is.Empty,
                    $"{path} must not declare #nullable directives.");
                Assert.That(
                    root.DescendantNodes(descendIntoTrivia: true).OfType<RegionDirectiveTriviaSyntax>(),
                    Is.Empty,
                    $"{path} must not use regions.");
                Assert.That(
                    root.DescendantNodes().OfType<ConditionalExpressionSyntax>(),
                    Is.Empty,
                    $"{path} must not use the conditional operator.");
                Assert.That(
                    root.DescendantNodes().OfType<TupleExpressionSyntax>(),
                    Is.Empty,
                    $"{path} must not use tuple expressions.");
                Assert.That(
                    root.DescendantNodes().OfType<TupleTypeSyntax>(),
                    Is.Empty,
                    $"{path} must not use tuple types.");
                Assert.That(
                    root.DescendantNodes().OfType<VariableDeclarationSyntax>()
                        .Where(declaration => declaration.Type.IsKind(SyntaxKind.IdentifierName) &&
                            declaration.Type.ToString() == "var"),
                    Is.Empty,
                    $"{path} must use explicit local types instead of 'var'.");
                Assert.That(
                    root.DescendantNodes().OfType<RefTypeSyntax>()
                        .Where(reference => reference.Parent is ParameterSyntax),
                    Is.Empty,
                    $"{path} must not declare ref parameters.");
                Assert.That(
                    root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                        .Where(directive => directive.GlobalKeyword != default),
                    Is.Empty,
                    $"{path} must not declare global using directives.");
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingSyntax_ThenNoInitAccessorsAreDeclared()
        {
            foreach (string sourceFile in CheckedSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<AccessorDeclarationSyntax> initAccessors = root.DescendantNodes()
                    .OfType<AccessorDeclarationSyntax>()
                    .Where(accessor => accessor.Keyword.IsKind(SyntaxKind.InitKeyword));

                Assert.That(
                    initAccessors,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not declare init accessors.");
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingFields_ThenPublicConstsAreAbsent()
        {
            foreach (string sourceFile in CheckedSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<FieldDeclarationSyntax> publicConstants = root.DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Where(field => field.Modifiers.Any(SyntaxKind.PublicKeyword) &&
                        field.Modifiers.Any(SyntaxKind.ConstKeyword));

                Assert.That(
                    publicConstants,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must expose constants as properties.");
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingControlFlow_ThenBodiesAreBracedAndElseStaysOnOneLine()
        {
            foreach (string sourceFile in CheckedSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                string[] lines = System.IO.File.ReadAllLines(sourceFile);

                foreach (IfStatementSyntax statement in root.DescendantNodes().OfType<IfStatementSyntax>())
                {
                    Assert.That(
                        statement.Statement is BlockSyntax,
                        Is.True,
                        $"{RepositoryFacts.Describe(statement)} must brace its body.");
                }

                foreach (ElseClauseSyntax clause in root.DescendantNodes().OfType<ElseClauseSyntax>())
                {
                    int braceLine = clause.ElseKeyword.GetLocation().GetLineSpan().StartLinePosition.Line;
                    string elseLineText = lines[braceLine];
                    string precedingText = elseLineText[..elseLineText.IndexOf("else", StringComparison.Ordinal)];

                    Assert.That(
                        precedingText.Contains("}", StringComparison.Ordinal),
                        Is.True,
                        $"{RepositoryFacts.Describe(clause)} must place 'else' on the same line as the closing brace.");
                }
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingLayout_ThenNoBlankLinePrecedesAClosingDelimiter()
        {
            foreach (string sourceFile in CheckedSources)
            {
                string[] lines = System.IO.File.ReadAllLines(sourceFile);

                for (int index = 1; index < lines.Length; index += 1)
                {
                    string trimmed = lines[index].TrimStart();

                    if (trimmed.Length == 0)
                    {
                        continue;
                    }

                    if (!trimmed.StartsWith("}", StringComparison.Ordinal) &&
                        !trimmed.StartsWith("]", StringComparison.Ordinal) &&
                        !trimmed.StartsWith(")", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Assert.That(
                        lines[index - 1].Trim().Length,
                        Is.GreaterThan(0),
                        $"{RepositoryFacts.ToRelativePath(sourceFile)}:{index + 1} must not be preceded by a blank line.");
                }
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingLineSplitting_ThenOperatorsArePlacedAtLineEnd()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                string[] lines = System.IO.File.ReadAllLines(sourceFile);

                for (int index = 0; index < lines.Length; index += 1)
                {
                    string trimmed = lines[index].Trim();

                    Assert.That(
                        trimmed.EndsWith("=>", StringComparison.Ordinal),
                        Is.False,
                        $"{RepositoryFacts.ToRelativePath(sourceFile)}:{index + 1} must not end a line with '=>'.");
                    Assert.That(
                        trimmed.StartsWith("&&", StringComparison.Ordinal) ||
                            trimmed.StartsWith("||", StringComparison.Ordinal),
                        Is.False,
                        $"{RepositoryFacts.ToRelativePath(sourceFile)}:{index + 1} must place the operator at the line end.");
                }
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingDocumentation_ThenAttributesHaveNoSpacedEquals()
        {
            foreach (string sourceFile in CheckedSources)
            {
                string[] lines = System.IO.File.ReadAllLines(sourceFile);

                for (int index = 0; index < lines.Length; index += 1)
                {
                    string trimmed = lines[index].TrimStart();

                    if (!trimmed.StartsWith("///", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Assert.That(
                        trimmed.Contains(" = ", StringComparison.Ordinal),
                        Is.False,
                        $"{RepositoryFacts.ToRelativePath(sourceFile)}:{index + 1} must not space XML doc attributes.");
                }
            }
        }

        [Test]
        public void GivenSourceFiles_WhenCheckingComments_ThenNoUnresolvedTaskTagsRemain()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                string text = System.IO.File.ReadAllText(sourceFile);

                Assert.That(
                    text.Contains("TODO", StringComparison.Ordinal) ||
                        text.Contains("FIXME", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not contain unresolved task tags.");
            }
        }

        [Test]
        public void GivenProgramFile_WhenCheckingEntryPoint_ThenADefaultMainIsDeclared()
        {
            string programFile = RepositoryFacts.ProductionSources
                .Single(path => System.IO.Path.GetFileName(path) == "Program.cs");
            CompilationUnitSyntax root = RepositoryFacts.Parse(programFile);
            MethodDeclarationSyntax[] mains = root.DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.Identifier.ValueText == "Main")
                .ToArray();

            Assert.That(mains, Has.Length.EqualTo(1));
            Assert.That(
                mains[0].Modifiers.Any(SyntaxKind.StaticKeyword),
                Is.True,
                "The entry point must be static.");
        }

        private static string GetProjectDirectory(string sourceFile)
        {
            foreach (string directory in new[] { RepositoryFacts.IntegrationTestsDirectory,
                RepositoryFacts.UnitTestsDirectory, RepositoryFacts.ProductionDirectory })
            {
                if (sourceFile.StartsWith(directory, StringComparison.Ordinal))
                {
                    return directory;
                }
            }

            throw new InvalidOperationException($"The project directory for '{sourceFile}' could not be resolved.");
        }

        private static string StripArity(string identifier)
        {
            int index = identifier.IndexOf('<', StringComparison.Ordinal);

            return index < 0 ? identifier : identifier[..index];
        }
    }
}