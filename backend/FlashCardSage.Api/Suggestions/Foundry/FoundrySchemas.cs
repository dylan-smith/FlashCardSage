namespace FlashCardSage.Api.Suggestions.Foundry;

// Answer formats for FoundryChatClient.AskAsync, which define the answer as JSON so it can be read without picking it
// out of prose. Strict structured output needs every property required and no others allowed.
public static class FoundrySchemas
{
    // An answer of a list of cards, { "cards": [{ "spanish": ..., "english": ... }] }, read as CardSuggestions.
    public static object Cards(string name)
    {
        var cards = new
        {
            type = "array",
            items = new
            {
                type = "object",
                properties = new { spanish = new { type = "string" }, english = new { type = "string" } },
                required = new[] { "spanish", "english" },
                additionalProperties = false
            }
        };
        return Strict(name, new { cards }, "cards");
    }

    // An answer of a list of sentences, { "sentences": [{ "spanish": ..., "english": ..., "cardIds": [...] }] }, read
    // as PracticeSentences.
    public static object Sentences(string name)
    {
        var sentences = new
        {
            type = "array",
            items = new
            {
                type = "object",
                properties = new
                {
                    spanish = new { type = "string" },
                    english = new { type = "string" },
                    cardIds = new { type = "array", items = new { type = "integer" } }
                },
                required = new[] { "spanish", "english", "cardIds" },
                additionalProperties = false
            }
        };
        return Strict(name, new { sentences }, "sentences");
    }

    // An answer of a list of strings, { property: [...] }.
    public static object StringList(string name, string property)
    {
        var properties = new Dictionary<string, object> { [property] = new { type = "array", items = new { type = "string" } } };
        return Strict(name, properties, property);
    }

    // An answer of a translation and its other meanings, { "translation": ..., "alternatives": [...] }.
    public static object Translation(string name)
    {
        var properties = new
        {
            translation = new { type = "string" },
            alternatives = new { type = "array", items = new { type = "string" } }
        };
        return Strict(name, properties, "translation", "alternatives");
    }

    // The answer format for an object with these properties, all of them required.
    private static object Strict(string name, object properties, params string[] required)
    {
        return new
        {
            type = "json_schema",
            json_schema = new
            {
                name,
                strict = true,
                schema = new
                {
                    type = "object",
                    properties,
                    required,
                    additionalProperties = false
                }
            }
        };
    }
}
