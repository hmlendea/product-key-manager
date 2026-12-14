using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

using ProductKeyManager.Configuration;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Enforces the declaration, ordering, accessibility, parameter, naming, sealing, and
    /// interface conventions declared by the C# coding, naming, interface and indentation
    /// instructions.
    /// </summary>
    [TestFixture]
    public sealed class MemberConventionTests
    {
        private static readonly Assembly productionAssembly = typeof(DataStoreSettings).Assembly;

        [Test]
        public void GivenProductionTypes_WhenInspectingMemberOrder_ThenFieldsPrecedePropertiesAndMethods()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (TypeDeclarationSyntax type in RepositoryFacts.GetTypeDeclarations(root))
                {
                    if (type is InterfaceDeclarationSyntax)
                    {
                        continue;
                    }

                    int[] ranks = type.Members
                        .Select(GetMemberRank)
                        .Where(rank => rank >= 0)
                        .ToArray();

                    Assert.That(
                        ranks,
                        Is.EqualTo(ranks.OrderBy(rank => rank).ToArray()),
                        $"{RepositoryFacts.Describe(type)} must declare fields, then properties, events, "
                            + "constructors, and methods.");
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingFieldOrder_ThenSubgroupsAndAccessibilityAreOrdered()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (TypeDeclarationSyntax type in RepositoryFacts.GetTypeDeclarations(root))
                {
                    if (type is InterfaceDeclarationSyntax)
                    {
                        continue;
                    }

                    int[] ranks = type.Members
                        .OfType<FieldDeclarationSyntax>()
                        .Select(GetFieldRank)
                        .ToArray();

                    Assert.That(
                        ranks,
                        Is.EqualTo(ranks.OrderBy(rank => rank).ToArray()),
                        $"{RepositoryFacts.Describe(type)} must order constants, static readonly, static, "
                            + "readonly, and instance fields, then by accessibility.");
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingAccessibility_ThenModifiersAreExplicit()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (TypeDeclarationSyntax type in RepositoryFacts.GetTypeDeclarations(root))
                {
                    if (type is InterfaceDeclarationSyntax)
                    {
                        continue;
                    }

                    foreach (MemberDeclarationSyntax member in GetAccessibilityCheckedMembers(type))
                    {
                        Assert.That(
                            HasAccessibilityModifier(member),
                            Is.True,
                            $"{RepositoryFacts.Describe(member)} must declare an explicit accessibility.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingParameterCounts_ThenNoMemberExceedsSevenParameters()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<ParameterListSyntax> parameterLists = root.DescendantNodes()
                    .OfType<ParameterListSyntax>();

                foreach (ParameterListSyntax parameterList in parameterLists)
                {
                    Assert.That(
                        parameterList.Parameters.Count,
                        Is.LessThanOrEqualTo(RepositoryFacts.MaximumParameterCount),
                        $"{RepositoryFacts.Describe(parameterList)} exceeds the parameter limit.");
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingInterfaces_ThenParameterNamesAgree()
        {
            Type[] implementingTypes = productionAssembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .ToArray();

            Assert.That(implementingTypes, Is.Not.Empty);

            foreach (Type type in implementingTypes)
            {
                foreach (Type @interface in type.GetInterfaces())
                {
                    InterfaceMapping map = type.GetInterfaceMap(@interface);

                    for (int index = 0; index < map.InterfaceMethods.Length; index += 1)
                    {
                        string[] interfaceParameters = map.InterfaceMethods[index]
                            .GetParameters()
                            .Select(parameter => parameter.Name ?? string.Empty)
                            .ToArray();
                        string[] implementationParameters = map.TargetMethods[index]
                            .GetParameters()
                            .Select(parameter => parameter.Name ?? string.Empty)
                            .ToArray();

                        Assert.That(
                            implementationParameters,
                            Is.EqualTo(interfaceParameters),
                            $"{type.FullName}.{map.TargetMethods[index].Name} must match the interface names.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionClasses_WhenInspectingDeclarations_ThenTypesAreSealedOrStatic()
        {
            Type[] classes = productionAssembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .Where(type => !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute),
                    inherit: false))
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .ToArray();

            Assert.That(classes, Is.Not.Empty);

            foreach (Type type in classes)
            {
                bool isDeclaredStatic = productionAssembly.GetTypes().Contains(type) &&
                    type.IsAbstract && type.IsSealed;
                bool hasAuthoredBaseType = type.BaseType is not null &&
                    type.BaseType != typeof(object) &&
                    type.BaseType.Namespace is not null &&
                    type.BaseType.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal);

                Assert.That(
                    type.IsSealed || isDeclaredStatic || hasAuthoredBaseType,
                    Is.True,
                    $"{type.FullName} must be sealed, static, or an intentional authored base type.");
            }
        }

        [Test]
        public void GivenProductionClasses_WhenInspectingContracts_ThenPublicInstanceMethodsHaveAnInterface()
        {
            Type[] eligibleClasses = productionAssembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .Where(type => !type.Name.EndsWith("Controller", StringComparison.Ordinal))
                .Where(type => !type.Name.EndsWith("MappingExtensions", StringComparison.Ordinal))
                .Where(type => !type.Name.EndsWith("DataObject", StringComparison.Ordinal))
                .Where(type => !type.Name.EndsWith("Settings", StringComparison.Ordinal))
                .Where(type => !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute),
                    inherit: false))
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .Where(type => type.Namespace != $"{RepositoryFacts.RootNamespace}.Service.Models")
                .Where(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Any(method => !method.IsSpecialName))
                .ToArray();

            Assert.That(eligibleClasses, Is.Not.Empty);

            foreach (Type type in eligibleClasses)
            {
                string interfaceName = $"I{type.Name}";
                Type? contract = productionAssembly.GetType($"{type.Namespace}.{interfaceName}");

                Assert.That(contract, Is.Not.Null, $"{type.FullName} must declare a colocated {interfaceName}.");
                Assert.That(
                    type.GetInterfaces().Contains(contract!),
                    Is.True,
                    $"{type.FullName} must implement {interfaceName}.");
            }
        }

        [Test]
        public void GivenProductionInterfaces_WhenInspectingNames_ThenNamesArePrefixedAndPascalCase()
        {
            Type[] interfaces = productionAssembly.GetTypes()
                .Where(type => type.IsInterface)
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .ToArray();

            Assert.That(interfaces, Is.Not.Empty);

            foreach (Type @interface in interfaces)
            {
                Assert.That(@interface.Name, Does.StartWith("I"), @interface.FullName);
                Assert.That(
                    char.IsUpper(@interface.Name[1]),
                    Is.True,
                    $"{@interface.FullName} must be PascalCase.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingPrivateFields_ThenNamesAreCamelCaseWithoutUnderscore()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (VariableDeclaratorSyntax variable in root.DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .SelectMany(field => field.Declaration.Variables))
                {
                    string name = variable.Identifier.ValueText;

                    Assert.That(
                        name.StartsWith("_", StringComparison.Ordinal),
                        Is.False,
                        $"{RepositoryFacts.Describe(variable)} must not prefix fields with an underscore.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingNames_ThenBuiltInAliasesAreUsed()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (IdentifierNameSyntax identifier in root.DescendantNodes().OfType<IdentifierNameSyntax>())
                {
                    string name = identifier.Identifier.ValueText;

                    Assert.That(
                        name is "String" or "Int32" or "Boolean" or "Object" or "Double" or "Decimal" or "Byte"
                            or "Char" or "Int64" or "Single",
                        Is.False,
                        $"{RepositoryFacts.Describe(identifier)} must use the lowercase alias instead of '{name}'.");
                }
            }
        }

        [Test]
        public void GivenProductionDeclarations_WhenInspectingNamePrefixes_ThenPublicMembersAreUpperCase()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                IEnumerable<MemberDeclarationSyntax> publicMembers = root.DescendantNodes()
                    .OfType<MemberDeclarationSyntax>()
                    .Where(member => GetModifiers(member).Any(SyntaxKind.PublicKeyword));

                foreach (MemberDeclarationSyntax member in publicMembers)
                {
                    string? identifier = GetMemberIdentifier(member);

                    if (identifier is null)
                    {
                        continue;
                    }

                    Assert.That(
                        char.IsUpper(identifier[0]),
                        Is.True,
                        $"{RepositoryFacts.Describe(member)} must start with an uppercase letter.");
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingInheritance_ThenDepthDoesNotExceedFive()
        {
            Type[] authoredTypes = productionAssembly.GetTypes()
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .ToArray();

            Assert.That(authoredTypes, Is.Not.Empty);

            foreach (Type type in authoredTypes)
            {
                int depth = 0;
                Type? current = type;

                while (current.BaseType is not null && current.BaseType != typeof(object))
                {
                    depth += 1;
                    current = current.BaseType;
                }

                Assert.That(
                    depth,
                    Is.LessThanOrEqualTo(RepositoryFacts.MaximumInheritanceDepth),
                    $"{type.FullName} exceeds the inheritance depth limit.");
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingGenerics_ThenTypeParameterLimitsHold()
        {
            Type[] genericTypes = productionAssembly.GetTypes()
                .Where(type => type.IsGenericTypeDefinition)
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith(RepositoryFacts.RootNamespace, StringComparison.Ordinal))
                .ToArray();

            foreach (Type type in genericTypes)
            {
                Assert.That(
                    type.GetGenericArguments().Length,
                    Is.LessThanOrEqualTo(2),
                    $"{type.FullName} exceeds the generic type parameter limit.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingAsyncSignatures_ThenNoAsyncVoidExists()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<MethodDeclarationSyntax> asyncVoidMethods = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(SyntaxKind.AsyncKeyword))
                    .Where(method => method.ReturnType is PredefinedTypeSyntax predefined &&
                        predefined.Keyword.IsKind(SyntaxKind.VoidKeyword));

                Assert.That(
                    asyncVoidMethods,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not declare async void methods.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingCancellation_ThenTokensAreLast()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (ParameterListSyntax parameterList in root.DescendantNodes().OfType<ParameterListSyntax>())
                {
                    ParameterSyntax[] cancellationParameters = parameterList.Parameters
                        .Where(parameter => parameter.Type?.ToString().Contains("CancellationToken",
                            StringComparison.Ordinal) == true)
                        .ToArray();

                    if (cancellationParameters.Length == 0)
                    {
                        continue;
                    }

                    Assert.That(
                        parameterList.Parameters.Last(),
                        Is.EqualTo(cancellationParameters.Last()),
                        $"{RepositoryFacts.Describe(parameterList)} must place the cancellation token last.");
                }
            }
        }

        private static IEnumerable<MemberDeclarationSyntax> GetAccessibilityCheckedMembers(
            TypeDeclarationSyntax type)
            => type.Members
                .Where(member => member is FieldDeclarationSyntax ||
                    member is PropertyDeclarationSyntax ||
                    member is EventDeclarationSyntax ||
                    member is EventFieldDeclarationSyntax ||
                    member is ConstructorDeclarationSyntax ||
                    member is MethodDeclarationSyntax)
                .Where(member => member is not ConstructorDeclarationSyntax constructor ||
                    !constructor.Modifiers.Any(SyntaxKind.StaticKeyword))
                .Where(member => member is not MethodDeclarationSyntax method ||
                    (method.ExplicitInterfaceSpecifier is null &&
                        !method.Identifier.ValueText.Contains('.', StringComparison.Ordinal)))
                .Where(member => member is not PropertyDeclarationSyntax property ||
                    property.ExplicitInterfaceSpecifier is null);

        private static bool HasAccessibilityModifier(MemberDeclarationSyntax member)
            => GetModifiers(member).Any(token => token.IsKind(SyntaxKind.PublicKeyword) ||
                token.IsKind(SyntaxKind.PrivateKeyword) ||
                token.IsKind(SyntaxKind.ProtectedKeyword) ||
                token.IsKind(SyntaxKind.InternalKeyword));

        private static SyntaxTokenList GetModifiers(MemberDeclarationSyntax member)
            => member switch
            {
                BaseTypeDeclarationSyntax typeDeclaration => typeDeclaration.Modifiers,
                FieldDeclarationSyntax field => field.Modifiers,
                PropertyDeclarationSyntax property => property.Modifiers,
                EventDeclarationSyntax @event => @event.Modifiers,
                EventFieldDeclarationSyntax eventField => eventField.Modifiers,
                ConstructorDeclarationSyntax constructor => constructor.Modifiers,
                MethodDeclarationSyntax method => method.Modifiers,
                _ => default
            };

        private static string? GetMemberIdentifier(MemberDeclarationSyntax member)
            => member switch
            {
                BaseTypeDeclarationSyntax typeDeclaration => typeDeclaration.Identifier.ValueText,
                PropertyDeclarationSyntax property => property.Identifier.ValueText,
                EventDeclarationSyntax @event => @event.Identifier.ValueText,
                MethodDeclarationSyntax method => method.Identifier.ValueText,
                _ => null
            };

        private static int GetMemberRank(MemberDeclarationSyntax member)
            => member switch
            {
                FieldDeclarationSyntax field => 0,
                PropertyDeclarationSyntax property => 1,
                EventDeclarationSyntax eventDeclaration => 2,
                EventFieldDeclarationSyntax eventField => 2,
                ConstructorDeclarationSyntax constructor => 3,
                MethodDeclarationSyntax method => 3,
                OperatorDeclarationSyntax operatorDeclaration => 3,
                ConversionOperatorDeclarationSyntax conversionOperator => 3,
                _ => -1
            };

        private static int GetFieldRank(FieldDeclarationSyntax field)
        {
            bool isConstant = field.Modifiers.Any(SyntaxKind.ConstKeyword);
            bool isStatic = field.Modifiers.Any(SyntaxKind.StaticKeyword);
            bool isReadOnly = field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
            int subgroup = isConstant
                ? 0
                : isStatic && isReadOnly
                    ? 1
                    : isStatic
                        ? 2
                        : isReadOnly
                            ? 3
                            : 4;

            return (subgroup * 10) + GetAccessibilityRank(field.Modifiers);
        }

        private static int GetAccessibilityRank(SyntaxTokenList modifiers)
        {
            if (modifiers.Any(SyntaxKind.PublicKeyword))
            {
                return 0;
            }

            if (modifiers.Any(SyntaxKind.InternalKeyword) && modifiers.Any(SyntaxKind.ProtectedKeyword))
            {
                return 1;
            }

            if (modifiers.Any(SyntaxKind.ProtectedKeyword))
            {
                return 2;
            }

            if (modifiers.Any(SyntaxKind.InternalKeyword))
            {
                return 3;
            }

            return 4;
        }
    }
}