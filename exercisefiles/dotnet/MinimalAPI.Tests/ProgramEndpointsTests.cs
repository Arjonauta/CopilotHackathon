using IntegrationTests;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace MinimalAPI.Tests;

public class ProgramEndpointsTests : IClassFixture<TestWebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProgramEndpointsTests(TestWebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Root_ReturnsHelloWorld()
    {
        var response = await _client.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal("Hello World!", content);
    }

    [Fact]
    public async Task DaysBetweenDates_ReturnsCorrectDays()
    {
        var response = await _client.GetAsync("/DaysBetweenDates?date1=2024-01-01&date2=2024-01-10");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<DaysBetweenDatesResult>();
        Assert.NotNull(result);
        Assert.Equal(9, result.DaysBetween);
    }

    [Theory]
    [InlineData("12345678Z", "valid")]
    [InlineData("12345678A", "invalid")]
    [InlineData("invalid", "invalid")]
    public async Task ValidateSpanishDni_Works(string dni, string expected)
    {
        var response = await _client.GetAsync($"/validatespanishdni?dni={dni}");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal($"\"{expected}\"", content);
    }

    [Theory]
    [InlineData("red", new int[] { 255, 0, 0, 1 }, "#FF0000")]
    [InlineData("black", new int[] { 255, 255, 255, 1 }, "#000000")]
    [InlineData("notfound", null, null)]
    public async Task ReturnColorCode_Works(string color, int[]? expectedRgba, string? expectedHex)
    {
        var response = await _client.GetAsync($"/returncolorcode?color={color}");
        if (expectedRgba == null || expectedHex == null)
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        else
        {
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<ColorCodeResult>();
            Assert.NotNull(result);
            Assert.Equal(expectedHex, result.hex);
            Assert.Equal(expectedRgba, result.rgba);
        }
    }

    [Fact]
    public async Task TellMeAJoke_ReturnsJoke()
    {
        var response = await _client.GetAsync("/tellmeajoke");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JokeResult>();
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.joke));
    }

    [Fact]
    public async Task ParseUrl_ReturnsParts()
    {
        var url = "https://example.com:8080/path?query=1#fragment";
        var response = await _client.GetAsync($"/parseurl?someurl={WebUtility.UrlEncode(url)}");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ParseUrlResult>();
        Assert.NotNull(result);
        Assert.Equal("https", result.protocol);
        Assert.Equal("example.com", result.host);
        Assert.Equal(8080, result.port);
        Assert.Equal("/path", result.path);
        Assert.Equal("?query=1", result.querystring);
        Assert.Equal("#fragment", result.hash);
        Assert.Equal("example.com", result.parsedHost);
    }

    [Fact]
    public async Task ParseUrl_ReturnsBadRequest_OnInvalid()
    {
        var response = await _client.GetAsync("/parseurl?someurl=not_a_url");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CalculateMemoryConsumption_ReturnsValue()
    {
        var response = await _client.GetAsync("/calculatememoryconsumption");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<MemoryResult>();
        Assert.NotNull(result);
        Assert.True(result.memoryGB >= 0);
    }

    private class DaysBetweenDatesResult
    {
        public double DaysBetween { get; set; }
    }

    private class ColorCodeResult
    {
        public int[] rgba { get; set; }
        public string hex { get; set; }
    }

    private class JokeResult
    {
        public string joke { get; set; }
    }

    private class ParseUrlResult
    {
        public string protocol { get; set; }
        public string host { get; set; }
        public int? port { get; set; }
        public string path { get; set; }
        public string querystring { get; set; }
        public string hash { get; set; }
        public string parsedHost { get; set; }
    }

    private class MemoryResult
    {
        public double memoryGB { get; set; }
    }
}