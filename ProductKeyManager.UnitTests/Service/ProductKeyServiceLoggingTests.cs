using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using NSubstitute;

using NuciDAL.Repositories;

using NuciLog.Core;

using NUnit.Framework;

using ProductKeyManager.Api.Models;
using ProductKeyManager.Configuration;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Logging;
using ProductKeyManager.Service;

namespace ProductKeyManager.UnitTests.Service
{
    [TestFixture]
    public sealed class ProductKeyServiceLoggingTests
    {
        private static readonly string DateTimeFormat = "yyyy.MM.ddTHH:mm:ss.ffffzzz";
        private static readonly string TestAddedDateTime = new DateTime(2012, 9, 5, 0, 0, 0, DateTimeKind.Utc).ToString(DateTimeFormat);

        private IFileRepository<ProductKeyDataObject>? repositoryField;
        private ILogger? loggerField;
        private ProductKeyService? serviceField;

        private IFileRepository<ProductKeyDataObject> Repository
        {
            get
            {
                ArgumentNullException.ThrowIfNull(repositoryField);

                return repositoryField;
            }
        }

        private ILogger Logger
        {
            get
            {
                ArgumentNullException.ThrowIfNull(loggerField);

                return loggerField;
            }
        }

        private ProductKeyService Service
        {
            get
            {
                ArgumentNullException.ThrowIfNull(serviceField);

                return serviceField;
            }
        }

        [SetUp]
        public void SetUp()
        {
            repositoryField = Substitute.For<IFileRepository<ProductKeyDataObject>>();
            loggerField = Substitute.For<ILogger>();
            SecuritySettings securitySettings = new() { SharedSecretKey = "nucilandia-test-secret-key" };
            serviceField = new ProductKeyService(repositoryField, securitySettings, loggerField);
        }

