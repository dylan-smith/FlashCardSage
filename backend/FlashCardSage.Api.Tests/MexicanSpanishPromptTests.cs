using FlashCardSage.Api.Suggestions;
using FlashCardSage.Api.Suggestions.Foundry;
using FlashCardSage.Api.Translation;

namespace FlashCardSage.Api.Tests;

// Every prompt that has the model write Spanish asks for Mexico's.
public class MexicanSpanishPromptTests
{
    public static TheoryData<string, string> Prompts => new()
    {
        { nameof(FoundryCardSuggester), FoundryCardSuggester.Instructions },
        { nameof(FoundryDocumentScanner), FoundryDocumentScanner.Instructions },
        { nameof(FoundrySentenceGenerator), FoundrySentenceGenerator.Instructions },
        { nameof(FoundryTagSuggester), FoundryTagSuggester.NewTagInstructions },
        { nameof(FoundryTranslator), FoundryTranslator.Instructions }
    };

    [Theory]
    [MemberData(nameof(Prompts))]
    public void Instructions_AskForMexicanSpanish(string prompt, string instructions)
    {
        Assert.NotEmpty(prompt);
        Assert.Contains(PromptText.MexicanSpanish, instructions, StringComparison.Ordinal);
    }

    [Fact]
    public void MexicanSpanish_RulesOutVosotros()
    {
        Assert.Contains("Mexican Spanish", PromptText.MexicanSpanish, StringComparison.Ordinal);
        Assert.Contains("ustedes, never vosotros", PromptText.MexicanSpanish, StringComparison.Ordinal);
    }
}
