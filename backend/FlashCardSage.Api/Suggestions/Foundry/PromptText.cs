using FlashCardSage.Api.Models;

namespace FlashCardSage.Api.Suggestions.Foundry;

// How cards are written in the requests to the chat model.
public static class PromptText
{
    // The Spanish the model writes is Mexico's, like the voice that reads it (see SpeechOptions). The learner's own
    // cards and documents are used as written, which each prompt says after this.
    public const string MexicanSpanish =
        "Spanish you choose yourself is Mexican Spanish: the words and phrasing used in Mexico (for example jugo, "
        + "computadora and celular, not zumo, ordenador and móvil), with ustedes, never vosotros.";

    // A card as Spanish = English, with a side's words for the same meaning separated by /.
    public static string Card(FlashCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return Card(card.Spanish, card.English);
    }

    public static string Card(IEnumerable<string> spanish, IEnumerable<string> english)
    {
        return $"{string.Join(" / ", spanish)} = {string.Join(" / ", english)}";
    }

    // A card as id: Spanish = English, so the model can say which cards it used.
    public static string CardWithId(FlashCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return $"{card.Id}: {Card(card)}";
    }

    // A card as Spanish = English [tags], with no brackets when it has no tags.
    public static string CardWithTags(FlashCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Tags.Count == 0
            ? Card(card)
            : $"{Card(card)} [{string.Join(", ", card.Tags.Select(tag => tag.Name))}]";
    }
}
