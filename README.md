# Refit + Keycloak

A small .NET 10 API that does two things most backends need: it accepts only access tokens issued for it by
[Keycloak](https://www.keycloak.org), and it calls an external HTTP API through a typed
[Refit](https://github.com/reactiveui/refit) client without letting that API's failures become its own.

The Keycloak realm is in the repository, so the whole flow runs locally with no manual setup.

## How it works

```mermaid
sequenceDiagram
    participant C as Client
    participant K as Keycloak
    participant A as This API
    participant P as External API
    C->>K: client id and secret
    K-->>C: access token (JWT)
    C->>A: GET /secure with the token
    A->>K: signing keys (cached)
    A-->>C: 200, or 401 if any check fails
    C->>A: GET /posts
    A->>P: GET /posts (Refit)
    A-->>C: 200, or 502 / 504 if it fails
```

| Endpoint | Access | What it does |
|---|---|---|
| `GET /secure` | Valid Keycloak token | Returns the subject and client of the token |
| `GET /posts` | Public | Reads posts from [JSONPlaceholder](https://jsonplaceholder.typicode.com) through Refit |
| `GET /health` | Public | Liveness |
| `GET /` | Public, Development only | Swagger UI |

### What is rejected, and how

| Situation | Response |
|---|---|
| No token, or an expired one | 401 |
| Token signed by another key, or issued by another realm | 401 |
| Token issued for another API (`aud` does not match) | 401 |
| External API returns an error, an unreadable body, or is unreachable | 502 |
| External API does not answer in time | 504 |

Each row is covered by a test. Errors are returned as Problem Details, and the cause goes only to the log.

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

```json
{ "subject": "b3542b22-bf35-4b4e-9f8c-232c5cecaf98", "client": "api-client" }
```

Without the token, the same request returns `401 Unauthorized`. Tokens from this realm last five minutes.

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
others sign their own tokens and replace the external API, so they are fast and do not depend on the network.

## Engineering decisions

- **The audience is checked, so the realm needs an audience mapper.** By default Keycloak issues `aud: account`, and any
  client of the realm could call the API if the check were turned off. The imported realm adds `api-client` to the token.
- **Signing keys are only fetched over HTTPS**, except in Development. Over plain HTTP, someone on the network could
  replace the keys and forge tokens.
- **A failing dependency is not a 500.** 502 and 504 tell whoever is on call that the problem is in the external API, not
  in this one.
- **Refit stays inside Infrastructure.** Callers see `IPostService` and one exception type, so changing the HTTP client
  does not reach them.

## Troubleshooting

- **401 on `/secure`:** decode the token and compare `iss` with `Keycloak__Authority` and `aud` with `Keycloak__Audience`.
- **The realm was not imported:** Keycloak only imports a realm that does not exist yet. Run `docker compose down` and
  start it again.

## License

[MIT](LICENSE)
