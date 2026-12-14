using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using NuciAPI.Controllers;

using ProductKeyManager.Api.Models;
using ProductKeyManager.Configuration;
using ProductKeyManager.Service;

namespace ProductKeyManager.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public sealed class ProductKeysController(
        IProductKeyService service,
        SecuritySettings securitySettings) : NuciApiController
    {
        private readonly NuciApiAuthorisation authorisation =
            NuciApiAuthorisation.ApiKey(securitySettings.SharedSecretKey);

        [HttpGet]
        [ProducesResponseType(typeof(GetProductKeyResponse), StatusCodes.Status200OK)]
        public ActionResult GetProductKey([FromBody] GetProductKeyRequest request)
            => ProcessRequest(request, () => service.GetProductKey(request), authorisation);

        [HttpPost]
        [ProducesResponseType(typeof(void), StatusCodes.Status200OK)]
        public ActionResult AddProductKey([FromBody] AddProductKeyRequest request)
            => ProcessRequest(request, () => service.AddProductKey(request), authorisation);

        [HttpPut]
        [ProducesResponseType(typeof(void), StatusCodes.Status200OK)]
        public ActionResult UpdateProductKey([FromBody] UpdateProductKeyRequest request)
            => ProcessRequest(request, () => service.UpdateProductKey(request), authorisation);
    }
}
