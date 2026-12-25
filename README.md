# Refit + Keycloak

A small .NET 10 API that shows two integrations done with care: validating access tokens issued by Keycloak, and
calling an external HTTP API through a typed Refit client.

## Overview

| Endpoint | Access | What it does |
|---|---|---|
| `GET /posts` | Public | Reads posts from [JSONPlaceholder](https://jsonplaceholder.typicode.com) through Refit |
| `GET /secure` | Valid Keycloak token | Returns the subject and client of the token |
| `GET /health` | Public | Liveness |
| `GET /` | Public, Development only | Swagger UI |

## Architecture

| Project | Responsibility | References |
|---|---|---|
| `Refit-Keycloak.Domain` | The `Post` entity | None |
| `Refit-Keycloak.Application` | The `IPostService` contract and the error it can raise | Domain |
| `Refit-Keycloak.Infrastructure` | Refit client, its error translation, and token validation | Application |
| `Refit-Keycloak.Api` | Endpoints, error responses and composition | Application, Infrastructure |
| `Refit-Keycloak.Tests` | Tests over HTTP, against the whole API | Api |

## Technology stack

.NET 10, ASP.NET Core Minimal APIs, Refit, Keycloak 26, Swashbuckle, xUnit and Testcontainers.

## Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker.

1. Create `.env` and choose the two values in it:

   ```bash
   cp .env.example .env
   ```

2. Start Keycloak. It imports the `dev` realm from [`keycloak/realm-dev.json`](keycloak/realm-dev.json), with the
   `api-client` client already configured:

   ```bash
   docker compose up -d
   ```

3. Run the API and open <http://localhost:5201>:

   ```bash
   dotnet run --project Refit-Keycloak.Api
   ```

### Calling the protected endpoint

Request a token with the client credentials flow, using the `API_CLIENT_SECRET` from your `.env`:

```bash
curl http://localhost:8080/realms/dev/protocol/openid-connect/token \
  -d grant_type=client_credentials -d client_id=api-client -d client_secret=<API_CLIENT_SECRET>
```

Then send the returned `access_token`:

```bash
curl http://localhost:5201/secure -H "Authorization: Bearer <access_token>"
```

## Configuration

Settings come from `appsettings.json` or environment variables (`Section__Key`). The API does not start if a required
one is missing.

| Setting | Default | |
|---|---|---|
| `Keycloak__Authority` | Required | Realm URL. Tokens must have it as issuer |
| `Keycloak__Audience` | Required | Value the token must carry in `aud` |
| `Keycloak__RequireHttpsMetadata` | `true` | `false` only in Development, for the local Keycloak |
| `ExternalApi__BaseUrl` | JSONPlaceholder | Base address of the Refit client |
| `ExternalApi__Timeout` | `00:00:10` | Limit for each call |

## Testing

```bash
dotnet test RefitKeycloak.slnx
```

Docker must be running: one test starts a real Keycloak, imports the realm and checks that its token is accepted. The
others cover missing, expired and forged tokens, tokens for another audience or realm, and failures of the external API.

## Engineering decisions

- **The audience is checked, so the realm needs an audience mapper.** By default Keycloak issues `aud: account`, and any
  client of the realm could call the API if the check were turned off. The imported realm adds `api-client` to the token.
- **Signing keys are only fetched over HTTPS**, except in Development. Over plain HTTP, someone on the network could
  replace the keys and forge tokens.
- **A failing dependency is not a 500.** The external API failing returns 502, and not answering in time returns 504, both
  as Problem Details. The cause goes to the log and never to the response.
- **Refit stays inside Infrastructure.** Callers see `IPostService` and one exception type, so changing the HTTP client
  does not reach them.

## Troubleshooting

- **401 on `/secure`:** decode the token and compare `iss` with `Keycloak__Authority` and `aud` with `Keycloak__Audience`.
- **The realm was not imported:** Keycloak only imports a realm that does not exist yet. Run `docker compose down` and
  start it again.

## License

[MIT](LICENSE)
