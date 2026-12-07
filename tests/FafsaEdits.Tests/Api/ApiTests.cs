using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace FafsaEdits.Tests.Api;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string Sample(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name));

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private async Task<JsonNode> PostValidate(string json)
    {
        var response = await _client.PostAsync("/api/v1/applications/validate", Json(json));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }

    [Fact]
    public async Task Sample_valid_application_returns_valid()
    {
        var body = await PostValidate(Sample("valid-application.json"));

        Assert.Equal("Valid", body["status"]!.GetValue<string>());
        Assert.Equal(0, body["summary"]!["failed"]!.GetValue<int>());
        Assert.Equal(7, body["results"]!.AsArray().Count);
    }

    [Fact]
    public async Task Sample_invalid_application_returns_all_seven_violations()
    {
        var body = await PostValidate(Sample("invalid-application.json"));

        Assert.Equal("Invalid", body["status"]!.GetValue<string>());
        var results = body["results"]!.AsArray();
        Assert.Equal(["E001", "E002", "E003", "E004", "E005", "E006", "E007"], results.Select(r => r!["ruleId"]!.GetValue<string>()));
        Assert.All(results, r =>
        {
            Assert.Equal("Failed", r!["outcome"]!.GetValue<string>());
            Assert.Equal("Error", r["severity"]!.GetValue<string>());
            Assert.NotNull(r["message"]);
            Assert.NotNull(r["howToFix"]);
        });
    }

    [Fact]
    public async Task Unparseable_date_returns_400_naming_the_field()
    {
        var json = Sample("valid-application.json").Replace("2003-05-15", "15/05/2003");

        var response = await _client.PostAsync("/api/v1/applications/validate", Json(json));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("dateOfBirth", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Malformed_json_returns_400()
    {
        var response = await _client.PostAsync("/api/v1/applications/validate", Json("{ not json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empty_body_returns_400()
    {
        var response = await _client.PostAsync("/api/v1/applications/validate", Json(""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empty_object_is_validated_not_rejected()
    {
        var body = await PostValidate("{}");

        Assert.Equal("Invalid", body["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task Batch_returns_results_in_input_order()
    {
        var json = $"[{Sample("valid-application.json")},{Sample("invalid-application.json")}]";

        var response = await _client.PostAsync("/api/v1/applications/validate-batch", Json(json));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Equal(2, body["total"]!.GetValue<int>());
        Assert.Equal(1, body["valid"]!.GetValue<int>());
        Assert.Equal(1, body["invalid"]!.GetValue<int>());
        Assert.Equal("Valid", body["results"]![0]!["result"]!["status"]!.GetValue<string>());
        Assert.Equal(1, body["results"]![1]!["index"]!.GetValue<int>());
    }

    [Fact]
    public async Task Empty_batch_returns_400()
    {
        var response = await _client.PostAsync("/api/v1/applications/validate-batch", Json("[]"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rules_endpoint_lists_all_rules_with_severity()
    {
        var body = await _client.GetFromJsonAsync<JsonNode>("/api/v1/rules");

        var rules = body!["rules"]!.AsArray();
        Assert.Equal(7, rules.Count);
        Assert.Equal("2026-27.1", body["ruleSetVersion"]!.GetValue<string>());
        Assert.All(rules, r => Assert.True(r!["enabled"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task Health_endpoint_is_healthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Metrics_count_validations()
    {
        var before = (await _client.GetFromJsonAsync<JsonNode>("/metrics"))!["applicationsValidated"]!.GetValue<long>();

        await PostValidate(Sample("invalid-application.json"));

        var after = await _client.GetFromJsonAsync<JsonNode>("/metrics");
        Assert.True(after!["applicationsValidated"]!.GetValue<long>() >= before + 1);
        Assert.True(after["failuresByRule"]!["E006"]!.GetValue<long>() >= 1);
    }
}