        [Test]
        public void GivenMatchingEntity_WhenGetProductKeyIsCalled_ThenLogsStartedAndSuccess()
        {
            Repository.GetAll().Returns([CreateTestEntity()]);
            GetProductKeyRequest request = new() { Count = 1 };

            Service.GetProductKey(request);

            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Started), Is.EqualTo(1));
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Success), Is.EqualTo(1));
        }

        [Test]
        public void GivenNoMatchingEntity_WhenGetProductKeyIsCalled_ThenLogsFailureWithException()
        {
            Repository.GetAll().Returns([]);
            GetProductKeyRequest request = new() { Count = 1 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Failure), Is.EqualTo(1));
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Started), Is.EqualTo(1));
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Success), Is.EqualTo(0));
            Assert.That(CaptureFailureException(), Is.EqualTo("No key found for the given filters."));
        }

        [Test]
        public void GivenValidRequest_WhenAddProductKeyIsCalled_ThenLogsStartedInfoAndSuccessDebug()
        {
            AddProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", StoreName = "NucilandiaSteam", ProductName = "DarkSouls" };

            Service.AddProductKey(request);

            Assert.That(CountCalls("Info", "AddProductKey", OperationStatus.Started), Is.EqualTo(1));
            Assert.That(CountCalls("Debug", "AddProductKey", OperationStatus.Success), Is.EqualTo(1));
            Assert.That(CountCalls("Info", "AddProductKey", OperationStatus.Success), Is.EqualTo(0));
        }

        [Test]
        public void GivenValidRequest_WhenUpdateProductKeyIsCalled_ThenLogsStartedInfoAndSuccessDebug()
        {
            Repository.Get(Arg.Any<string>()).Returns(CreateTestEntity());
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };

            Service.UpdateProductKey(request);

            Assert.That(CountCalls("Info", "UpdateProductKey", OperationStatus.Started), Is.EqualTo(1));
            Assert.That(CountCalls("Debug", "UpdateProductKey", OperationStatus.Success), Is.EqualTo(1));
        }

        [Test]
        public void GivenFullyPopulatedGetRequest_WhenGetProductKeyIsCalled_ThenLogInfosCarryEveryField()
        {
            Repository.GetAll().Returns([CreateTestEntity()]);
            GetProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Status = "Vacant",
                Count = 4
            };

            Service.GetProductKey(request);
            List<LogInfo> logInfos = CaptureLogInfos("Info", OperationStatus.Started);

            Assert.That(
                logInfos.Select(logInfo => logInfo.Key.Name),
                Is.EqualTo(new List<string> { "StoreName", "ProductName", "Key", "Owner", "Status", "Count" }));
            Assert.That(
                logInfos.Select(logInfo => logInfo.Value?.ToString()),
                Is.EqualTo(new List<string?> { "NucilandiaSteam", "DarkSouls", "DARK-SOUL-S613-MNOP", "solaire_of_astora", "Vacant", "4" }));
        }

        [Test]
        public void GivenFullyPopulatedAddRequest_WhenAddProductKeyIsCalled_ThenLogInfosCarryEveryField()
        {
            AddProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Comment = "A gift from Astora.",
                Status = "Vacant"
            };

            Service.AddProductKey(request);
            List<LogInfo> logInfos = CaptureLogInfos("Info", OperationStatus.Started);

            Assert.That(
                logInfos.Select(logInfo => logInfo.Key.Name),
                Is.EqualTo(new List<string> { "StoreName", "ProductName", "Key", "Owner", "Status", "Comment" }));
            Assert.That(
                logInfos.Select(logInfo => logInfo.Value?.ToString()),
                Is.EqualTo(new List<string?> { "NucilandiaSteam", "DarkSouls", "DARK-SOUL-S613-MNOP", "solaire_of_astora", "Vacant", "A gift from Astora." }));
        }

        [Test]
        public void GivenFullyPopulatedUpdateRequest_WhenUpdateProductKeyIsCalled_ThenLogInfosCarryEveryField()
        {
            Repository.Get(Arg.Any<string>()).Returns(CreateTestEntity());
            UpdateProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Comment = "Updated by Solaire.",
                Status = "Used"
            };

            Service.UpdateProductKey(request);
            List<LogInfo> logInfos = CaptureLogInfos("Info", OperationStatus.Started);

            Assert.That(
                logInfos.Select(logInfo => logInfo.Key.Name),
                Is.EqualTo(new List<string> { "StoreName", "ProductName", "Key", "Owner", "Status", "Comment" }));
        }

        [Test]
        public void GivenNullFieldsInGetRequest_WhenGetProductKeyIsCalled_ThenLogInfosCarryNullValues()
        {
            Repository.GetAll().Returns([CreateTestEntity()]);
            GetProductKeyRequest request = new() { Count = 1 };

            Service.GetProductKey(request);
            List<LogInfo> logInfos = CaptureLogInfos("Info", OperationStatus.Started);

            Assert.That(logInfos, Has.Count.EqualTo(6));
            Assert.That(logInfos.All(logInfo => logInfo.Key.Name == "Count" || logInfo.Value == null), Is.True);
            Assert.That(
                logInfos.First(logInfo => logInfo.Key.Name == "Count").Value.ToString(),
                Is.EqualTo("1"));
        }

        [Test]
        public void GivenKeyLogInfo_WhenGetProductKeyIsCalled_ThenKeyIsMarkedSensitive()
        {
            Repository.GetAll().Returns([CreateTestEntity()]);
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Count = 1 };

            Service.GetProductKey(request);
            List<LogInfo> logInfos = CaptureLogInfos("Info", OperationStatus.Started);

            Assert.That(logInfos.First(logInfo => logInfo.Key.Name == "Key").Key.IsSensitive, Is.True);
            Assert.That(
                logInfos.Where(logInfo => logInfo.Key.Name != "Key").All(logInfo => logInfo.Key.IsSensitive == false),
                Is.True);
        }

        [Test]
        public void GivenRepositoryThrows_WhenGetProductKeyIsCalled_ThenNoSuccessIsLogged()
        {
            Repository.When(repository => repository.GetAll())
                .Throw(new InvalidOperationException("store unavailable"));
            GetProductKeyRequest request = new() { Count = 1 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Started), Is.EqualTo(1));
            Assert.That(CountCalls("Info", "GetProductKey", OperationStatus.Success), Is.EqualTo(0));
        }

        private int CountCalls(string methodName, string operationName, OperationStatus status)
        {
            int count = 0;

            foreach (NSubstitute.Core.Call call in Logger.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name != methodName)
                {
                    continue;
                }

                object?[] arguments = call.GetArguments();

                if (arguments.Length > 1 &&
                    arguments[0] is Operation operation &&
                    operation.Name == operationName &&
                    arguments[1] is OperationStatus callStatus &&
                    callStatus.Name == status.Name)
                {
                    count += 1;
                }
            }

            return count;
        }

        private string? CaptureFailureException()
        {
            foreach (NSubstitute.Core.Call call in Logger.ReceivedCalls())
            {
                object?[] arguments = call.GetArguments();

                foreach (object? argument in arguments)
                {
                    if (argument is InvalidOperationException exception)
                    {
                        return exception.Message;
                    }
                }
            }

            return null;
        }

        private List<LogInfo> CaptureLogInfos(string methodName, OperationStatus status)
        {
            List<LogInfo> capturedLogInfos = [];

            foreach (NSubstitute.Core.Call call in Logger.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name != methodName)
                {
                    continue;
                }

                object?[] arguments = call.GetArguments();
                OperationStatus? callStatus = null;

                if (arguments.Length > 1 && arguments[1] is OperationStatus argumentStatus)
                {
                    callStatus = argumentStatus;
                }

                if (callStatus == null || callStatus.Name != status.Name)
                {
                    continue;
                }

                foreach (object? argument in arguments)
                {
                    if (argument is IEnumerable<LogInfo> logInfos)
                    {
                        capturedLogInfos.AddRange(logInfos);
                    }
                }
            }

            Assert.That(capturedLogInfos, Is.Not.Empty);

            return capturedLogInfos;
        }

        private static ProductKeyDataObject CreateTestEntity() => new()
        {
            Id = "DARK-SOUL-S613-MNOP",
            StoreName = "NucilandiaSteam",
            ProductName = "DarkSouls",
            Key = "DARK-SOUL-S613-MNOP",
            Owner = "solaire_of_astora",
            ConfirmationCode = null,
            Comment = "A gift from Astora.",
            Status = "Vacant",
            AddedDateTime = TestAddedDateTime,
            UpdatedDateTime = TestAddedDateTime
        };
    }
}
