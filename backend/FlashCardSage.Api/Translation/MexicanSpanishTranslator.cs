using FlashCardSage.Api.Models;

namespace FlashCardSage.Api.Translation;

// Translates English into Spanish with the chat model, which writes the Spanish of Mexico, and Spanish into English
// with Azure AI Translator. The translator's one Spanish mixes in words from Spain ("juice" is "zumo"), which matters
// for the Spanish it writes but not for the Spanish it reads.
//
// The translator also stands in when the chat model isn't set up or fails, since a translation from Spain is better
// than none. One it gave because the model failed is marked as a fallback, so it isn't kept (see CachedTranslator).
public class MexicanSpanishTranslator(
    ITranslator chatModel, ITranslator translator, ILogger<MexicanSpanishTranslator> logger) : ITranslator
{
    public bool IsAvailable => translator.IsAvailable;

    public async Task<TranslationResult> TranslateAsync(string text, Language from, CancellationToken cancellationToken)
    {
        if (from != Language.English || !chatModel.IsAvailable)
        {
            return await translator.TranslateAsync(text, from, cancellationToken);
        }

        try
        {
            return await chatModel.TranslateAsync(text, from, cancellationToken);
        }
        // The model couldn't be reached, answered with an error or nothing usable, or timed out, which surfaces as a
        // cancellation the caller didn't ask for.
        catch (Exception ex) when (ex is HttpRequestException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // The text is user-provided, so it's never logged (log-forging).
            logger.LogWarning(ex, "The chat model couldn't translate {Length} characters, so the translator did", text.Length);
            var result = await translator.TranslateAsync(text, from, cancellationToken);
            return result with { IsFallback = true };
        }
    }
}
