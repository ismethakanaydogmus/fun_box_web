namespace FunBox.Api.Tests;

[Collection("api")]
public class CorsTests(ApiFactory api)
{
    private async Task<HttpResponseMessage> Preflight(string origin, string path)
    {
        var req = new HttpRequestMessage(HttpMethod.Options, path);
        req.Headers.Add("Origin", origin);
        req.Headers.Add("Access-Control-Request-Method", "POST");
        req.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");
        return await api.NewClient().SendAsync(req);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/hubs/game/negotiate")]
    public async Task Preflight_AllowedOrigin_GetsCorsHeadersWithCredentials(string path)
    {
        var res = await Preflight(ApiFactory.WebOrigin, path);

        Assert.Equal(ApiFactory.WebOrigin, res.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", res.Headers.GetValues("Access-Control-Allow-Credentials").Single());
    }

    [Fact]
    public async Task Preflight_OtherOrigin_GetsNoCorsHeaders()
    {
        var res = await Preflight("https://evil.example", "/api/auth/login");
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
