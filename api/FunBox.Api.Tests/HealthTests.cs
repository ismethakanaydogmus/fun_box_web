using System.Net;
using System.Net.Http.Json;

namespace FunBox.Api.Tests;

[Collection("api")]
public class HealthTests(ApiFactory api)
{
    [Fact]
    public async Task Health_ReturnsOk_WhenDbReachable()
    {
        var res = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("ok", body!["status"]);
    }

    [Fact]
    public async Task Health_AnswersHead_ForUptimeMonitors()
    {
        var res = await api.CreateClient().SendAsync(new HttpRequestMessage(HttpMethod.Head, "/health"));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}
