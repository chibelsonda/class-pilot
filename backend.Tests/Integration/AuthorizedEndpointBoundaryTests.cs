using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AuthorizedEndpointBoundaryTests
{
    [Fact]
    public async Task Every_protected_api_endpoint_requires_authentication()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var endpoints = factory.Services
            .GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.TrimStart('/').StartsWith("api/v1/", StringComparison.Ordinal) == true)
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .SelectMany(endpoint =>
            {
                var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                    ?? [HttpMethod.Get.Method];
                return methods.Select(method => new
                {
                    Endpoint = endpoint,
                    Method = method,
                    Path = BuildPath(endpoint.RoutePattern)
                });
            })
            .ToArray();

        Assert.NotEmpty(endpoints);

        foreach (var endpoint in endpoints)
        {
            using var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), endpoint.Path);
            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
            Assert.Contains(
                "AUTHENTICATION_REQUIRED",
                body,
                StringComparison.Ordinal);
        }
    }

    private static string BuildPath(RoutePattern pattern)
    {
        var segments = pattern.PathSegments.Select(segment => string.Concat(
            segment.Parts.Select(part => part switch
            {
                RoutePatternLiteralPart literal => literal.Content,
                RoutePatternParameterPart parameter => ValueFor(parameter),
                _ => string.Empty
            })));

        return "/" + string.Join("/", segments);
    }

    private static string ValueFor(RoutePatternParameterPart parameter)
    {
        var hasGuidConstraint = parameter.ParameterPolicies?.Any(policy =>
            policy.Content?.Equals("guid", StringComparison.OrdinalIgnoreCase) == true) == true;

        return hasGuidConstraint
            ? Guid.Empty.ToString()
            : "test-value";
    }
}
