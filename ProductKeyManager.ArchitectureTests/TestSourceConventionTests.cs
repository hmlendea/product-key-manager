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
    /// Enforces the declared test-source conventions across the unit, integration, and architecture
    /// test projects, including fixture structure, naming, framework selection, and assertions.
    /// </summary>
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        private static readonly IReadOnlyList<string> TestSources = RepositoryFacts.TestSources;

        [Test]
        public void GivenTestSources_WhenEnumerating_ThenTestSourcesArePresent()
            => RepositoryFacts.AssertSourcesExist(TestSources, "test");

        [Test]
        public void GivenTestSources_WhenInspectingFixtures_ThenStructuresAreDeclared()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                ClassDeclarationSyntax[] fixtures = root.DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.AttributeLists.ToString().Contains("TestFixture", StringComparison.Ordinal))
                    .ToArray();
                string expected = System.IO.Path.GetFileNameWithoutExtension(sourceFile);

                if (fixtures.Length == 0)
                {
                    continue;
                }

                Assert.That(
                    fixtures,
                    Has.Length.EqualTo(1),
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must declare one test fixture.");
                Assert.That(
                    fixtures[0].Identifier.ValueText,
                    Is.EqualTo(expected),
                    RepositoryFacts.ToRelativePath(sourceFile));
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingFixtures_ThenNamesIdentifySubjectsOrDummies()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (ClassDeclarationSyntax fixture in root.DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.AttributeLists.ToString().Contains("TestFixture", StringComparison.Ordinal)))
                {
                    Assert.That(
                        fixture.Identifier.ValueText,
                        Does.EndWith("Tests"),
                        $"{RepositoryFacts.Describe(fixture)} must end with Tests.");
                    Assert.That(
                        fixture.Identifier.ValueText is "AdditionalApiTests" or "ExtraTests"
                            or "MiscellaneousTests" or "CommonApiTests",
                        Is.False,
                        $"{RepositoryFacts.Describe(fixture)} must not use a catch-all name.");
                    Assert.That(
                        fixture.Modifiers.Any(SyntaxKind.SealedKeyword),
                        Is.True,
                        $"{RepositoryFacts.Describe(fixture)} must be sealed.");
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingMethods_ThenBusinessTestsFollowGivenWhenThen()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<MethodDeclarationSyntax> testMethods = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.Any(list => list.Attributes.Any(attribute =>
                        attribute.Name.ToString() is "Test" or "TestCase" or "TestCaseSource")));

                foreach (MethodDeclarationSyntax method in testMethods)
                {
                    string name = method.Identifier.ValueText;

                    Assert.That(name, Does.StartWith("Given"), RepositoryFacts.Describe(method));
                    Assert.That(name, Does.Contain("_When"), RepositoryFacts.Describe(method));
                    Assert.That(name, Does.Contain("_Then"), RepositoryFacts.Describe(method));
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingMethods_ThenParametersAreWithinTheLimit()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    Assert.That(
                        method.ParameterList.Parameters.Count,
                        Is.LessThanOrEqualTo(RepositoryFacts.MaximumParameterCount),
                        RepositoryFacts.Describe(method));
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingFrameworks_ThenNUnitConstraintsAreUsed()
        {
            foreach (string sourceFile in TestSources)
            {
                string text = System.IO.File.ReadAllText(sourceFile);

                Assert.That(
                    text.Contains("Assert.AreEqual", StringComparison.Ordinal) ||
                        text.Contains("Assert.IsTrue", StringComparison.Ordinal) ||
                        text.Contains("Assert.IsFalse", StringComparison.Ordinal) ||
                        text.Contains("Assert.IsNotNull", StringComparison.Ordinal) ||
                        text.Contains("Assert.IsNull", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must use the NUnit constraint model.");
                Assert.That(
                    text.Contains("Assert.True(", StringComparison.Ordinal) ||
                        text.Contains("Assert.False(", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must assert with Assert.That.");
                Assert.That(
                    text.Contains("Thread.Sleep", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not sleep.");
                Assert.That(
                    text.Contains("[Ignore", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not ignore tests.");
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingAssertions_ThenBooleanLiteralsAreNotAsserted()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<InvocationExpressionSyntax> booleanLiteralAssertions = root.DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.ToString().EndsWith(".That", StringComparison.Ordinal))
                    .Where(invocation => invocation.ArgumentList.Arguments.Count > 0)
                    .Where(invocation => invocation.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax);

                Assert.That(
                    booleanLiteralAssertions,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must assert the condition under test.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenInspectingFixtures_ThenAnAssertionOrVerificationExists()
        {
            foreach (string sourceFile in RepositoryFacts.UnitTestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<MethodDeclarationSyntax> testMethods = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.Any(list => list.Attributes.Any(attribute =>
                        attribute.Name.ToString() is "Test" or "TestCase" or "TestCaseSource")));

                foreach (MethodDeclarationSyntax method in testMethods)
                {
                    string body = method.ToString();

                    Assert.That(
                        body.Contains("Assert.", StringComparison.Ordinal) ||
                            body.Contains("Received(", StringComparison.Ordinal) ||
                            body.Contains("DidNotReceive(", StringComparison.Ordinal),
                        Is.True,
                        $"{RepositoryFacts.Describe(method)} must contain an assertion or verification.");
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingSetup_ThenSetUpIsNamedAndParameterless()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                MethodDeclarationSyntax[] setups = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.ToString().Contains("SetUp", StringComparison.Ordinal))
                    .ToArray();

                foreach (MethodDeclarationSyntax setup in setups)
                {
                    Assert.That(
                        setup.Identifier.ValueText,
                        Is.EqualTo("SetUp"),
                        RepositoryFacts.Describe(setup));
                    Assert.That(
                        setup.ParameterList.Parameters,
                        Is.Empty,
                        RepositoryFacts.Describe(setup));
                }

                foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
                {
                    if (field.Modifiers.Any(SyntaxKind.StaticKeyword) ||
                        field.Modifiers.Any(SyntaxKind.ConstKeyword))
                    {
                        continue;
                    }

                    Assert.That(
                        field.Modifiers.Any(SyntaxKind.PrivateKeyword),
                        Is.True,
                        $"{RepositoryFacts.Describe(field)} must be a private fixture field.");
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingHelpers_ThenBuildersSitAtTheClassBottomAndAreStatic()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (TypeDeclarationSyntax fixture in RepositoryFacts.GetTypeDeclarations(root))
                {
                    MethodDeclarationSyntax[] members = fixture.Members.OfType<MethodDeclarationSyntax>().ToArray();
                    MethodDeclarationSyntax[] helpers = members
                        .Where(method => method.Modifiers.Any(SyntaxKind.PrivateKeyword) &&
                            method.Identifier.ValueText.StartsWith("Build", StringComparison.Ordinal))
                        .ToArray();

                    if (helpers.Length == 0)
                    {
                        continue;
                    }

                    Assert.That(
                        members.Skip(members.Length - helpers.Length).SequenceEqual(helpers),
                        Is.True,
                        $"{RepositoryFacts.Describe(fixture)} must place BuildXxx/CreateXxx helpers at the class bottom.");

                    foreach (MethodDeclarationSyntax helper in helpers)
                    {
                        Assert.That(
                            helper.Modifiers.Any(SyntaxKind.StaticKeyword) ||
                                helper.Modifiers.Any(SyntaxKind.AsyncKeyword),
                            Is.True,
                            $"{RepositoryFacts.Describe(helper)} must be static when it holds no instance state.");
                    }
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenInspectingDummies_ThenNestedDeclarationsAreAbsent()
        {
            foreach (string sourceFile in TestSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<BaseTypeDeclarationSyntax> nested = root.DescendantNodes()
                    .OfType<BaseTypeDeclarationSyntax>()
                    .Where(declaration => declaration.Parent is TypeDeclarationSyntax);

                Assert.That(
                    nested,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must declare dummy types in separate top-level files.");
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenInspectingFrameworks_ThenIntegrationPackagesAreUsed()
        {
            string projectFile = RepositoryFacts.ProjectFiles
                .Single(path => System.IO.Path.GetFileName(path) == "ProductKeyManager.IntegrationTests.csproj");
            string text = System.IO.File.ReadAllText(projectFile);

            Assert.That(text.Contains("Microsoft.AspNetCore.Mvc.Testing", StringComparison.Ordinal), Is.True);
            Assert.That(text.Contains("NUnit", StringComparison.Ordinal), Is.True);
            Assert.That(text.Contains("xunit", StringComparison.OrdinalIgnoreCase), Is.False);
        }
    }
}