-- English is now translated into the Spanish of Mexico by the chat model rather than by Azure AI Translator, whose one
-- Spanish mixes in words from Spain ("juice" was "zumo"). The translations kept from before would go on being served,
-- so they're deleted, and each is made again the first time someone types its text. Translations into English are
-- still the translator's, so they stay.
DELETE FROM [dbo].[Translations]
WHERE [FromLanguage] = N'English';
