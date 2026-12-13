using System.Net;
using System.Text.Json;
using FlashCardSage.Api.Models;
using FlashCardSage.Api.Suggestions.Foundry;
using FlashCardSage.Api.Tests.Fakes;
using FlashCardSage.Api.Translation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlashCardSage.Api.Tests;

public class FoundryTranslatorTests
{
    [Fact]
    public async Task TranslateAsync_AsksTheModelForMexicanSpanish_AndReturnsItsTranslation()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, ChatCompletion.Json(
            """{"translation":"jugo","alternatives":["zumo","jugo de fruta"]}"""));
        using var httpClient = new HttpClient(handler);

        var result = await CreateTranslator(httpClient).TranslateAsync("juice", Language.English, CancellationToken.None);

        Assert.Equal("jugo", result.Text);
        Assert.Equal(["zumo", "jugo de fruta"], result.Alternatives);
        Assert.False(result.IsFallback);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://foundry.example/openai/v1/chat/completions", request.Url);
        using var body = JsonDocument.Parse(request.Body!);
        var root = body.RootElement;
        Assert.Equal("minimal", root.GetProperty("reasoning_effort").GetString());
        Assert.Equal("translation", root.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString());
        var messages = root.GetProperty("messages");
        Assert.Equal(FoundryTranslator.Instructions, messages[0].GetProperty("content").GetString());
        Assert.Contains(PromptText.MexicanSpanish, FoundryTranslator.Instructions, StringComparison.Ordinal);
        Assert.Equal("juice", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task TranslateAsync_TidiesTheOtherMeanings()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, ChatCompletion.Json(
            """{"translation":" silla ","alternatives":["Silla"," asiento ","","asiento","a","b","c","d"]}"""));
        using var httpClient = new HttpClient(handler);

        var result = await CreateTranslator(httpClient).TranslateAsync("chair", Language.English, CancellationToken.None);

        Assert.Equal("silla", result.Text);
        Assert.Equal(["asiento", "a", "b", "c"], result.Alternatives);
    }

    [Theory]
    [InlineData("""{"translation":"","alternatives":[]}""")]
    [InlineData("""{"translation":" ","alternatives":["silla"]}""")]
    public async Task TranslateAsync_Throws_WhenThereIsNoTranslation(string answer)
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, ChatCompletion.Json(answer));
        using var httpClient = new HttpClient(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            CreateTranslator(httpClient).TranslateAsync("chair", Language.English, CancellationToken.None));
    }

    [Fact]
    public async Task TranslateAsync_Throws_WhenTheServiceFails()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.TooManyRequests, """{"error":{"code":"429"}}""");
        using var httpClient = new HttpClient(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            CreateTranslator(httpClient).TranslateAsync("chair", Language.English, CancellationToken.None));
    }

    [Fact]
    public async Task TranslateAsync_OnlyTranslatesEnglish()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, ChatCompletion.Json("""{"translation":"chair","alternatives":[]}"""));
        using var httpClient = new HttpClient(handler);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            CreateTranslator(httpClient).TranslateAsync("silla", Language.Spanish, CancellationToken.None));

        Assert.Empty(handler.Requests);
    }

    private static FoundryTranslator CreateTranslator(HttpClient httpClient)
    {
        return new FoundryTranslator(httpClient, FoundryTestOptions.Default, NullLogger<FoundryTranslator>.Instance);
    }
}
