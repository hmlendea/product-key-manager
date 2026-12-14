using System;
using System.Globalization;
using System.Linq;
using System.Security.Authentication;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using NuciAPI.Middleware;
using NuciAPI.Responses;

using NUnit.Framework;

using ProductKeyManager.Api.Controllers;
using ProductKeyManager.Api.Models;
using ProductKeyManager.Configuration;
using ProductKeyManager.Service;

namespace ProductKeyManager.UnitTests.Api.Controllers
{
    [TestFixture]
    public sealed class ProductKeysControllerTests
    {
        private static readonly string TestSharedSecretKey = "nucilandia-test-secret-key";

        private IProductKeyService? serviceField;
        private ProductKeysController? controllerField;

        private IProductKeyService Service
        {
            get
            {
                ArgumentNullException.ThrowIfNull(serviceField);

                return serviceField;
            }
        }

        private ProductKeysController Controller
        {
            get
            {
                ArgumentNullException.ThrowIfNull(controllerField);

                return controllerField;
            }
        }

        [SetUp]
        public void SetUp()
        {
            serviceField = Substitute.For<IProductKeyService>();
            SecuritySettings securitySettings = new() { SharedSecretKey = TestSharedSecretKey };
            controllerField = new ProductKeysController(serviceField, securitySettings);
        }

        [Test]
        public void GivenAuthorisedRequest_WhenGetProductKeyIsCalled_ThenReturnsOkWithServiceResponse()
        {
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Count = 1 };
            GetProductKeyResponse serviceResponse = new(new ProductKeyObject { Key = "DARK-SOUL-S613-MNOP" });
            Service.GetProductKey(request).Returns(serviceResponse);
            AttachAuthorisedContext();

            ActionResult result = Controller.GetProductKey(request);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            OkObjectResult? okResult = result as OkObjectResult;
            ArgumentNullException.ThrowIfNull(okResult);

            Assert.That(okResult.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(okResult.Value, Is.SameAs(serviceResponse));
            Service.Received(1).GetProductKey(request);
        }

