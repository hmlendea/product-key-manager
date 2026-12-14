using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

using NUnit.Framework;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Enforces the project, package, solution, and assembly-metadata conventions declared by the
    /// C# project and solution instructions.
    /// </summary>
    [TestFixture]
    public sealed class ProjectConventionTests
    {
        [Test]
        public void GivenProjectFiles_WhenInspectingProperties_ThenRequiredSettingsAreDeclared()
        {
            IReadOnlyList<string> projectFiles = RepositoryFacts.ProjectFiles;

            Assert.That(projectFiles, Is.Not.Empty);

            foreach (string projectFile in projectFiles)
            {
                XDocument project = XDocument.Load(projectFile);
                XElement properties = project.Descendants("PropertyGroup").First();

                Assert.That(GetProperty(properties, "TargetFramework"), Is.EqualTo("net10.0"), projectFile);
                Assert.That(GetProperty(properties, "ImplicitUsings"), Is.EqualTo("disable"), projectFile);
                Assert.That(GetProperty(properties, "LangVersion"), Is.EqualTo("latest"), projectFile);
                Assert.That(GetProperty(properties, "Nullable"), Is.EqualTo("enable"), projectFile);
                Assert.That(GetProperty(properties, "IsPackable"), Is.EqualTo("false"), projectFile);
                Assert.That(project.Descendants("InternalsVisibleTo"), Is.Empty, projectFile);

                if (RepositoryFacts.IsTestProjectPath(projectFile))
                {
                    Assert.That(GetProperty(properties, "IsTestProject"), Is.EqualTo("true"), projectFile);
                    Assert.That(GetProperty(properties, "ExcludeFromCodeCoverage"), Is.EqualTo("true"), projectFile);
                }
            }
        }

        [Test]
        public void GivenProjectFiles_WhenInspectingPackageReferences_ThenReferencesAreAlphabetical()
        {
            foreach (string projectFile in RepositoryFacts.ProjectFiles)
            {
                XDocument project = XDocument.Load(projectFile);
                string[] packageNames = project.Descendants("PackageReference")
                    .Select(reference => (string?)reference.Attribute("Include") ?? string.Empty)
                    .ToArray();

                Assert.That(
                    packageNames,
                    Is.EqualTo(packageNames.OrderBy(name => name, StringComparer.Ordinal).ToArray()),
                    projectFile);
            }
        }

        [Test]
        public void GivenSolutionFile_WhenInspectingProjects_ThenStructureAndOrderingAreValid()
        {
            string solutionPath = RepositoryFacts.SolutionFilePath;

            Assert.That(File.Exists(solutionPath), Is.True, solutionPath);

            XDocument solution = XDocument.Load(solutionPath);

            Assert.That(solution.Declaration, Is.Null);
            Assert.That(solution.Root!.Name.LocalName, Is.EqualTo("Solution"));
            Assert.That(solution.Root.Attributes(), Is.Empty);

            string[] projectPaths = solution.Root.Elements("Project")
                .Select(project =>
                {
                    Assert.That(project.Attributes().Count(), Is.EqualTo(1));
                    Assert.That(project.Attribute("Path"), Is.Not.Null);

                    return (string)project.Attribute("Path")!;
                })
                .ToArray();

            Assert.That(
                projectPaths,
                Is.EqualTo(new[]
                {
                    "ProductKeyManager/ProductKeyManager.csproj",
                    "ProductKeyManager.ArchitectureTests/ProductKeyManager.ArchitectureTests.csproj",
                    "ProductKeyManager.IntegrationTests/ProductKeyManager.IntegrationTests.csproj",
                    "ProductKeyManager.UnitTests/ProductKeyManager.UnitTests.csproj"
                }));

            foreach (string projectPath in projectPaths)
            {
                string directory = Path.GetDirectoryName(projectPath)!;
                string projectName = Path.GetFileNameWithoutExtension(projectPath);

                Assert.That(directory, Is.EqualTo(projectName), projectPath);
                Assert.That(directory.StartsWith("src", StringComparison.Ordinal), Is.False, projectPath);
            }
        }

        [Test]
        public void GivenProjectFiles_WhenInspectingPaths_ThenEveryProjectSitsInItsOwnTopLevelFolder()
        {
            foreach (string projectFile in RepositoryFacts.ProjectFiles)
            {
                string relative = Path.GetRelativePath(RepositoryFacts.RepositoryRoot, projectFile);
                string[] segments = relative.Split(Path.DirectorySeparatorChar);

                Assert.That(
                    segments,
                    Has.Length.EqualTo(2),
                    $"{relative} must live in a single project folder at the repository root.");
                Assert.That(
                    segments[0],
                    Is.EqualTo(Path.GetFileNameWithoutExtension(projectFile)),
                    relative);
            }
        }

        [Test]
        public void GivenArchitectureTestProject_WhenInspectingMetadata_ThenProjectLocationsAreDeclared()
        {
            XDocument project = XDocument.Load(Path.Combine(
                RepositoryFacts.RepositoryRoot,
                RepositoryFacts.ArchitectureTestsProjectName,
                $"{RepositoryFacts.ArchitectureTestsProjectName}.csproj"));
            string[] metadataKeys = project.Descendants("AssemblyMetadata")
                .Select(metadata => (string?)metadata.Attribute("Include") ?? string.Empty)
                .ToArray();

            Assert.That(metadataKeys, Does.Contain("RepositoryRoot"));
            Assert.That(metadataKeys, Does.Contain("ProductionProjectDirectory"));
            Assert.That(metadataKeys, Does.Contain("UnitTestsDirectory"));
            Assert.That(metadataKeys, Does.Contain("IntegrationTestsDirectory"));
            Assert.That(metadataKeys, Does.Contain("SolutionPath"));
        }

        private static string GetProperty(XElement properties, string name)
            => properties.Element(name)?.Value ?? string.Empty;
    }
}