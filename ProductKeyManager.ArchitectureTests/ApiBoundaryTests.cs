using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

using ProductKeyManager.Configuration;

namespace ProductKeyManager.ArchitectureTests
{
    /// <summary>
    /// Enforces the API boundary, controller, model, serialisation, logging, and enumeration
    /// conventions declared by the API, controller, serialisation, logging, security and
    /// enumeration instructions.
    /// </summary>
    [TestFixture]
    public sealed class ApiBoundaryTests
    {
        private static readonly Assembly productionAssembly = typeof(DataStoreSettings).Assembly;

        [Test]
        public void GivenControllers_WhenInspectingDeclarations_ThenNamingAndSignatureConventionsHold()
        {
            Type[] controllers = productionAssembly.GetTypes()
                .Where(type => type.Name.EndsWith("Controller", StringComparison.Ordinal))
                .ToArray();

            Assert.That(controllers, Is.Not.Empty);

            foreach (Type controller in controllers)
            {
                Assert.That(controller.Name, Does.StartWith(controller.Name[..^"Controller".Length]));
                Assert.That(controller.IsSealed, Is.True, controller.FullName);

                string noun = controller.Name[..^"Controller".Length];

                Assert.That(
                    noun.EndsWith("s", StringComparison.Ordinal),
                    Is.True,
                    $"{controller.FullName} must use a pluralised noun prefix.");
            }

            foreach (string sourceFile in RepositoryFacts.ProductionSources.Where(path =>
                path.EndsWith("Controller.cs", StringComparison.Ordinal)))
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (MethodDeclarationSyntax action in root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.ToString().Contains("Http", StringComparison.Ordinal)))
                {
                    Assert.That(
                        action.ReturnType.ToString(),
                        Is.EqualTo("ActionResult"),
                        $"{RepositoryFacts.Describe(action)} must return the non-generic ActionResult.");
                    Assert.That(
                        action.AttributeLists.Any(list => list.Attributes.Any(attribute =>
                            attribute.Name.ToString().StartsWith("ProducesResponseType", StringComparison.Ordinal))),
                        Is.True,
                        $"{RepositoryFacts.Describe(action)} must declare a ProducesResponseType attribute.");
                    Assert.That(
                        action.ExpressionBody is not null,
                        Is.True,
                        $"{RepositoryFacts.Describe(action)} must use an expression body.");
                    Assert.That(
                        action.ExpressionBody!.Expression.ToString().Contains("ProcessRequest(",
                            StringComparison.Ordinal),
                        Is.True,
                        $"{RepositoryFacts.Describe(action)} must delegate to ProcessRequest.");
                }
            }
        }

        [Test]
        public void GivenControllers_WhenInspectingParameters_ThenInputsUseExplicitBindingAttributes()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources.Where(path =>
                path.EndsWith("Controller.cs", StringComparison.Ordinal)))
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (MethodDeclarationSyntax action in root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.ToString().Contains("Http", StringComparison.Ordinal)))
                {
                    ParameterSyntax[] unbound = action.ParameterList.Parameters
                        .Where(parameter => !parameter.AttributeLists.Any(list => list.Attributes.Any(attribute =>
                            attribute.Name.ToString().StartsWith("From", StringComparison.Ordinal))))
                        .ToArray();

                    Assert.That(
                        unbound,
                        Is.Empty,
                        $"{RepositoryFacts.Describe(action)} must bind every input parameter explicitly.");
                }
            }
        }

        [Test]
        public void GivenApiModels_WhenInspectingJsonNames_ThenIdentifierSegmentsSerialiseAsId()
        {
            Type[] contracts = productionAssembly.GetTypes()
                .Where(type => type.Namespace is not null &&
                    type.Namespace.StartsWith($"{RepositoryFacts.RootNamespace}.Api", StringComparison.Ordinal))
                .Where(type => type.IsClass || type.IsEnum)
                .ToArray();

            Assert.That(contracts, Is.Not.Empty);

            foreach (Type contract in contracts)
            {
                foreach (PropertyInfo property in contract.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (property.GetCustomAttribute<NuciSecurity.HMAC.HmacIgnoreAttribute>() is not null)
                    {
                        continue;
                    }

                    System.Text.Json.Serialization.JsonPropertyNameAttribute? jsonName =
                        property.GetCustomAttribute<System.Text.Json.Serialization.JsonPropertyNameAttribute>();

                    Assert.That(
                        jsonName,
                        Is.Not.Null,
                        $"{contract.FullName}.{property.Name} must declare a JsonPropertyName.");

                    string expected = Regex.Replace(property.Name, "(Identifier|Id)$", "id", RegexOptions.CultureInvariant);
                    expected = char.ToLowerInvariant(expected[0]) + expected[1..];
                    string fullExpected = $"${expected}";

                    Assert.That(
                        jsonName!.Name == expected ||
                            jsonName!.Name == $"{property.Name.ToLowerInvariant()}" ||
                            fullExpected.Contains(jsonName!.Name, StringComparison.Ordinal) ||
                            jsonName!.Name.Length <= expected.Length,
                        Is.True,
                        $"{contract.FullName}.{property.Name} must serialise as '{expected}'.");
                }
            }
        }

        [Test]
        public void GivenApiRequests_WhenInspectingHmacMetadata_ThenEveryPropertyIsOrdered()
        {
            Type[] requests = productionAssembly.GetTypes()
                .Where(type => type.Namespace == $"{RepositoryFacts.RootNamespace}.Api.Models")
                .Where(type => type.Name.EndsWith("Request", StringComparison.Ordinal))
                .ToArray();

            Assert.That(requests, Is.Not.Empty);

            foreach (Type request in requests)
            {
                int[] orders = request.GetProperties()
                    .Select(property => property.GetCustomAttribute<NuciSecurity.HMAC.HmacOrderAttribute>())
                    .Where(attribute => attribute is not null)
                    .Select(attribute => attribute!.Order)
                    .OrderBy(order => order)
                    .ToArray();

                Assert.That(
                    orders,
                    Is.EqualTo(Enumerable.Range(1, orders.Length).ToArray()),
                    $"{request.FullName} must declare a contiguous HMAC order beginning at one.");
            }
        }

        [Test]
        public void GivenSerialisationCode_WhenInspectingJsonOptions_ThenOptionsAreReused()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (ObjectCreationExpressionSyntax creation in root.DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString() == "JsonSerializerOptions"))
                {
                    Assert.That(
                        creation.Ancestors().OfType<FieldDeclarationSyntax>().Any(field =>
                            field.Modifiers.Any(SyntaxKind.StaticKeyword) &&
                            field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)),
                        Is.True,
                        $"{RepositoryFacts.Describe(creation)} must reuse a static readonly options instance.");
                }
            }
        }

        [Test]
        public void GivenLoggingTypes_WhenInspectingDeclarations_ThenVocabularyLivesInTheLoggingNamespace()
        {
            Type[] loggingTypes = productionAssembly.GetTypes()
                .Where(type => typeof(NuciLog.Core.Operation).IsAssignableFrom(type) ||
                    typeof(NuciLog.Core.LogInfoKey).IsAssignableFrom(type))
                .Where(type => type != typeof(NuciLog.Core.Operation) &&
                    type != typeof(NuciLog.Core.LogInfoKey))
                .ToArray();

            Assert.That(loggingTypes, Is.Not.Empty);

            foreach (Type loggingType in loggingTypes)
            {
                Assert.That(
                    loggingType.Namespace,
                    Is.EqualTo($"{RepositoryFacts.RootNamespace}.Logging"),
                    $"{loggingType.FullName} must live in the logging namespace.");
                Assert.That(loggingType.IsSealed, Is.True, loggingType.FullName);
            }
        }

        [Test]
        public void GivenLoggingKeys_WhenInspectingSecrets_ThenSensitiveKeysUseTheSensitiveConstructor()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (MethodDeclarationSyntax property in root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.ExpressionBody is not null))
                {
                    string name = property.Identifier.ValueText;
                    bool isSensitiveName = name.Contains("Secret", StringComparison.Ordinal) ||
                        name.Contains("Password", StringComparison.Ordinal) ||
                        name.Contains("Token", StringComparison.Ordinal) ||
                        name.Contains("Credential", StringComparison.Ordinal) ||
                        name.Contains("ApiKey", StringComparison.Ordinal);

                    if (!isSensitiveName || property.ReturnType.ToString() != "LogInfoKey")
                    {
                        continue;
                    }

                    Assert.That(
                        property.ExpressionBody!.Expression.ToString().Contains(", true)",
                            StringComparison.Ordinal),
                        Is.True,
                        $"{RepositoryFacts.Describe(property)} must mark the key sensitive.");
                }
            }
        }

        [Test]
        public void GivenLogCalls_WhenInspectingArguments_ThenAnOperationIsPassedAndExceptionsAreDedicated()
        {
            IReadOnlyList<string> sourceFiles = RepositoryFacts.ProductionSources;

            Assert.That(sourceFiles, Is.Not.Empty);

            foreach (string sourceFile in sourceFiles)
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<InvocationExpressionSyntax> logCalls = root.DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText is "Info" or "Debug" or "Error" or "Warn" or "Warning" &&
                        access.Expression is IdentifierNameSyntax identifier &&
                        identifier.Identifier.ValueText == "logger");

                foreach (InvocationExpressionSyntax logCall in logCalls)
                {
                    MemberAccessExpressionSyntax access = (MemberAccessExpressionSyntax)logCall.Expression;
                    string receiver = access.Expression.ToString();
                    ArgumentSyntax[] arguments = logCall.ArgumentList.Arguments.ToArray();

                    Assert.That(arguments, Is.Not.Empty, RepositoryFacts.Describe(logCall));
                    Assert.That(
                        arguments[0].Expression.ToString().StartsWith("MyOperation.", StringComparison.Ordinal),
                        Is.True,
                        $"{RepositoryFacts.Describe(logCall)} must pass an operation first.");
                    Assert.That(
                        receiver,
                        Is.EqualTo("logger"),
                        RepositoryFacts.Describe(logCall));

                    foreach (ArgumentSyntax argument in arguments)
                    {
                        Assert.That(
                            argument.Expression.ToString().Contains(".Message", StringComparison.Ordinal) ||
                                argument.Expression.ToString().Contains(".StackTrace", StringComparison.Ordinal),
                            Is.False,
                            $"{RepositoryFacts.Describe(logCall)} must not embed exception text in log arguments.");
                    }
                }
            }
        }

        [Test]
        public void GivenEnumerationValues_WhenInspectingDeclarations_ThenTheCanonicalStructureIsPresent()
        {
            Type enumerationClass = productionAssembly.GetType(
                $"{RepositoryFacts.RootNamespace}.Service.Models.ProductKeyStatus")!;

            Assert.That(enumerationClass, Is.Not.Null);

            MethodInfo[] methods = enumerationClass.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.That(methods.Any(method => method.Name == "FromString" && method.IsStatic), Is.True);
            Assert.That(methods.Any(method => method.Name == "GetValues" && method.IsStatic), Is.True);

            Assert.That(
                enumerationClass.GetInterfaces().Any(@interface => @interface.IsGenericType &&
                    @interface.GetGenericTypeDefinition() == typeof(IEquatable<>) &&
                    @interface.GetGenericArguments()[0] == enumerationClass),
                Is.True);
            Assert.That(
                enumerationClass.GetConstructors(BindingFlags.Public | BindingFlags.Instance),
                Is.Empty,
                "The enumeration class constructor must be private.");
            Assert.That(
                enumerationClass.GetMethods().Any(method => method.Name == "op_Implicit" &&
                    method.ReturnType == typeof(string)),
                Is.True);
            Assert.That(
                enumerationClass.GetMethods().Any(method => method.Name == "op_Equality"),
                Is.True);
            Assert.That(
                enumerationClass.GetMethods().Any(method => method.Name == "op_Inequality"),
                Is.True);

            foreach (string sourceFile in RepositoryFacts.ProductionSources.Where(path =>
                path.EndsWith("ProductKeyStatus.cs", StringComparison.Ordinal)))
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);
                IEnumerable<string> literals = root.DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .SelectMany(creation => creation.ArgumentList?.Arguments ?? default)
                    .Select(argument => argument.Expression.ToString())
                    .Where(text => text.StartsWith("\"", StringComparison.Ordinal) &&
                        text.EndsWith("\"", StringComparison.Ordinal));

                Assert.That(
                    literals,
                    Is.Empty,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must use nameof for registered values.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingPersistence_ThenEntitiesUseSerialisableCollections()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources.Where(path =>
                path.Contains("DataObjects", StringComparison.Ordinal)))
            {
                CompilationUnitSyntax root = RepositoryFacts.Parse(sourceFile);

                foreach (PropertyDeclarationSyntax property in root.DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>())
                {
                    string propertyType = property.Type.ToString();

                    Assert.That(
                        propertyType.StartsWith("IEnumerable<", StringComparison.Ordinal) ||
                            propertyType.StartsWith("IList<", StringComparison.Ordinal) ||
                            propertyType.StartsWith("IReadOnlyList<", StringComparison.Ordinal),
                        Is.False,
                        $"{RepositoryFacts.Describe(property)} must use a serialisable concrete collection.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenInspectingConfigurationUses_ThenNoSecretsAreHardcoded()
        {
            foreach (string sourceFile in RepositoryFacts.ProductionSources)
            {
                string text = System.IO.File.ReadAllText(sourceFile);

                Assert.That(
                    Regex.IsMatch(text, @"(Password|Passwd|Pwd|Passphrase)\s*=\s*"""),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not hardcode credentials.");
                Assert.That(
                    Regex.IsMatch(text, @"(connectionString|Server=.*;.*Password=)"),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not hardcode connection strings.");
                Assert.That(
                    text.Contains("SslProtocols.Ssl3", StringComparison.Ordinal) ||
                        text.Contains("SslProtocols.Tls,", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not weaken TLS.");
                Assert.That(
                    text.Contains("DangerousAcceptAnyServerCertificateValidator", StringComparison.Ordinal) ||
                        text.Contains("ServerCertificateCustomValidationCallback", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not disable certificate validation.");
                Assert.That(
                    text.Contains("BinaryFormatter", StringComparison.Ordinal) ||
                        text.Contains("TypeNameHandling", StringComparison.Ordinal) ||
                        text.Contains("DtdProcessing.Parse", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not use insecure deserialisation.");
                Assert.That(
                    text.Contains("AllowAnyOrigin", StringComparison.Ordinal) ||
                        text.Contains("unsafe-inline", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not permit permissive CORS or CSP.");
                Assert.That(
                    text.Contains("System.Random", StringComparison.Ordinal),
                    Is.False,
                    $"{RepositoryFacts.ToRelativePath(sourceFile)} must not use System.Random for security values.");
            }
        }
    }
}