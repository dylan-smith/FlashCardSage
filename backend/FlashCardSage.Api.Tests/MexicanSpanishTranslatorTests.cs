using FlashCardSage.Api.Models;
using FlashCardSage.Api.Tests.Fakes;
using FlashCardSage.Api.Translation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlashCardSage.Api.Tests;

public class MexicanSpanishTranslatorTests
{
    private static readonly TranslationResult Jugo = new("jugo", []);

    private static readonly TranslationResult Zumo = new("zumo", ["jugo"]);

    [Fact]
    public async Task TranslateAsync_TranslatesEnglishWithTheChatModel()
    {
        var chatModel = new FakeTranslator { Result = Jugo };
        var translator = new FakeTranslator { Result = Zumo };

        var result = await Create(chatModel, translator).TranslateAsync("juice", Language.English, CancellationToken.None);

        Assert.Equal("jugo", result.Text);
        Assert.False(result.IsFallback);
        Assert.Equal([("juice", Language.English)], chatModel.Calls);
        Assert.Empty(translator.Calls);
    }

    [Fact]
    public async Task TranslateAsync_TranslatesSpanishWithTheTranslator()
    {
        var chatModel = new FakeTranslator { Result = Jugo };
        var translator = new FakeTranslator { Result = new TranslationResult("juice", []) };

        var result = await Create(chatModel, translator).TranslateAsync("jugo", Language.Spanish, CancellationToken.None);

        Assert.Equal("juice", result.Text);
        Assert.False(result.IsFallback);
        Assert.Empty(chatModel.Calls);
        Assert.Equal([("jugo", Language.Spanish)], translator.Calls);
    }

    [Fact]
    public async Task TranslateAsync_TranslatesEnglishWithTheTranslator_WhenTheChatModelIsNotSetUp()
    {
        var chatModel = new FakeTranslator { IsAvailable = false };
        var translator = new FakeTranslator { Result = Zumo };

        var result = await Create(chatModel, translator).TranslateAsync("juice", Language.English, CancellationToken.None);

        Assert.Equal("zumo", result.Text);
        Assert.False(result.IsFallback);
        Assert.Empty(chatModel.Calls);
    }

    [Fact]
    public async Task TranslateAsync_FallsBackToTheTranslator_WhenTheChatModelFails()
    {
        var chatModel = new FakeTranslator { Failure = new HttpRequestException("boom") };
        var translator = new FakeTranslator { Result = Zumo };

        var result = await Create(chatModel, translator).TranslateAsync("juice", Language.English, CancellationToken.None);

        Assert.Equal("zumo", result.Text);
        Assert.Equal(["jugo"], result.Alternatives);
        Assert.True(result.IsFallback);
    }

    [Fact]
    public async Task TranslateAsync_FallsBackToTheTranslator_WhenTheChatModelTimesOut()
    {
        var chatModel = new FakeTranslator { Failure = new TaskCanceledException("timed out") };
        var translator = new FakeTranslator { Result = Zumo };

        var result = await Create(chatModel, translator).TranslateAsync("juice", Language.English, CancellationToken.None);

        Assert.Equal("zumo", result.Text);
        Assert.True(result.IsFallback);
    }

    [Fact]
    public async Task TranslateAsync_DoesNotFallBack_WhenTheCallerCancels()
    {
        var chatModel = new FakeTranslator { Failure = new TaskCanceledException("cancelled") };
        var translator = new FakeTranslator { Result = Zumo };
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<TaskCanceledException>(() =>
            Create(chatModel, translator).TranslateAsync("juice", Language.English, cancellation.Token));

        Assert.Empty(translator.Calls);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    public void IsAvailable_IsTheTranslators(bool translatorAvailable, bool chatModelAvailable, bool expected)
    {
        var translator = Create(
            new FakeTranslator { IsAvailable = chatModelAvailable }, new FakeTranslator { IsAvailable = translatorAvailable });

        Assert.Equal(expected, translator.IsAvailable);
    }

    private static MexicanSpanishTranslator Create(ITranslator chatModel, ITranslator translator)
    {
        return new MexicanSpanishTranslator(chatModel, translator, NullLogger<MexicanSpanishTranslator>.Instance);
    }
}
