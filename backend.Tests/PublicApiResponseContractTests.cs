using System.Text.Json;
using System.Text.Json.Serialization;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Features.SchedulingInputs.Responses;

namespace ClassPilot.Api.Tests;

public sealed class PublicApiResponseContractTests
{
    [Fact]
    public void Nullable_success_data_remains_in_the_response_envelope()
    {
        var response = ApiResponse<object?>.Ok(null);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        });

        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("data").ValueKind);
    }

    [Fact]
    public void Nullable_response_fields_are_serialized_as_explicit_nulls()
    {
        var response = new TeachingAssignmentResponse(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Alex Santos",
            Guid.NewGuid(),
            "ENG10",
            "English 10",
            "section",
            Guid.NewGuid(),
            "Grade 10 - A",
            4,
            45,
            null,
            1,
            null,
            null,
            null,
            false);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        });

        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("required_instructional_minutes").ValueKind);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("required_room_type").ValueKind);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("preferred_room_uuid").ValueKind);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("preferred_room_name").ValueKind);
    }

    [Fact]
    public void Response_contracts_do_not_expose_internal_identifier_properties()
    {
        var responseTypes = typeof(Program).Assembly
            .GetTypes()
            .Where(type => type.Namespace?.Contains(".Responses", StringComparison.Ordinal) == true)
            .Where(type => type.IsClass && !type.IsAbstract)
            .ToArray();

        Assert.NotEmpty(responseTypes);

        var violations = responseTypes
            .SelectMany(type => type.GetProperties()
                .Select(property =>
                {
                    var jsonName = property.GetCustomAttributes(typeof(JsonPropertyNameAttribute), false)
                        .OfType<JsonPropertyNameAttribute>()
                        .Select(attribute => attribute.Name)
                        .FirstOrDefault()
                        ?? JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name);

                    return new { Type = type, Property = property, JsonName = jsonName };
                }))
            .Where(item => IsInternalIdentifier(item.Property.Name, item.JsonName))
            .Select(item => $"{item.Type.FullName}.{item.Property.Name} ({item.JsonName})")
            .ToArray();

        Assert.Empty(violations);
    }

    private static bool IsInternalIdentifier(string propertyName, string jsonName) =>
        propertyName.Equals("Id", StringComparison.Ordinal)
        || propertyName.EndsWith("Id", StringComparison.Ordinal)
        || jsonName.Equals("id", StringComparison.Ordinal)
        || jsonName.EndsWith("_id", StringComparison.Ordinal);
}
