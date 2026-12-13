<h1 align="center"><img src="images/logo.svg" alt="FlashCardSage" width="360"></h1>

[![CI](https://github.com/dylan-smith/FlashCardSage/actions/workflows/ci.yml/badge.svg)](https://github.com/dylan-smith/FlashCardSage/actions/workflows/ci.yml)

A flash card app for learning a language, with:
- **Backend:** ASP.NET Core Web API (.NET 10) + Entity Framework Core + SQL Server
- **Frontend:** React 19 + TypeScript (Vite + Material UI)

## Features

- Sign in with a Google account; each user only sees their own flash cards
- Add, edit and delete flash cards (each card is a Spanish word or phrase and its English translation, and can have more than one of either for the same meaning, e.g. "solo" and "únicamente" for "only")
- Type either side of a card and the other is filled in with a translation; type over it to change it. English is translated into Spanish by gpt-5-mini on Azure AI Foundry, and Spanish into English by Azure AI Translator, which also stands in when the model fails
- The Spanish is Mexico's: the translations, suggested cards and practice sentences use the words said there ("jugo" rather than "zumo") and "ustedes" rather than "vosotros", and the voice that reads it is Mexican. Your own cards and documents are used as you wrote them
- Import a built-in deck (about 30 of them, such as Numbers 0–20, Food or Common verbs), which copies its cards and tags into your own; cards you already have are left out. A new account starts with a copy of the Animals deck, so there's something to practice right away (`NewUsers:AddStarterDeck`, which Development turns off so local and test users start empty)
- Share a deck, such as a teacher's deck for a lesson: Export on a deck's page saves it as a YAML file (`backend/FlashCardSage.Api/Sharing/`) with each card's words, tags and generated picture (by its ID in the shared picture cache), or as a zip file of the YAML and the pictures you uploaded yourself. Importing the file on the Decks page makes a new deck of copies of its cards; cards you already have go in the deck as they are
- Import your Preply vocabulary into a Preply deck. Preply has no API we can call for you, so the Import cards page's From a website tab has, with Preply picked, a "Send to FlashCardSage" bookmarklet (`frontend/src/preply/`): clicked on your Preply vocabulary page, it reads your words from Preply's own internal GraphQL API, signed in as you, and opens that tab with them listed like a scanned document's cards, to change, remove and add one at a time or all at once. Preply can change that API without notice; the bookmarklet then shows Preply's error on the import page
- Import your Duolingo word list into a Duolingo deck the same way, from the same tab's Duolingo bookmarklet (`frontend/src/duolingo/`), clicked on your Duolingo word list (Practice → Words) with Duolingo set to Spanish from English. It reads the words from Duolingo's internal API as its own page does. Duolingo gives a word every meaning it has, and a meaning goes on the first card that has it, since a user can't have two cards with the same English word. The site buttons, handoff and card list the two share are in `frontend/src/wordSources/`
- A handful of suggested new cards, which gpt-5-mini on Azure AI Foundry picks to go with your cards; add one with a click. They're kept until your cards change, so opening the page again doesn't ask the model again unless you ask for more
- A handful of suggested new tags on the Tags page, which the same model picks to go with your tags and cards, kept the same way until your tags or cards change
- Scan a document (.txt, .md, .srt, .vtt, .docx or .pdf) for words and phrases to make cards for: gpt-5-mini makes up to 100 cards from it, leaving out ones you have, and you change or remove any before adding them all at once; scan it again for more
- Ask for a picture of what a card means, made by FLUX.2-pro on Azure AI Foundry, or upload your own (a JPEG, PNG or WebP of up to 5 MB), which goes on the card when you save it unless you discard it; practice mode shows it once the card is revealed
- Hear a card's Spanish in practice mode: a Listen button beside it plays each word or phrase, read by an Azure Speech neural voice (Mexican Spanish) with the intonation of a phrase or sentence rather than word by word, and in listening mode a Listen slowly button beside it has the voice say it slowly, as a person would, rather than playing the audio slower
- Practice sentences: in practice mode's Sentences tab, gpt-5-mini writes short Spanish sentences from your cards as you go, so you meet your words in context. Each shows its Spanish or English first, then the other and the cards it uses once it's revealed, and Listen reads the Spanish aloud. Listening mode works here as it does for cards, starting each sentence with its Spanish heard rather than seen. Your answers are kept to learn from, and don't change the cards' scores. Sentences need a connection and at least 3 cards
- A Preferences page, where each user can turn off pictures, suggested cards and translation as they type
- Opens with no connection once it's been opened online, and can be installed as an app (on a phone, Add to Home Screen): a service worker keeps the app itself on the device
- Practice offline: practice picks the next card on the device from your cards and scores as last loaded, and keeps your answers there until they can be saved
- Connect an AI assistant such as Claude, ChatGPT or Claude Code to your cards: the API's MCP server lets it list, add, change and delete your cards, tags and decks and read your practice scores, after you approve it (see [Connect an AI assistant (MCP)](#connect-an-ai-assistant-mcp))
- A landing page for signed-out visitors (`frontend/src/pages/LandingPage.tsx`), with a short silent clip of each feature from `frontend/public/demos/` (cut from the social video's beat clips; a new cut gets a new version in its name, see `.github/scripts/deploy-frontend.sh`), and a social preview image (`og-image.png`) for shared links
- RESTful API with OpenAPI support

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (LTS recommended)
- [npm](https://www.npmjs.com/)
- SQL Server (optional — an in-memory database is used by default in development)

## Local Development Setup

### Backend

```bash
cd backend/FlashCardSage.Api
dotnet run
```

The API starts at `http://localhost:5269` by default. In development mode an in-memory database is used automatically (configured in `appsettings.Development.json`). The OpenAPI document is served at `/openapi/v1.json`, and you can explore the API interactively with Scalar at `/scalar` (e.g. `http://localhost:5269/scalar`). Both are available in every environment, including production.

To use SQL Server for local development instead, set `UseInMemoryDatabase` to `false` and update the connection string in `backend/FlashCardSage.Api/appsettings.Development.json`.

Translation (`POST /api/translations`, which fills in the other side of a card as the user types) is off locally: without a `Translator:Key` the API answers it with a 503, and the frontend leaves both sides to the user. To try it, give the API the key of an Azure AI Translator resource (such as the preview one, `flashcardsage-preview-translator`) with `dotnet user-secrets set Translator:Key <key>` in `backend/FlashCardSage.Api`. Every translation is kept in the database's `Translations` table, which all users share, so a text is only sent to the translator the first time anyone types it. The E2E tests stand in for the translator with Playwright's `page.route`.

Pictures (`POST /api/flashcards/images/generate`, which makes a picture of what a card means) are off locally the same way: without `ImageGeneration:Endpoint` and `ImageGeneration:Key` the API answers with a 503, and the form says pictures aren't available. To try it, give the API the endpoint and a key of an Azure AI Foundry resource with a `flux-2-pro` deployment (such as the preview one, `flashcardsage-preview-foundry`) with `dotnet user-secrets set ImageGeneration:Endpoint https://<name>.services.ai.azure.com/` and `dotnet user-secrets set ImageGeneration:Key <key>`. Every picture the generator makes is kept in the image store and listed in the database's `GeneratedImages` table, which all users share by the prompt it was made from: asking for a picture shows the first one there is of the words, asking again shows the next, and a new one is only made (and paid for) once the user has seen them all. A card given a generated picture points at the cached file, which every card with it shares and nothing removes; a picture the user uploads is the card's own. The pictures cards had before the cache came are added to it once with `scripts/Seed-PictureCache.ps1` (try it with `-WhatIf` first). The E2E tests set `ImageGeneration:UseSamplePicture`, which makes every picture the same one-pixel PNG instead of calling Foundry, so their pictures still go through the real cache. Pictures put on cards go to Azure Blob Storage when `ImageStore:StorageConnectionString` is set; otherwise (locally and in the E2E tests) the API keeps them as files in `backend/FlashCardSage.Api/App_Data/card-images` and serves them on `/card-images`. The E2E tests' pictures go through the real local image store.

Spoken audio (`POST /api/speech`, which practice mode's Listen button plays a card's Spanish with) is off locally the same way: without `Speech:Endpoint` and `Speech:Key` the API answers with a 503, and pressing Listen says audio isn't available. Azure Speech is part of the same Foundry resource, with no deployment to make, so to try it use the resource's key on the Speech endpoint for its region: `dotnet user-secrets set Speech:Endpoint https://westus3.tts.speech.microsoft.com/` and `dotnet user-secrets set Speech:Key <key>` (a key only works on its own region's endpoint). `Speech:Voice` picks the voice (`es-MX-DaliaNeural` unless set). Every phrase the voice reads is kept in the image store as an MP3 and listed in the database's `GeneratedAudio` table, which all users share by voice, speed and text, so a phrase is only read (and paid for) the first time anyone asks to hear it. The E2E tests set `Speech:UseSampleAudio`, which makes every phrase the same short silence instead of calling Azure Speech, so their audio still goes through the real cache and store.

Card suggestions (`GET /api/card-suggestions`, a handful of new cards that go with the user's), tag suggestions (`POST /api/tag-suggestions`, which of the user's tags fit a card being added or edited) and practice sentences (`GET /api/flashcards/practice/sentences`, short sentences written from the user's cards for Sentences practice mode) are off locally too: without `CardSuggestions:Endpoint` and `CardSuggestions:Key` the API answers with a 503, the cards page leaves out the Suggested cards section and suggests no tags, and Sentences mode says sentences aren't available. To try it, use the same Foundry resource, which has a `gpt-5-mini` deployment too, with `dotnet user-secrets set CardSuggestions:Endpoint https://<name>.openai.azure.com/` and `dotnet user-secrets set CardSuggestions:Key <key>`. The E2E tests stand in for the model with `page.route`.

### Frontend

```bash
cd frontend
npm ci
npm run dev
```

The frontend dev server starts at `http://localhost:5173`. Set the `VITE_API_BASE_URL` environment variable if your backend runs on a different URL.

Built apps (`npm run build`, then `npm run preview` at `http://localhost:4173`, and every deployment) register a service worker, `sw.js`, built from `frontend/sw/sw.ts`, so the app opens offline. It keeps `index.html`, the build's files under `assets/` and the icons and web manifest from `public/` (the build puts their list in `sw.js`), answers every page with the kept `index.html`, and serves pictures from other origins from its `flashcardsage-pictures` cache when they're there (it only ever stores a picture that came back with CORS, so not the ones `<img>` loads itself); the API and Google sign-in always go to the network. `public/manifest.webmanifest` lets browsers install the app, opening on Practice. A new service worker takes over as soon as it installs, and since an installed app can stay open for days, the page asks for a new one whenever it comes back into view and every hour (`src/pwa/serviceWorker.ts`); once one takes over, a prompt offers to reload into the new version (`src/pwa/UpdatePrompt.tsx`). The dev server doesn't register it. A browser that has opened `localhost:4173` keeps the service worker across builds, and it serves the previous build until it finds the new `sw.js`, so a reload can show the build before; when that's confusing, unregister it under DevTools → Application → Service workers.

### Sign-in

Every API endpoint except `/health`, `/openapi/v1.json`, `/scalar` and the OAuth server's (below) needs a signed-in user, sent as a bearer token. Flash cards belong to the user who created them, and nobody else can see or change them. The API knows four kinds of token:

- **Google ID tokens**: the frontend signs in with [Google Identity Services](https://developers.google.com/identity/gsi/web) and sends the ID token Google gives it. The API checks it against Google's keys and the OAuth client ID in `Authentication:Google:ClientId`. The frontend shows the Google button when `VITE_GOOGLE_CLIENT_ID` is set at build time. Google only accepts the origins registered on the OAuth client, so this is used in production (and locally if you set both values and `http://localhost:5173` is registered).
- **Test sign-in** (`test:<name>`): signs in as any name with no password, each name with its own data. It's on when `Authentication:AllowTestSignIn` is `true`, which `appsettings.Development.json`, the E2E tests and PR previews set; production never does. The frontend shows the test sign-in form in the Vite dev server and in builds with `VITE_ENABLE_TEST_SIGN_IN=true`.
- **The service token**: the secret in `Authentication:ServiceToken` signs in as one service user, so the production smoke tests and the Generate Load workflow can use the API. It's off when empty.
- **MCP access tokens** (`fcs_at_...`): the API is also a small OAuth 2.1 authorization server, so AI assistants such as Claude, ChatGPT and Claude Code can act on a user's cards through the MCP endpoint, `/mcp`. These tokens only work there; every other endpoint, including the ones that list and disconnect apps, needs the user's own sign-in.

The OAuth server's endpoints need no sign-in, and the metadata, token and registration ones allow any origin (the `Public` CORS policy), for MCP clients that run in a browser:

- `GET /.well-known/oauth-protected-resource` (also at `/.well-known/oauth-protected-resource/mcp`) names the MCP endpoint and this server, and `GET /.well-known/oauth-authorization-server` lists the endpoints below.
- `POST /oauth/register` registers an app (dynamic client registration, which ChatGPT and most MCP clients use). Apps can instead use an https URL of a client ID metadata document as their client ID, as Claude does; the API fetches it (https only, no redirects, 64 KB at most) and keeps it for an hour.
- `GET /oauth/authorize` starts a sign-in (authorization code with PKCE S256 only) and sends the browser to the frontend's `/authorize` consent page, where the user signs in as usual and approves or denies the app through `/api/oauth/authorizations/{id}`.
- `POST /oauth/token` redeems the code, and refresh tokens, for an access token that lasts an hour and a refresh token that lasts 30 days from its last use. Each refresh token works once; using one again more than a minute later revokes every token from that sign-in.

Codes and tokens are random values kept only as SHA-256 hashes. The user's connected apps are listed, and can be disconnected, through `/api/oauth/connections` (Preferences → Connected apps). The server needs two settings, which Bicep sets from the app's and the frontend's URLs (`infra/modules/appservice.bicep` and `infra/preview.bicep`); `appsettings.Development.json` sets them for local development, and `infra/Setup-Environment.ps1` needs nothing new, as there's no identity or secret:

- `Api:BaseUrl`: the API's public URL, which is the issuer, with the MCP endpoint at `{Api:BaseUrl}/mcp`. It's never taken from the request's (forwarded) host.
- `Frontend:BaseUrl`: the frontend's origin, which hosts the consent page.

With either empty, the OAuth endpoints answer 503. The consent page should also be sent with `Content-Security-Policy: frame-ancestors 'none'`, so no other site can frame it; the static website can't set headers, so that's a follow-up for the Cloudflare layer.

The admin endpoints need the `Admin` policy as well: the user's email or subject (e.g. `google:<sub>` or `test:admin`) must be in `Admin:Users`, compared ignoring case. Production takes the list from the `ADMIN_USERS` [variable](#required-github-variables), `appsettings.Development.json` and the E2E tests make the test user `Admin` an admin, and PR previews the seeded `Preview User`. Anyone else signed in gets a 403, and `/api/me` says whether the user is an admin.

Locally, `dotnet run` and `npm run dev` need nothing more: sign in with the test sign-in form. To call the API from Scalar or curl, add a header such as `Authorization: Bearer test:Me`.

### Connect an AI assistant (MCP)

The API is a remote [MCP](https://modelcontextprotocol.io) server (Streamable HTTP, stateless) at `https://<api>/mcp`, so an AI assistant can work with the signed-in user's flash cards. It's built with the `ModelContextProtocol.AspNetCore` SDK in `backend/FlashCardSage.Api/Mcp/` and `Startup/McpSetup.cs`, and isn't in the OpenAPI document. Its 20 tools can:

- list, search (ignoring case and accents), read, add (one, or up to 100 at once), change and delete cards: `list_cards`, `get_card`, `create_card`, `create_cards`, `update_card`, `delete_cards`
- list, add, rename and delete tags, optionally merging one into another: `list_tags`, `create_tag`, `rename_tag`, `delete_tag`
- list, read, add, rename and delete decks, and add cards to them or take cards out: `list_decks`, `get_deck`, `create_deck`, `rename_deck`, `add_cards_to_deck`, `remove_cards_from_deck`, `delete_deck`
- read counts and practice scores and history: `get_counts`, `get_practice_stats`, `get_practice_history`

They follow the same rules as the web app (one meaning per card, a word on only one card per language, and so on), which the server also tells the assistant when it connects. They can't suggest cards, translate, scan documents, import built-in decks, practice, or put a picture on a card (use the web app for that).

A request without a token gets a 401 whose `WWW-Authenticate` header points at `/.well-known/oauth-protected-resource/mcp`, and the assistant signs in through the OAuth server above, showing the user the consent page. To add it:

- **Claude** (claude.ai or Claude Desktop): Settings → Connectors → Add custom connector, with the URL `https://<api>/mcp`.
- **ChatGPT**: Settings → Connectors → Create, with the same URL.
- **Claude Code**: `claude mcp add --transport http flashcardsage https://<api>/mcp`, then `/mcp` in Claude Code to sign in.
- **Locally**, with test sign-in instead of OAuth: `claude mcp add --transport http flashcardsage-local http://localhost:5269/mcp --header "Authorization: Bearer test:Me"`. `/mcp` also takes the service token and, in development, E2E and previews, test sign-in tokens, but not Google ID tokens.

### Dev Container

The repo includes a dev container (`.devcontainer/`) with everything preinstalled: .NET 10, Node 24, Playwright Chromium, the Azure CLI with Bicep, the GitHub CLI and Claude Code. It also runs a SQL Server 2022 container next to the app. Open the repo in VS Code and choose **Dev Containers: Reopen in Container**, or open it in GitHub Codespaces. Docker is required locally.

When the container is created it restores packages, installs the frontend dependencies and Playwright, and runs the DbUp migrations against the SQL container. Inside the container:

- `dotnet run` for the API uses the SQL container by default (`UseInMemoryDatabase=false` and `ConnectionStrings__FlashCardSage` are set as container environment variables). Set `UseInMemoryDatabase=true` to use the in-memory database instead.
- The database lives in a named Docker volume, so data persists across container rebuilds. To apply new migrations, re-run `dotnet run --project backend/FlashCardSage.Database -- "$ConnectionStrings__FlashCardSage"`.
- The E2E tests always run the API in-memory, because they delete existing flash cards. Playwright never reuses an API that is already running, so stop your dev API before running `npm run test:e2e`, or Playwright fails because port 5269 is taken.
- Sign in to `az`, `gh` and `claude` yourself inside the container. Claude Code's config is stored in a named volume, so you only need to sign in once.

## Common Tasks

### Running Backend Tests

```bash
cd backend/FlashCardSage.Api.Tests
dotnet test
```

### Linting the Frontend

```bash
cd frontend
npm run lint
```

### Building the Frontend for Production

```bash
cd frontend
npm run build
```

The output is written to `frontend/dist`.

### Previewing the Production Build

```bash
cd frontend
npm run build && npm run preview
```

### Built-in card pictures

Each built-in card's picture is committed in `backend/FlashCardSage.Api/SystemDecks/images`, listed in its `images.json` by the card's first Spanish word. When the API starts, it puts each picture in the image store, on its card and in the cache of generated pictures (`SystemDeckImageSync`), so a user who adds the card shares the picture rather than getting a copy, and anyone asking for a picture of its words is shown it. A replaced picture stays in the cache, since users' cards may share it. The pictures are stored under names made from their content, so local development, E2E tests, previews and production all get them, and a changed picture replaces the old one on the next start.

`scripts/Generate-SystemDeckImages.ps1` makes the pictures with the production Foundry resource. It reads the key with the Azure CLI. First gpt-5-mini writes a scene for each card that shows its meaning without its words, since FLUX draws any word it's given. Then FLUX.2-pro draws each scene, and gpt-5-mini checks the picture for writing and has it drawn again if it finds any. The script skips cards that already have a picture, so it can be stopped and run again. To redo a card, delete its file (or pass `-Only '<spanish>'`), optionally edit its `scene` first, then run the script and commit:

```powershell
./scripts/Generate-SystemDeckImages.ps1 -Only 'el perro'
```

The image deployment allows 6 pictures a minute. For a big run, raise its capacity for a while (`az cognitiveservices account deployment create ... --sku-capacity <n>`, within the subscription's FLUX.2-pro quota) and pass `-RequestsPerMinute`. The next deployment puts the capacity back.

## Deployment

1. **Backend** — Publish the API with `dotnet publish -c Release` from `backend/FlashCardSage.Api`. Deploy the output to any host that supports .NET 10 (Azure App Service, Docker, etc.). Configure the `ConnectionStrings:FlashCardSage` setting to point to your production SQL Server instance and set `UseInMemoryDatabase` to `false`. Set `Authentication:Google:ClientId` to your Google OAuth client ID (see [Sign-in](#sign-in)), and `Authentication:ServiceToken` if anything needs to call the API without a person signing in. Set `Api:BaseUrl` and `Frontend:BaseUrl` to the API's and the frontend's public URLs so AI assistants can connect (see [Sign-in](#sign-in)). If the frontend will be served from a different origin than the API, also configure `Cors:AllowedOrigins` to include the production frontend URL(s) so the browser can call the API.

   **Application Insights** — The API automatically sends telemetry to Azure Application Insights when a connection string is available. Set the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable (or the `AzureMonitor:ConnectionString` app setting) to your Application Insights connection string. When using Azure App Service, you can connect Application Insights directly from the Azure Portal, which sets `APPLICATIONINSIGHTS_CONNECTION_STRING` automatically. Telemetry is silently disabled when neither value is configured (e.g. during local development).

2. **Frontend** — Run `npm run build` in `frontend` and serve the contents of `frontend/dist` with any static file host (Azure Storage Account static website, Nginx, etc.). Set `VITE_API_BASE_URL` to the production API URL and `VITE_GOOGLE_CLIENT_ID` to the Google OAuth client ID before building. When using a different origin for the frontend, make sure the backend `Cors:AllowedOrigins` setting includes that frontend URL. Serve `index.html` and `sw.js` (the service worker) with `Cache-Control: no-cache` so browsers pick up new versions, and `manifest.webmanifest` as `application/manifest+json`, and `.well-known/assetlinks.json` (which names the Android app allowed to open the site full-screen) as `application/json`; the hashed files under `assets/` can be cached for a long time. `npm run deploy` (`.github/scripts/deploy-frontend.sh`) does this for the Azure Storage static website.

   **Application Insights** — The frontend sends page views, exceptions, API calls and flash card events to Application Insights using the Application Insights JavaScript SDK when `VITE_APPINSIGHTS_CONNECTION_STRING` is set at build time (CI reads it from the API's `APPLICATIONINSIGHTS_CONNECTION_STRING` app setting, so both report to the same resource). API calls carry a W3C `traceparent` header, so each browser request and the API request it triggers share one operation in Application Insights. The SDK sets `ai_user` and `ai_session` cookies to count users and sessions. Telemetry is disabled when the variable isn't set (local development, unit tests and E2E runs).

## Project Structure

```
FlashCardSage/
├── backend/
│   ├── FlashCardSage.Api/          # ASP.NET Core Web API
│   ├── FlashCardSage.Database/     # Database CLI project for migrations
│   └── FlashCardSage.Api.Tests/    # xUnit backend tests
├── frontend/                        # React + TypeScript (Vite)
├── android/                         # Android app (a Trusted Web Activity that opens the site)
├── infra/                           # Bicep Infrastructure as Code
│   ├── main.bicep                   # Root Bicep template
│   ├── main.bicepparam              # Production parameter values
│   └── modules/                     # Reusable Bicep modules
├── CONTRIBUTING.md
├── SECURITY.md
├── LICENSE
└── README.md
```

## Run Playwright E2E tests

Playwright automatically starts the backend and frontend servers when tests run.
Before running tests for the first time, install dependencies and the test browser:

```bash
cd frontend
npm ci
npx playwright install chromium --with-deps
```

Then run the tests (this builds the frontend and launches both servers automatically):

```bash
npm run test:e2e
```

To run tests with the interactive UI:
```bash
npm run test:e2e:ui
```

## Azure Deployment

The CI workflow (`.github/workflows/ci.yml`) includes deployment jobs that run after all checks pass. Production deployment only runs on pushes to `main`; pull requests get a throwaway [preview environment](#pr-preview-environments) instead.

### Setting up a new environment

The templates create the Azure resources, but not the identities, role assignments, database users, GitHub settings or the Google OAuth client. `infra/Setup-Environment.ps1` sets up all of those except the Google OAuth client. It reads the names from `infra/main.bicepparam` and `infra/preview-shared.bicepparam`, creates whatever is missing and leaves what's already there, so it can be re-run, and `-WhatIf` shows what it would do. It needs the Azure CLI (`az login`) and the GitHub CLI (`gh auth login`, with admin access to the repository). Setting up for the first time, in order:

1. **Parameters**: in `infra/main.bicepparam`, set the resource names, `githubRepository`, `alertEmail`, `budgetStartDate` and the SQL Entra admin (`sqlEntraAdminLogin`, `sqlEntraAdminObjectId`: the person who will run step 5), and in `infra/preview-shared.bicepparam` the preview names. Storage account and SQL server names are global, so check they're free (`az storage account check-name`).
2. **Google OAuth client**: in the Google Cloud console, create a web application OAuth client. Its authorized JavaScript origins need the frontend origin, which exists after the first deployment (`https://flashcardsage.z22.web.core.windows.net`, or the custom domain), so come back to add it.
3. **Identities, roles and GitHub settings**: run `.\infra\Setup-Environment.ps1 -GoogleClientId <client id>`. It creates the resource groups (`FlashCardSage` and `FlashCardSage-Preview`), the four identities in [Identities & Permissions](#identities--permissions) with their federated credentials and role assignments, the `production` and `alert-investigation` environments restricted to `main`, the [variables](#required-github-variables), the `AZURE_SQL_CONNECTION_STRING` and service token [secrets](#required-github-secrets), and the [branch ruleset](CONTRIBUTING.md#branch-protection). It also writes the preview identity into `infra/preview-shared.bicepparam`, so commit that.
4. **First deployment**: push to `main`. `deploy-infrastructure` creates the resources, then `deploy-backend` fails at the migrations because the database users don't exist yet.
5. **Database users and backend URL**: run `.\infra\Setup-Environment.ps1 -Stage PostDeploy`, signed in to Azure as the SQL Entra admin. It creates the database users, sets `AZURE_BACKEND_URL` from the new App Service (Azure adds a random suffix to its host name) and re-runs the failed deployment. Then add the frontend origin it prints to the Google OAuth client.
6. **Optional**: Slack alerts and Claude investigations ([Alerts](#alerts), [Alert Investigation](#alert-investigation)), a [custom domain](#custom-domain), and the Dependabot and CI investigation tokens ([Required GitHub Secrets](#required-github-secrets)). The script's `-SlackWebhookUrl`, `-ClaudeCodeOAuthToken`, `-AlertInvestigationToken`, `-AutomergeToken` and `-TsCompatPrToken` parameters save those secrets; re-running it with just those changes nothing else.

### Infrastructure as Code

All Azure resources are defined using [Bicep](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/overview) templates located in the `infra/` directory:

```
infra/
├── main.bicep           # Root template — wires all modules together
├── main.bicepparam      # Production parameter values (resource names, regions, SKUs)
├── preview.bicep        # A pull request's preview environment (see PR preview environments)
├── preview.bicepparam   # Preview parameter values
├── preview-shared.bicep # The App Service plan, SQL server, Translator and Azure AI Foundry resource every preview shares
├── preview-shared.bicepparam # Their parameter values
├── Setup-Environment.ps1 # One-time setup of what the templates don't create (see Setting up a new environment)
├── modules/
│   ├── alerts.bicep     # Alert rules, action group, availability test, Slack notifier and budget
│   ├── appservice.bicep # App Service Plan + App Service (Linux/.NET 10) and its app settings
│   ├── foundry.bicep    # Azure AI Foundry with the image model (FLUX.2-pro) and the chat model (gpt-5-mini), which the API makes cards' pictures and suggests new cards with
│   ├── monitoring.bicep # Log Analytics Workspace + Application Insights
│   ├── sql.bicep        # Azure SQL Server (Entra-only auth) + Basic (5 DTU) Database and its diagnostic logs
│   ├── storage.bicep    # Storage Account for the frontend static website, its custom domain and the cards' pictures
│   ├── translator.bicep # Azure AI Translator, which the API translates cards with
│   └── workbook.bicep   # "FlashCardSage Health", "FlashCardSage Usage" and "FlashCardSage AI" Azure Monitor Workbooks
└── workbooks/
    ├── health.workbook.json # Workbook content, with placeholder tokens for resource IDs
    ├── usage.workbook.json  # Usage workbook content, with a placeholder token for the Application Insights ID
    └── ai.workbook.json     # AI workbook content, with placeholder tokens for resource IDs
```

The `deploy-infrastructure` CI job runs `infra/main.bicep` on every push to `main`, ensuring the Azure environment is always in sync with the declared configuration. All other deployment jobs depend on this job.

A deployment only adds and updates what the template declares, so a resource removed from the template stays behind, and an alert rule left that way keeps firing (the metric alert the log-based **Browser errors** rule replaced fired on the CI smoke tests for days). So after deploying, the job lists what's in the resource group but not in the template (`.github/scripts/orphaned-resources.sh`, from what-if's "Ignore" changes, less the identities `Setup-Environment.ps1` creates), deletes any alert rules among them (`delete-orphaned-alerts.sh`) and warns about anything else, which may hold data and is left for a person. The `infrastructure-what-if` PR comment lists the same resources, so a PR that removes one shows it before it merges.

The template owns **all** App Service app settings (connection string, CORS origin, Application Insights, the Translator and Azure AI Foundry keys and the storage account's connection string, which it reads from those resources themselves), so add new settings in `infra/modules/appservice.bicep` rather than in the portal — anything set by hand is removed on the next deployment. The static website (`$web` container, `index.html` documents) is a data-plane setting that ARM can't manage, so CI enables it with `az storage blob service-properties update`.

The **FlashCardSage Health** workbook (Application Insights → Workbooks, or in the resource group) shows API, frontend and infrastructure health on one page. It combines Application Insights telemetry, App Service and SQL logs from the workspace, and platform metrics for the App Service, SQL database and Storage account. Its **Overview** tab starts with any active alerts and shows the `/health` availability test results. Its **Overall** tile is the worst of the colored tiles, so it answers "is the app healthy?" at a glance. Exceptions only count against health when they need attention: API exceptions logged below Error (such as retried SQL connections while the database resumes), automated test traffic (smoke tests and Generate Load, which run in headless Chrome) and browser network errors the user recovered from are counted as expected, and the exception tables give the reason for each. Its **Alerts** tab shows how often each alert rule fired, when, and how long it took to resolve, for up to the last 30 days (how long Azure keeps fired alerts). Viewers with Reader on only the resource group don't see the subscription-wide Service Health alert there, and budget notifications are listed separately because they come from Cost Management. Its **Costs** tab shows this month's spend and forecast against the monthly budget, with a daily actual-and-forecast chart, then what the resource group costs in total, by service, by day and by resource, from Azure Cost Management (viewers need at least Reader on the resource group). Its **Investigate** tab links to the portal tools, logs and deployment history to check when digging into an incident, and says where to look when each alert fires. Its Application Insights time charts mark each backend deployment with the release annotation `azure/webapps-deploy` adds (green for success, red for a failed deployment). The workbook is also owned by the template, so edits made only in the portal are overwritten on the next deployment. To change it, edit it in the portal, copy the JSON from **Edit → Advanced Editor**, swap the resource IDs and site URLs back to the `__*__` tokens listed in `infra/modules/workbook.bicep`, and commit it to `infra/workbooks/health.workbook.json`.

The **FlashCardSage Usage** workbook (next to the health workbook) shows how many people use the app and what they do with it: daily and monthly active users, average cards, decks and tags per user, imports of each built-in deck, practice syncs (each saving the answers a device kept, in the past day and 30 days and per active user), practice results per user per day and per month over their lifetime, and pictures generated per day. Active users and the counts over time come from requests: the API tags each request from someone signed in with their user ID (`enduser.id`, which Application Insights shows as `user_AuthenticatedId`), and never the service user's. Per-user totals come from a **usage snapshot** (`backend/FlashCardSage.Api/Usage/`): at most every 6 hours, and only when a signed-in request has just woken the database, the API logs each person's card, deck, tag and practice result counts by user ID. Like the health workbook, it's owned by the template, so edit it in the portal and commit the JSON to `infra/workbooks/usage.workbook.json` with the Application Insights ID swapped back to `__APP_INSIGHTS_ID__`.

The **FlashCardSage AI** workbook (next to the other two) shows what the AI models are used for: calls to gpt-5-mini, FLUX.2-pro and Translator by feature (card suggestions, tags for a card, new tags, document scans, practice sentences, pictures and translation), whether each succeeded, was cancelled by the user, rate limited or failed, how long they took, and the errors the AI features logged. Each call is a dependency in Application Insights, and the request that made it (its `operation_ParentId`) says which feature it was for. It also shows the tokens each feature used, which `FoundryChatClient` logs from every gpt-5-mini answer, how often translations and pictures came from their caches, the Foundry and Translator resources' own metrics (which also count calls from outside the app, such as `scripts/Generate-SystemDeckImages.ps1`), and what the AI resources cost by meter, from Cost Management. Edit it in the portal like the others and commit the JSON to `infra/workbooks/ai.workbook.json` with the `__*__` tokens from `infra/modules/workbook.bicep` swapped back in.

To put some data on the workbook, run the **Generate Load** workflow (`.github/workflows/load-test.yml`) from the Actions tab and choose how many minutes it should run. It drives real browsers through the frontend and calls the API directly, including a few requests that fail on purpose, and deletes every flash card it created. It uses the `production` environment, so it can only run from `main`.

#### Alerts

`infra/modules/alerts.bicep` defines the alerts. They all notify the **FlashCardSage-Alerts** action group, which sends an email and an Azure mobile app push to `alertEmail` (set in `infra/main.bicepparam`). When the `SLACK_WEBHOOK_URL` secret is set, it also posts to Slack through the **FlashCardSage-SlackAlerts** Logic App. Metric and log alerts also send a message when they resolve. Each Slack message says what was measured against the threshold (or Azure's own explanation for resource and service health), links to the resource, the alert and the health workbook, and, when it fires, lists numbered **What to do** steps for investigating and fixing it. The steps live next to each rule in `alerts.bicep` (`steps`, or `alertSteps` for rules that aren't metric alerts), so update them when a rule or the workbook changes.

| Alert | Fires when | Sev |
|-------|------------|-----|
| API down | The availability test on `{api}/health` (one location, every 15 minutes) fails 3 of its last 4 runs, after 30 to 45 minutes of downtime | 1 |
| Resource health | Azure reports the App Service, database or storage account unavailable or degraded | 1 |
| Service health | Azure reports an incident or planned maintenance for App Service, SQL Database, Storage or Monitor in West US/West US 2 | 2 |
| API server errors | More than 5 HTTP 5xx responses in 15 minutes | 2 |
| API dependency failures | More than 10 failed backend dependency calls (mostly SQL) in 15 minutes | 2 |
| Browser errors | More than 5 frontend exceptions in an hour, not counting automated tests in headless Chrome or while a deployment has the API paused | 2 |
| Browser API call failures | More than 5 failed API calls from the frontend in an hour, not counting 401s (expired sign-ins) or while a deployment has the API paused | 2 |
| Browser sign-in rejections | More than 20 API calls from the frontend rejected with a 401 in an hour, which expired sign-ins alone rarely reach | 2 |
| CPU quota | More than 45 of the F1 plan's 60 daily CPU minutes used in 24 hours (the app stops when they run out) | 2 |
| Frontend storage availability | Blob storage less than 99% available over an hour | 2 |
| Slow API | Average response time over 5 seconds for 30 minutes (at least 10 requests, not counting deployment calls) | 3 |
| Slow page loads | 75th percentile page load over 4 seconds in 6 hours (at least 5 loads) | 3 |
| SQL storage | Database over 80% of its maximum size | 3 |
| Failure anomalies | Application Insights smart detection sees an unusual rise in failures | 3 |
| Monthly budget | Resource group costs pass 80% of `monthlyBudget`, or are forecast to pass 100% | — |

`/health` doesn't check the database, so the availability test checks the API alone. A backend deployment turns the availability test off while it has the API paused and back on when it finishes, so a deployment doesn't fire **API down**. If a deployment leaves the API paused, the test is still turned back on so the alert fires.

To set up Slack, create a Slack app with an **Incoming Webhook** for the alerts channel and save the webhook URL as the `SLACK_WEBHOOK_URL` repository secret. The next deployment creates the Logic App. To get push notifications, sign in to the Azure mobile app as `alertEmail`. To check the whole chain, open the action group in the portal and choose **Test**.

When the `ALERT_INVESTIGATION_TOKEN` secret is set too, Claude investigates every fired alert and posts what it finds in the same Slack channel. See [Alert Investigation](#alert-investigation).

Azure won't move a budget's start date once it exists, so `budgetStartDate` in `infra/main.bicepparam` stays fixed at the month the budget was first deployed. A new environment should set it to the first of the month it's created in.

#### Deploying Infrastructure Manually

To preview or apply infrastructure changes outside of CI, log in to Azure (`az login`, with MFA), set the runtime connection string and the sign-in settings, and run:

```powershell
$env:AZURE_SQL_CONNECTION_STRING = '<connection string>'
$env:GOOGLE_CLIENT_ID = '<Google OAuth client ID>'
$env:FLASHCARDSAGE_SERVICE_TOKEN = '<service token>'
$env:ADMIN_USERS = '<admin emails, comma-separated>'   # optional; without it nobody is an admin

# Preview — should show no Create/Delete against the existing resources
az deployment group what-if --resource-group FlashCardSage --template-file infra/main.bicep --parameters infra/main.bicepparam

# Apply
az deployment group create --resource-group FlashCardSage --template-file infra/main.bicep --parameters infra/main.bicepparam
```

#### Identities & Permissions

The template doesn't manage identities, role assignments or database users; `infra/Setup-Environment.ps1` creates them for a new environment (see [Setting up a new environment](#setting-up-a-new-environment)). The exception is [PR preview environments](#pr-preview-environments): the `deploy-preview` job creates each preview web app's database user itself.

| Identity | Grants |
|----------|--------|
| `flashcardsage-deploy` (user-assigned managed identity, `AZURE_CLIENT_ID`) | Federated credential for subject `repo:dylan-smith@<owner id>/FlashCardSage@<repo id>:environment:production`; **Contributor** and **Storage Blob Data Owner** on the resource group (static website setup, `npm run deploy` and database backup uploads use `--auth-mode login`, and the storage account doesn't exist until the first deployment); `db_owner` database user (runs the migrations and pre-migration backups) |
| `flashcardsage-pr-whatif` (user-assigned managed identity, `AZURE_WHATIF_CLIENT_ID`) | Federated credential for subject `repo:dylan-smith@<owner id>/FlashCardSage@<repo id>:pull_request`; custom **FlashCardSage What-If Reader** role (`*/read`, `Microsoft.Resources/deployments/validate/action`, `Microsoft.Resources/deployments/whatIf/action`, `Microsoft.Resources/deployments/write`) on the resource group |
| `flashcardsage-alert-investigator` (user-assigned managed identity, `AZURE_ALERT_INVESTIGATOR_CLIENT_ID`) | Federated credential for subject `repo:dylan-smith@<owner id>/FlashCardSage@<repo id>:environment:alert-investigation`; **Reader**, **Monitoring Reader**, **Log Analytics Reader** and **Cost Management Reader** on the resource group; **Monitoring Reader** on the subscription (Service Health events). Read-only, used by the alert investigation workflow |
| App Service system-assigned identity | `db_datareader` + `db_datawriter` database user (the API's runtime connection) |
| `flashcardsage-preview-deploy` (user-assigned managed identity, `AZURE_PREVIEW_CLIENT_ID`) | Federated credential for subject `repo:dylan-smith@<owner id>/FlashCardSage@<repo id>:pull_request`; **Contributor** and **Storage Blob Data Owner** on the `FlashCardSage-Preview` resource group; Entra admin of the preview SQL server (set by `infra/preview-shared.bicep`, so it can run migrations on and create users in every preview database). Deploys [PR preview environments](#pr-preview-environments), so it must have no rights outside that resource group: PR branches control the workflow that uses it |
| Preview web app system-assigned identities | `db_datareader` + `db_datawriter` user in the PR's database, created by the `deploy-preview` job |

GitHub issues OIDC tokens for this repo with immutable-ID subjects, so federated credentials must use the portal's **Other issuer** scenario (issuer `https://token.actions.githubusercontent.com`) rather than the GitHub Actions template. `<owner id>` and `<repo id>` are the numeric IDs from `gh api users/dylan-smith --jq .id` and `gh api repos/dylan-smith/FlashCardSage --jq .id`. The database users are created from the identities' client IDs (`CREATE USER ... WITH SID = ..., TYPE = E`, as in `.github/scripts/preview-db-user.sql`) rather than `FROM EXTERNAL PROVIDER`, which would need the SQL server to read Microsoft Entra ID.

#### PR Preview Environments

Every pull request from this repository (not forks, and not opened by Dependabot) is deployed to a preview environment of its own, so the change can be tried before it's merged. The `deploy-preview` job in `ci.yml` runs once the backend and frontend builds pass, and posts (then keeps updating) a **Preview environment** comment on the PR with the frontend and API links, the deployed commit and the time. It's done when the comment says **Ready**, which is after the smoke tests have passed against the preview. Only the run for the PR's latest commit deploys, and only while the PR is open, so an older run that finishes its builds late doesn't overwrite a newer deployment. `.github/workflows/preview-cleanup.yml` deletes the environment when the PR is closed or merged, then sweeps the resource group for previews of other closed PRs whose own deletion failed. It runs only on PR events, because the preview identity only trusts pull request tokens.

Previews live in the `FlashCardSage-Preview` resource group and are kept cheap by sharing the fixed-cost resources. The shared ones are defined by `infra/preview-shared.bicep`, which each deployment applies from the PR's base branch, so a PR can't change them for every other preview (a change to them reaches previews once it's merged). Each PR's own resources are defined by `infra/preview.bicep`.

| Resource | Shared or per PR | Notes |
|----------|------------------|-------|
| App Service plan `FlashCardSage-Preview-Plan` | Shared | Basic (B1) Linux plan (about $13 a month), with 10 GB of storage shared by every preview. Each preview's files take about 150 MB, so the Free (F1) plan's 1 GB only held about 7, and deployments failed with `Conflict (CODE: 409)` once it was full. On B1, previews are kept running (Always On) |
| SQL server `flashcardsage-preview-sql` | Shared | Entra-only auth; the `flashcardsage-preview-deploy` identity is its Entra admin (set by `preview-shared.bicep`) |
| Translator `flashcardsage-preview-translator` | Shared | Azure AI Translator on the S1 tier (about $10 per million characters, nothing when unused), since production has the subscription's one free (F0) Translator. Each preview deployment finds it in the resource group, and a preview runs without translation while it doesn't exist |
| Azure AI Foundry `flashcardsage-preview-foundry` | Shared | Makes cards' pictures with its `flux-2-pro` deployment (a few cents a picture, nothing when unused), and suggests new cards with its `gpt-5-mini` deployment (a fraction of a cent a time). Its deployments share the subscription's per-minute quotas for the model with production's, so each is kept small. Each preview deployment finds it in the resource group, and a preview runs without pictures while it doesn't exist |
| Web app `flashcardsage-pr-<N>` | Per PR | Same settings as production minus Application Insights (telemetry is off). The API URL has a random suffix, so take it from the PR comment |
| Database `FlashCardSage-pr-<N>` | Per PR | Serverless, auto-pauses after an hour, is reset to sample flash cards on every deployment (see below), and uses the [SQL free offer](https://learn.microsoft.com/azure/azure-sql/database/free-offer) (production is a paid Basic database that never pauses). The offer covers 10 databases per subscription; if a deployment fails because they're used up, close stale PRs or set `useFreeLimit = false` in `preview.bicepparam` (about $0.25 an hour while active, nothing while paused) |
| Storage account `flashcardsagepr<N><suffix>` | Per PR | Static website and the `card-images` container, deployed exactly like production. Storage account names are unique across Azure, so the name ends with 5 characters derived from the resource group |

The first request after a while can take a minute while the app and database start. Each deployment runs the PR's migrations against its database, then creates the web app's database user from its managed identity's client ID (`.github/scripts/preview-db-user.sql`), so no database users are set up by hand. Previews deploy one at a time across every PR, since several apps starting at once on the shared plan starve each other until App Service gives up on them; the others wait their turn, and a deployment for a commit the PR has since moved on from skips. A running deployment is never cancelled, and closing the PR deletes the preview once one still running for it finishes. The database is recreated empty when a migration script it already ran has been edited, or its last migration run didn't finish (`.github/scripts/preview-migrations.sh`); otherwise it's kept, and scripts added since run against it. Previews have no Google sign-in (Google won't accept their origins), so they use test sign-in instead. Every deployment then deletes the decks and flash cards of the test user **Preview User** (the name the sign-in page suggests), turns their preferences back on, and adds the sample flash cards and decks in `.github/scripts/preview-seed-data.json`, through the API; edit that file to change them. A card with a `"picture"` gets that file from `.github/scripts/preview-pictures`. The pictures were made once by the image generator and committed, so deployments never call it, and the built-in cards get theirs as everywhere else (see "Built-in card pictures"). So each push starts the preview over from the sample data, and anything reviewers changed as Preview User is lost; cards made under other names are kept. The `migrations` tag is carried through each Bicep deployment, which would otherwise replace it. If a preview is still broken, close and reopen the PR.

To preview the templates by hand (needs rights on the `FlashCardSage-Preview` resource group):

```powershell
az deployment group what-if --resource-group FlashCardSage-Preview --template-file infra/preview-shared.bicep --parameters infra/preview-shared.bicepparam

$env:PREVIEW_PR_NUMBER = '1'  # any PR number; what-if doesn't change anything
az deployment group what-if --resource-group FlashCardSage-Preview --template-file infra/preview.bicep --parameters infra/preview.bicepparam
```

Setting up previews for a new environment: create the `FlashCardSage-Preview` resource group, the `flashcardsage-preview-deploy` identity and its grants (see [Identities & Permissions](#identities--permissions)), put the identity's object ID in `preview-shared.bicepparam` (`sqlEntraAdminObjectId`) and its client ID in the `AZURE_PREVIEW_CLIENT_ID` repository variable. The first deployment creates the plan and SQL server.

### Deployment Architecture

| Component | Azure Service | Endpoint |
|-----------|--------------|----------|
| Backend API | Azure App Service (Linux/.NET 10) | `https://flashcardsage-<suffix>.westus2-01.azurewebsites.net` (Azure picks the suffix; it's the `AZURE_BACKEND_URL` variable) |
| Frontend | Azure Storage Account (static website) | `https://flashcardsage.com` (the [custom domain](#custom-domain)); the web endpoint `https://flashcardsage.z22.web.core.windows.net` also works |
| Database | Azure SQL Basic database, 5 DTU and 2 GB, which never pauses (about $5 a month; Entra-only auth) | — |
| Translation | Azure AI Translator `flashcardsage-translator` (free F0 tier: 2 million characters a month) | Called by the API with the key from its app settings |
| Card suggestions | The same Azure AI Foundry resource, with a Global Standard deployment of `gpt-5-mini` (OpenAI), billed per token (a fraction of a cent each time the suggestions are made; they're kept in the database until the user's cards change) | Called by the API with the resource's key from its app settings, through its Azure OpenAI v1 chat completions API (`https://flashcardsage-foundry.openai.azure.com/openai/v1/chat/completions`) |
| Spoken audio | Azure Speech, which is part of the same Azure AI Foundry resource with nothing to deploy, billed per character read (about $15 per million; a phrase is read once and kept, in the `card-images` container like the pictures) | Called by the API with the resource's key from its app settings, through the Speech REST API for the resource's region (`https://westus3.tts.speech.microsoft.com/cognitiveservices/v1`); browsers play the MP3s from the storage account. `westus3` has the standard neural voices but not the HD ones |
| Pictures | Azure AI Foundry `flashcardsage-foundry` in `westus3` with a Global Standard deployment of `FLUX.2-pro` (Black Forest Labs), billed per megapixel (a few cents a picture). The OpenAI image models (`gpt-image-1-mini` and the like) have no quota on this free-tier subscription, which is why it's FLUX. The pictures themselves are in the `card-images` container of the storage account, readable by anyone with a picture's random URL | Called by the API with the key from its app settings, through the resource's Black Forest Labs API (`/providers/blackforestlabs/v1/flux-2-pro`); browsers load the pictures from `https://flashcardsage.blob.core.windows.net/card-images/` |

The image model's deployment takes a slice of the subscription's per-minute quota for the model (`az cognitiveservices usage list -l westus3 --query "[?name.value=='AIServices.GlobalStandard.FLUX.2-pro'].limit"`), shared with the previews' deployment. Setting `deployFoundry` to `false` in `main.bicepparam` (and `preview-shared.bicepparam`) deploys no Foundry resource; the API then answers picture requests with a 503 and the form says pictures aren't available.
| Monitoring | Log Analytics + Application Insights (App Service HTTP/console/app/platform logs and SQL errors, timeouts, blocks, deadlocks and automatic tuning go to the `FlashCardSage` workspace), plus the **FlashCardSage Health** workbook | — |

### Custom Domain

The frontend is served on `flashcardsage.com`, set as `frontendCustomDomain` in `infra/main.bicepparam` (empty serves the storage account's web endpoint instead). The storage account's static website can't serve a custom domain over HTTPS by itself, so Cloudflare proxies the domain to it and serves it over HTTPS. Bicep registers the domain on the storage account, so the static website answers requests for it, and allows it in the API's CORS origins next to the web endpoint, which keeps working. The API stays on its `azurewebsites.net` URL, because the Free (F1) App Service plan doesn't support custom domains.

Before the first deployment with the domain (Azure checks it then, and the deployment fails if it can't), set up the zone in Cloudflare:

| Type | Name | Target | Proxy status |
|------|------|--------|--------------|
| CNAME | `asverify` | `asverify.flashcardsage.blob.core.windows.net` | DNS only |
| CNAME | `@` | `flashcardsage.z22.web.core.windows.net` | Proxied |
| CNAME | `www` | `flashcardsage.com` | Proxied |

- Keep the `asverify` record, since every deployment sends the domain again. Azure verifies the domain through it (`useSubDomainName` in `infra/modules/storage.bicep`), which is also what lets the bare domain work: Azure's docs say only subdomains are supported, but that restriction is about the domain itself needing a CNAME, which Cloudflare's proxy takes care of.
- Under **Rules → Configuration Rules**, a rule for the hostname sets **SSL** to **Full**. The storage account's certificate is for `*.web.core.windows.net`, so **Full (strict)** fails, and **Flexible** connects over HTTP, which the storage account refuses.
- Under **Rules → Redirect Rules**, a rule sends `www.flashcardsage.com` to `https://flashcardsage.com` with the path, so the `www` record never reaches Azure (the storage account only knows the bare domain). A **Cache Rule** for the hostname respects the origin's cache headers, so `index.html` (`no-cache`) is always fresh while the hashed assets are cached.
- **SSL/TLS → Edge Certificates → Always Use HTTPS** is on, since Google sign-in needs HTTPS.
- The Android app needs one more rule. The static website answers a page other than the home page (like `/practice`) with `index.html` but a 404 status, and Chrome closes an Android app whose site answers 404. Under **Rules → Transform Rules → Rewrite URL**, a rule for `http.host eq "flashcardsage.com" and not http.request.uri.path contains "."` rewrites the path to the static value `/index.html` and keeps the query, so every page answers 200 while files (which all have a `.` in their path) are left alone.
- In the Google Cloud console, add `https://flashcardsage.com` to the OAuth client's **Authorized JavaScript origins**, or Google sign-in won't load there.

For another app, the same records work for a subdomain (`asverify.<sub>` and `<sub>`) with `frontendCustomDomain` set to the full name.

### Database Backups

Before running migrations, the `deploy-backend` job exports the database to a BACPAC and uploads it to the private `db-backups` container in the `flashcardsage` storage account. It does this on every deploy, including the daily scheduled run. Files are named `FlashCardSage-<UTC timestamp>-<commit>.bacpac`. A lifecycle management rule deletes backups older than `backupRetentionDays` (30 days, set in `infra/main.bicepparam`). If the backup fails, the migrations don't run.

To restore, import a backup into a **new** database, check it, then point the app at it or swap the names:

```powershell
az storage blob list --auth-mode login --account-name flashcardsage --container-name db-backups --output table
az storage blob download --auth-mode login --account-name flashcardsage --container-name db-backups --name <file>.bacpac --file backup.bacpac
sqlpackage /Action:Import /SourceFile:backup.bacpac /TargetServerName:flashcardsage-sql.database.windows.net /TargetDatabaseName:FlashCardSage-Restored /UniversalAuthentication:True
```

The Azure SQL built-in point-in-time restore (7 days) is still available for restoring to a moment between backups.

### Database Access From Deployments

Both SQL servers' firewalls only let in addresses inside Azure (the `AllowAllWindowsAzureIps` rule), which covers the web apps. The `deploy-backend` and `deploy-preview` jobs also connect from the GitHub runner, for the backup, the migrations and the preview's database user, and GitHub runs some jobs on runners outside Azure. Those fail with `Client with IP address '...' is not allowed to access the server`.

So before those steps, `.github/scripts/sql-firewall.sh` checks whether the runner can connect. If the server turns it away, the script adds a firewall rule for the runner's address, named `github-<job>-<run ID>-<attempt>`, waits for it to take effect, and removes it when the steps are done. A runner inside Azure connects straight away and nothing is changed. The deploy identities' **Contributor** role covers changing the rules.

Signing in is the other thing that differs on those runners. The Database CLI signs in with the job's `az` login wherever it runs, so it also runs the preview's database user script (`--run-script`). `sqlcmd`, which `azure/sql-action` uses, doesn't: it first asks the host's metadata service for a managed identity token, and on a runner outside Azure that request is refused and `sqlcmd` gives up.

A job that's killed before it removes its rule leaves the rule behind. It only lets in that one address, and the server still needs an Entra sign-in. Delete it in the portal or with `az sql server firewall-rule delete`.

### Required GitHub Variables

| Variable | Description |
|----------|-------------|
| `AZURE_CLIENT_ID` | Client ID of the `flashcardsage-deploy` managed identity (for OIDC login) |
| `AZURE_TENANT_ID` | Azure Active Directory tenant ID |
| `AZURE_SUBSCRIPTION_ID` | Azure subscription ID |
| `AZURE_RESOURCE_GROUP` | Azure resource group containing all resources |
| `AZURE_BACKEND_APP_NAME` | Name of the Azure App Service for the backend |
| `AZURE_BACKEND_URL` | Public URL of the backend API (e.g. `https://flashcardsage-<suffix>.westus2-01.azurewebsites.net`) |
| `AZURE_STORAGE_ACCOUNT_NAME` | Name of the Azure Storage Account used to host the frontend static website |
| `GOOGLE_CLIENT_ID` | Client ID of the Google OAuth web client used for sign-in. The infrastructure deployment gives it to the API, and the frontend build embeds it (it isn't secret) |
| `ADMIN_USERS` | Optional, on the `production` environment: comma-separated emails (or `google:<sub>` subjects) of the users who may use the admin pages. The infrastructure deployment gives them to the API as `Admin:Users`. Unset means nobody is an admin |

All other resource names, regions and SKUs live in `infra/main.bicepparam`.

The `infrastructure-what-if` and `deploy-preview` PR jobs (and `preview-cleanup.yml`) don't use the `production` environment, so they only see **repository-level** variables. Define these at repository level (the environment can keep its own copies):

| Variable | Description |
|----------|-------------|
| `AZURE_WHATIF_CLIENT_ID` | Client ID of the read-only managed identity used for PR what-if previews |
| `AZURE_PREVIEW_CLIENT_ID` | Client ID of the `flashcardsage-preview-deploy` managed identity that deploys and deletes PR preview environments |
| `AZURE_TENANT_ID` | Azure Active Directory tenant ID |
| `AZURE_SUBSCRIPTION_ID` | Azure subscription ID |
| `AZURE_RESOURCE_GROUP` | Azure resource group containing all resources |

The what-if identity is a user-assigned managed identity with a federated credential for this repository's `pull_request` tokens and a custom role on the resource group limited to `*/read`, `Microsoft.Resources/deployments/validate/action`, `Microsoft.Resources/deployments/whatIf/action` and `Microsoft.Resources/deployments/write` (needed for nested module deployments; it can't write any resource).

### Required GitHub Secrets

| Secret | Description |
|--------|-------------|
| `AZURE_SQL_CONNECTION_STRING` | SQL Server connection string used at runtime and for migrations (applied to the App Service by the Bicep deployment) |
| `FLASHCARDSAGE_SERVICE_TOKEN` | Secret token (at least 32 characters) that signs in as the service user. The infrastructure deployment gives it to the API, and the production smoke tests and the Generate Load workflow send it. Store it in the `production` environment |
| `SLACK_WEBHOOK_URL` | Optional. Slack incoming webhook URL that alerts post to. Without it, alerts only go to email and the Azure mobile app |
| `CLAUDE_CODE_OAUTH_TOKEN` | Claude Code OAuth token (from `claude setup-token`) used by the CI failure and alert investigation workflows |
| `ALERT_INVESTIGATION_TOKEN` | Optional. Fine-grained personal access token for this repository only, with **Actions: Read and write**. The infrastructure deployment gives it to the Slack Logic App, which uses it to start the alert investigation workflow. Without it (or `SLACK_WEBHOOK_URL`), alerts aren't investigated |
| `AUTOMERGE_TOKEN` | Personal access token with write access to contents and pull requests. The Dependabot workflows use it to comment, the Auto-update PRs workflow uses it to merge main into PRs with auto-merge enabled (so CI runs on them), and the CI failure investigation workflow uses it to push fix branches and open PRs (so CI runs on them). Save it as both an Actions secret and a Dependabot secret |
| `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD` | The Android app's upload key (the keystore file as base64, its password, and the key's alias and password), which the Android workflow signs the bundle for Google Play with (see [Android app](#android-app)). Store them in the `production` environment |
| `TS_COMPAT_PR_TOKEN` | Fine-grained personal access token for this repository with Contents, Pull requests and Workflows read/write, used by the nightly TypeScript/ESLint compatibility, Pkcs pin check and Android overrides check workflows to open PRs that delete a workflow file |

### CI Failure Investigation

When CI fails on a pull request, `.github/workflows/ci-failure-investigation.yml` runs Claude Code to investigate. If a code change fixes the failure, Claude opens a separate PR from a `claude/ci-fix/` branch, based on the failing PR's branch, and never pushes to the failing branch itself. Either way, it comments on the failing PR with the root cause and what it did. It skips fork PRs, Dependabot PRs and its own `claude/ci-fix/` PRs. CI runs on pull requests into any branch, so the stacked fix PRs are checked too.

### Alert Investigation

When an alert fires (not when it resolves) or a budget alert is sent, the **FlashCardSage-SlackAlerts** Logic App posts the alert to Slack, adds a note that Claude is investigating, and starts `.github/workflows/alert-investigation.yml` with the alert payload. Claude Code reads the alert rule in `infra/modules/alerts.bicep`, queries Application Insights, Log Analytics, metrics, the activity log, resource health and costs, and checks recent deployments and Generate Load runs. It then posts a follow-up in the same channel with its verdict: for a real problem, the steps to fix it; for a false positive, the change to the rule (threshold, window, filter or query) that would stop it firing falsely. If Claude can't finish, or the Logic App can't start the workflow (for example because the token expired), Slack gets a message saying so.

Claude only has read access: the `flashcardsage-alert-investigator` identity can't change Azure resources, and its GitHub token can only read the repository. It never sees the Slack webhook either: it uploads its findings as an artifact, and a separate job on a fresh runner posts them. The Logic App hides its HTTP actions' inputs (the webhook URL and GitHub token) from its run history.

To set it up:

1. Create the `flashcardsage-alert-investigator` identity and its roles (see [Identities & Permissions](#identities--permissions)); `infra/Setup-Environment.ps1` does this.
2. Create a GitHub environment named `alert-investigation`, restrict its deployment branches to `main`, and add the `AZURE_ALERT_INVESTIGATOR_CLIENT_ID` variable to it (the script does this too). The workflow also uses the repository-level `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` and `AZURE_RESOURCE_GROUP` variables.
3. Save a fine-grained personal access token as the `ALERT_INVESTIGATION_TOKEN` secret (see [Required GitHub Secrets](#required-github-secrets)), and renew it before it expires. The next deployment adds it to the Logic App.

To try it, choose **Test** on the **FlashCardSage-Alerts** action group, or run **Alert Investigation** from the Actions tab and paste an alert payload, such as the trigger body of a Logic App run.

### Environment

The workflow uses the `production` GitHub Environment for all deployments. Configure the `production` environment in your repository settings to enable approval gates and environment-specific secrets, and restrict its deployment branches to `main` so pull requests can't use its credentials or secrets.

## Android app

The Android app (`com.flashcardsage.app`) is a [Trusted Web Activity](https://developer.chrome.com/docs/android/trusted-web-activity): a small app that opens `https://flashcardsage.com` full-screen in Chrome. Everything it shows is the site, so sign-in, offline practice and every deployment of the frontend work in it with no new release. The app itself only needs a new release when its name, icon, colors or start page change.

The site knows it's in the app from the page's referrer, which Chrome sets to `android-app://com.flashcardsage.app` when the app opens it (`frontend/src/lib/appClient.ts`). The frontend names its client, `web` or `android`, in an `X-FlashCardSage-Client` header on every API request, and the API keeps when each user was last seen on each (`Users.LastSeenOnWebAt` and `LastSeenInAndroidAppAt`), which the admin pages show. Requests without the header, such as an AI assistant's, count for neither.

- `android/twa-manifest.json` describes the app. `npm run generate` in `android/` makes the Android project from it in `android/project` (not committed) with [Bubblewrap](https://github.com/GoogleChromeLabs/bubblewrap)'s generator, taking the icons from `frontend/public`. The `overrides` in `android/package.json` move packages Bubblewrap brings in past versions with known vulnerabilities, and the nightly Android overrides check workflow opens a PR that removes them once they're no longer needed.
- `.github/workflows/android.yml` builds a debug APK on pull requests that change `android/`. Run by hand (**Actions → Android → Run workflow**, with a version code higher than the last upload), it builds the bundle (`.aab`), signs it with the upload key and attaches it to the run, to upload in the Play Console.
- `frontend/public/.well-known/assetlinks.json` is what lets the app show the site without a browser bar. It lists the SHA-256 fingerprints of the keys the app may be signed with: the upload key (for builds installed by hand) and Google Play's app signing key (**Play Console → Test and release → App integrity**), which signs what users install.
- Chrome closes the app if a page of the site answers 404, so the Cloudflare rewrite rule in [Custom Domain](#custom-domain) has to stay. The workflow checks the start page before it builds a release.

To make the upload key (once; keep a backup, since Play only accepts bundles signed with it):

```bash
keytool -genkeypair -v -keystore upload.keystore -alias upload -keyalg RSA -keysize 2048 -validity 10000
keytool -list -v -keystore upload.keystore -alias upload   # shows the SHA-256 fingerprint for assetlinks.json
base64 -w0 upload.keystore                                  # the value of ANDROID_KEYSTORE_BASE64
```

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines on how to get started.

Use the provided templates when opening issues or pull requests:

- [Bug Report](https://github.com/dylan-smith/FlashCardSage/issues/new?template=bug_report.md)
- [Feature Request](https://github.com/dylan-smith/FlashCardSage/issues/new?template=feature_request.md)
- [Enhancement](https://github.com/dylan-smith/FlashCardSage/issues/new?template=enhancement.md)

Pull requests should follow the [PR template](./.github/PULL_REQUEST_TEMPLATE.md) checklist before requesting review.

## Security

To report a security vulnerability, see [SECURITY.md](SECURITY.md).

## License

This project is licensed under the GNU Affero General Public License v3.0. See [LICENSE](LICENSE) for details.
