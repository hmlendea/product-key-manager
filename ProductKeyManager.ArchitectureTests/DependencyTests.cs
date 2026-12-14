using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using ProductKeyManager.Configuration;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

using ReflectionAssembly = System.Reflection.Assembly;
using ReflectionType = System.Type;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Enforces the documented layer dependency matrix at both the compiled-type level and the
    /// project/assembly-reference level, together with internal-visibility and package rules.
    /// The documented coupling where the application layer consumes API request and response
    /// contracts is a narrowly scoped exception, so the API layer may reference only the service
    /// abstraction and its contracts; service types must not reference controllers.
    /// </summary>
    [TestFixture]
    public sealed class DependencyTests
    {
        private const string ApiNamespace = "ProductKeyManager.Api";
        private const string ConfigurationNamespace = "ProductKeyManager.Configuration";
        private const string DomainNamespace = "ProductKeyManager.Service.Models";
        private const string InfrastructureNamespace = "ProductKeyManager.DataAccess";
        private const string LoggingNamespace = "ProductKeyManager.Logging";
        private const string ServiceNamespace = "ProductKeyManager.Service";

        private static readonly ReflectionAssembly productionAssembly = typeof(DataStoreSettings).Assembly;

        private static readonly Architecture productionArchitecture = new ArchLoader()
            .LoadAssemblies(productionAssembly)
            .Build();

        [Test]
        public void GivenProductionAssembly_WhenLoadingArchitecture_ThenOnlyTheProductionAssemblyIsLoaded()
            => Assert.That(
                productionArchitecture.Assemblies.Select(assembly => assembly.Name),
                Is.EquivalentTo(new[] { productionAssembly.GetName().Name }));

        [TestCase(ApiNamespace, InfrastructureNamespace, true)]
        [TestCase(ApiNamespace, DomainNamespace, true)]
        [TestCase($"{ApiNamespace}.Models", $"{ApiNamespace}.Controllers", false)]
        [TestCase(ServiceNamespace, $"{ApiNamespace}.Controllers", true)]
        [TestCase(DomainNamespace, ApiNamespace, true)]
        [TestCase(DomainNamespace, InfrastructureNamespace, true)]
        [TestCase(DomainNamespace, "Microsoft.AspNetCore", true)]
        [TestCase(DomainNamespace, "Microsoft.EntityFrameworkCore", true)]
        [TestCase(DomainNamespace, "Dapper", true)]
        [TestCase(DomainNamespace, "MediatR", true)]
        [TestCase(ConfigurationNamespace, ApiNamespace, true)]
        [TestCase(ConfigurationNamespace, ServiceNamespace, true)]
        [TestCase(ConfigurationNamespace, InfrastructureNamespace, true)]
        [TestCase(LoggingNamespace, ApiNamespace, true)]
        [TestCase(LoggingNamespace, InfrastructureNamespace, true)]
        [TestCase(InfrastructureNamespace, ApiNamespace, true)]
        [TestCase(InfrastructureNamespace, ServiceNamespace, true)]
        [TestCase(ApiNamespace, "Microsoft.EntityFrameworkCore", true)]
        [TestCase(ApiNamespace, "Dapper", true)]
        [TestCase(InfrastructureNamespace, "Microsoft.EntityFrameworkCore", true)]
        [TestCase(InfrastructureNamespace, "Dapper", true)]
        public void GivenComponents_WhenCheckingDependencies_ThenBoundariesArePreserved(
            string sourceNamespace,
            string forbiddenNamespace,
            bool includeSubnamespaces)
        {
            IObjectProvider<IType> sourceTypes = SelectNamespace(sourceNamespace, includeSubnamespaces);
            IObjectProvider<IType> forbiddenTypes = SelectNamespace(forbiddenNamespace, true);

            Assert.That(
                sourceTypes.GetObjects(productionArchitecture),
                Is.Not.Empty,
                $"The '{sourceNamespace}' boundary must select production types.");


            Types().That().Are(sourceTypes).Should().NotDependOnAny(forbiddenTypes)
                .Because($"{sourceNamespace} must not depend on {forbiddenNamespace}")
                .Check(productionArchitecture);
        }

        [Test]
        public void GivenControllers_WhenCheckingDependencies_ThenTheServiceAbstractionIsUsed()
        {
            ReflectionType[] controllers = productionAssembly.GetTypes()
                .Where(type => type.Name.EndsWith("Controller", StringComparison.Ordinal))
                .ToArray();
            ReflectionType? serviceAbstraction = productionAssembly.GetType($"{ServiceNamespace}.IProductKeyService");
            ReflectionType? concreteService = productionAssembly.GetType($"{ServiceNamespace}.ProductKeyService");

            Assert.That(controllers, Is.Not.Empty);
            Assert.That(serviceAbstraction, Is.Not.Null);
            Assert.That(concreteService, Is.Not.Null);

            foreach (ReflectionType controller in controllers)
            {
                ParameterInfo[] parameters = controller
                    .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                    .SelectMany(constructor => constructor.GetParameters())
                    .ToArray();

                Assert.That(
                    parameters.Any(parameter => parameter.ParameterType == serviceAbstraction),
                    Is.True,
                    $"{controller.FullName} must depend on the IProductKeyService abstraction.");
                Assert.That(
                    parameters.Any(parameter => parameter.ParameterType == concreteService),
                    Is.False,
                    $"{controller.FullName} must not depend on the concrete ProductKeyService.");
                Assert.That(
                    parameters.Any(parameter => parameter.ParameterType == typeof(Configuration.SecuritySettings)),
                    Is.True,
                    $"{controller.FullName} must obtain the shared secret from SecuritySettings.");
            }
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingReferences_ThenNoTestFriendAssembliesExist()
            => Assert.That(
                productionAssembly.GetCustomAttributes<InternalsVisibleToAttribute>(),
                Is.Empty);

        [Test]
        public void GivenProductionAssembly_WhenInspectingReferences_ThenTestAssembliesAreAbsent()
        {
            string[] references = productionAssembly.GetReferencedAssemblies()
                .Select(reference => reference.Name ?? string.Empty)
                .ToArray();

            Assert.That(references, Is.Not.Empty);
            Assert.That(
                references.Where(IsForbiddenDependency),
                Is.Empty,
                "The production assembly must not reference test frameworks or database providers.");
        }

        [Test]
        public void GivenProductionProject_WhenInspectingReferences_ThenOnlyProductionDependenciesExist()
        {
            XDocument project = XDocument.Load(RepositoryFacts.ProductionProjectFilePath);
            string[] packageNames = project.Descendants("PackageReference")
                .Select(reference => (string?)reference.Attribute("Include") ?? string.Empty)
                .ToArray();

            Assert.That(packageNames, Is.Not.Empty);
            Assert.That(packageNames.Where(IsForbiddenDependency), Is.Empty);
            Assert.That(project.Descendants("ProjectReference"), Is.Empty);
            Assert.That(project.Descendants("InternalsVisibleTo"), Is.Empty);
            Assert.That(project.Descendants("AssemblyAttribute").Where(attribute =>
                ((string?)attribute.Attribute("Include") ?? string.Empty)
                    .Contains("InternalsVisibleTo", StringComparison.Ordinal)), Is.Empty);
        }

        [Test]
        public void GivenTestProjects_WhenInspectingReferences_ThenProductionIsReferencedWithoutFriendAccess()
        {
            XDocument[] testProjects = RepositoryFacts.ProjectFiles
                .Where(RepositoryFacts.IsTestProjectPath)
                .Select(XDocument.Load)
                .ToArray();

            Assert.That(testProjects, Is.Not.Empty);

            foreach (XDocument project in testProjects)
            {
                string[] referencedProjects = project.Descendants("ProjectReference")
                    .Select(reference => (string?)reference.Attribute("Include") ?? string.Empty)
                    .ToArray();

                Assert.That(referencedProjects, Is.Not.Empty);
                Assert.That(
                    referencedProjects.Any(path => path.Contains(RepositoryFacts.ProductionProjectName,
                        StringComparison.Ordinal)),
                    Is.True);
                Assert.That(project.Descendants("InternalsVisibleTo"), Is.Empty);
            }
        }

        [TestCase(ConfigurationNamespace)]
        [TestCase(DomainNamespace)]
        [TestCase(InfrastructureNamespace)]
        [TestCase(LoggingNamespace)]
        [TestCase($"{ServiceNamespace}.Mapping")]
        public void GivenIndependentComponents_WhenCheckingCycles_ThenNoCycleExists(string component)
        {
            Assert.That(
                SelectNamespace(component, true).GetObjects(productionArchitecture),
                Is.Not.Empty,
                $"The '{component}' component must select production types.");

            foreach (string other in new[] { ConfigurationNamespace, DomainNamespace, InfrastructureNamespace,
                LoggingNamespace, $"{ServiceNamespace}.Mapping" })
            {
                if (string.Equals(component, other, StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.That(
                    string.Equals(component, other, StringComparison.Ordinal) ||
                        !NamespaceDependsOn(component, other) ||
                        !NamespaceDependsOn(other, component),
                    Is.True,
                    $"A dependency cycle must not exist between '{component}' and '{other}'.");
            }
        }

        private static bool IsForbiddenDependency(string name)
            => name.Contains("NUnit", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Moq", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("NSubstitute", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("EntityFramework", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Dapper", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Dynamo", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Mongo", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Sql", StringComparison.OrdinalIgnoreCase);

        private static IObjectProvider<IType> SelectNamespace(string namespaceName, bool includeSubnamespaces)
        {
            string namespacePattern = includeSubnamespaces
                ? $"^{Regex.Escape(namespaceName)}(\\..*)?$"
                : $"^{Regex.Escape(namespaceName)}$";

            return Types().That().ResideInNamespaceMatching(namespacePattern);
        }

        private static bool NamespaceDependsOn(string sourceNamespace, string targetNamespace)
            => productionAssembly.GetTypes()
                .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
                .Where(type => type.Namespace is not null &&
                    (type.Namespace == sourceNamespace ||
                        type.Namespace.StartsWith($"{sourceNamespace}.", StringComparison.Ordinal)))
                .Any(type => ReferencedNamespaces(type)
                    .Any(@namespace => @namespace == targetNamespace ||
                        @namespace.StartsWith($"{targetNamespace}.", StringComparison.Ordinal)));

        private static IEnumerable<string> ReferencedNamespaces(ReflectionType type)
        {
            IEnumerable<ReflectionType> referenced = type
                .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                    BindingFlags.Static)
                .SelectMany(constructor => constructor.GetParameters())
                .Select(parameter => parameter.ParameterType)
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                        BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Select(method => method.ReturnType))
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                        BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .SelectMany(method => method.GetParameters())
                    .Select(parameter => parameter.ParameterType))
                .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                        BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Select(property => property.PropertyType))
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                        BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Select(field => field.FieldType))
                .Concat(type.GetInterfaces());

            return referenced
                .Select(Unwrap)
                .Select(referencedType => referencedType.Namespace)
                .Where(@namespace => !string.IsNullOrEmpty(@namespace))
                .Select(@namespace => @namespace!);
        }

        private static ReflectionType Unwrap(ReflectionType type)
            => type.IsGenericType
                ? type.GetGenericArguments()[0]
                : type;
    }
}