        [Test]
        public void GivenAuthorisedRequest_WhenAddProductKeyIsCalled_ThenReturnsOkAndDelegates()
        {
            AddProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", StoreName = "NucilandiaSteam" };
            AttachAuthorisedContext();

            ActionResult result = Controller.AddProductKey(request);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            OkObjectResult? okResult = result as OkObjectResult;
            ArgumentNullException.ThrowIfNull(okResult);

            Assert.That(okResult.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(okResult.Value, Is.TypeOf<NuciApiSuccessResponse>());
            Service.Received(1).AddProductKey(request);
        }

        [Test]
        public void GivenAuthorisedRequest_WhenUpdateProductKeyIsCalled_ThenReturnsOkAndDelegates()
        {
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };
            AttachAuthorisedContext();

            ActionResult result = Controller.UpdateProductKey(request);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            OkObjectResult? okResult = result as OkObjectResult;
            ArgumentNullException.ThrowIfNull(okResult);

            Assert.That(okResult.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(okResult.Value, Is.TypeOf<NuciApiSuccessResponse>());
            Service.Received(1).UpdateProductKey(request);
        }

        [Test]
        public void GivenNullRequest_WhenGetProductKeyIsCalled_ThenReturnsBadRequestWithoutDelegating()
        {
            ActionResult result = Controller.GetProductKey(null!);
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            BadRequestObjectResult? badRequestResult = result as BadRequestObjectResult;
            ArgumentNullException.ThrowIfNull(badRequestResult);

            Assert.That(badRequestResult.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That(badRequestResult.Value, Is.TypeOf<NuciApiErrorResponse>());
            Service.DidNotReceive().GetProductKey(Arg.Any<GetProductKeyRequest>());
        }

        [Test]
        public void GivenNullRequest_WhenAddProductKeyIsCalled_ThenReturnsBadRequestWithoutDelegating()
        {
            ActionResult result = Controller.AddProductKey(null!);
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            BadRequestObjectResult? badRequestResult = result as BadRequestObjectResult;
            ArgumentNullException.ThrowIfNull(badRequestResult);

            Assert.That(badRequestResult.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That(badRequestResult.Value, Is.TypeOf<NuciApiErrorResponse>());
            Service.DidNotReceive().AddProductKey(Arg.Any<AddProductKeyRequest>());
        }

        [Test]
        public void GivenNullRequest_WhenUpdateProductKeyIsCalled_ThenReturnsBadRequestWithoutDelegating()
        {
            ActionResult result = Controller.UpdateProductKey(null!);
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            BadRequestObjectResult? badRequestResult = result as BadRequestObjectResult;
            ArgumentNullException.ThrowIfNull(badRequestResult);

            Assert.That(badRequestResult.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Service.DidNotReceive().UpdateProductKey(Arg.Any<UpdateProductKeyRequest>());
        }

        [Test]
        public void GivenWrongApiKey_WhenGetProductKeyIsCalled_ThenThrowsAuthenticationException()
        {
            AttachContextWithApiKey("wrong-secret-key");
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };

            Assert.That(
                () => Controller.GetProductKey(request),
                Throws.TypeOf<AuthenticationException>());
            Service.DidNotReceive().GetProductKey(Arg.Any<GetProductKeyRequest>());
        }

        [Test]
        public void GivenWrongApiKey_WhenAddProductKeyIsCalled_ThenThrowsAuthenticationException()
        {
            AttachContextWithApiKey("wrong-secret-key");
            AddProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };

            Assert.That(
                () => Controller.AddProductKey(request),
                Throws.TypeOf<AuthenticationException>());
            Service.DidNotReceive().AddProductKey(Arg.Any<AddProductKeyRequest>());
        }

        [Test]
        public void GivenNoAuthorisationHeaders_WhenGetProductKeyIsCalled_ThenThrowsAuthenticationException()
        {
            AttachContextWithApiKey(null);
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };

            AuthenticationException? exception = Assert.Throws<AuthenticationException>(() => Controller.GetProductKey(request));

            ArgumentNullException.ThrowIfNull(exception);
            Assert.That(exception.Message, Is.EqualTo("Missing authorisation data."));
            Service.DidNotReceive().GetProductKey(Arg.Any<GetProductKeyRequest>());
        }

        [Test]
        public void GivenServiceThrows_WhenGetProductKeyIsCalled_ThenPropagatesException()
        {
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };
            Service.When(service => service.GetProductKey(request))
                .Throw(new InvalidOperationException("No key found for the given filters."));
            AttachAuthorisedContext();

            Assert.That(
                () => Controller.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenServiceThrows_WhenAddProductKeyIsCalled_ThenPropagatesException()
        {
            AddProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };
            Service.When(service => service.AddProductKey(request))
                .Throw(new InvalidOperationException("boom"));
            AttachAuthorisedContext();

            Assert.That(
                () => Controller.AddProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenServiceThrows_WhenUpdateProductKeyIsCalled_ThenPropagatesException()
        {
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };
            Service.When(service => service.UpdateProductKey(request))
                .Throw(new InvalidOperationException("boom"));
            AttachAuthorisedContext();

            Assert.That(
                () => Controller.UpdateProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAuthorisedRequest_WhenGetProductKeyIsCalled_ThenPassesSameRequestInstance()
        {
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Count = 7 };
            Service.GetProductKey(Arg.Any<GetProductKeyRequest>())
                .Returns(new GetProductKeyResponse(new ProductKeyObject { Key = "DARK-SOUL-S613-MNOP" }));
            AttachAuthorisedContext();

            Controller.GetProductKey(request);

            Service.Received(1).GetProductKey(Arg.Is<GetProductKeyRequest>(candidate => ReferenceEquals(candidate, request)));
        }

        private void AttachAuthorisedContext() => AttachContextWithApiKey(TestSharedSecretKey);

        private void AttachContextWithApiKey(string? apiKey)
        {
            DefaultHttpContext httpContext = new();

            if (apiKey != null)
            {
                httpContext.Request.Headers.Authorization = $"Bearer {apiKey}";
            }

            httpContext.Request.Headers[NuciApiHeaderNames.ClientId] = "ProductKeyManager.UnitTests";
            httpContext.Request.Headers[NuciApiHeaderNames.RequestId] = Guid.NewGuid().ToString("D").ToUpperInvariant();
            httpContext.Request.Headers[NuciApiHeaderNames.Timestamp] =
                DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            Controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        }
    }
}
