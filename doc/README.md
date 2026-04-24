# Snippets – Dokumentations-Index

Sammlung von wiederverwendbaren ASP.NET Core Snippets aus verschiedenen Projekten (GearNexus, Herkules). Die Snippets in `/src` werden hier thematisch erschlossen.

> Die Snippets selbst werden nicht verändert – sie stammen aus laufenden Projekten.

---

## Themen

| Thema | Beschreibung | Dokument |
|---|---|---|
| **Server-Sent Events (SSE)** | Echtzeit-Push via `text/event-stream`, Fan-out über `System.Threading.Channels`, Heartbeat, Proxy-Kompatibilität | [sse-server-sent-events.md](sse-server-sent-events.md) |
| **Cookie + API Key Authorization** | Zwei parallele Auth-Schemata, SHA-256 Key-Hashing, LDAP-Login, Security-Stamp-Validierung, Permissions, Admin-Bootstrap | [auth-cookie-apikey.md](auth-cookie-apikey.md) |
| **FluentResults Backend→Frontend** | Fehler-Pipeline über alle Schichten: `ToWebResult()`, `ErrorResponse`-DTOs, `ErrorJsonConverter`, `TaskExtensions.ToResult()` | [fluent-results-pipeline.md](fluent-results-pipeline.md) |
| **CQRS Pipeline Behaviours** | Validation, UnhandledException, Performance, Logging und DB-Audit als MediatR-style `IPipelineBehavior` | [cqrs-pipeline-behaviours.md](cqrs-pipeline-behaviours.md) |
| **Swagger / OpenAPI** | Auth-Markierung, Enum-als-Strings, AsParameters-XML-Kommentare, Build-Datum + Badge-Einbettung | [swagger-openapi.md](swagger-openapi.md) |
| **API Request Logging** | Request/Response in DB loggen, Pfad-/Datei-Exclude mit Wildcards, Fluent-Builder, IMiddleware-Pattern | [api-logging-middleware.md](api-logging-middleware.md) |
| **IEndpoint Pattern** | Minimal-API-Endpunkte per Reflection auto-registrieren, Scoped-DI, eingebettete statische Dateien | [iendpoint-pattern.md](iendpoint-pattern.md) |
| **Pagination + Sorting** | `IPagination`, `ISortOrder<T>`, `PaginatedList<T>`, `ToPaginatedListAsync()`, API↔Application-Enum-Mapping | [pagination-sorting.md](pagination-sorting.md) |
| **SVG Badges** | Serverseitig generierte Status-Badges (shields.io-Stil), Single- und Multi-Badge, Swagger-Einbettung | [svg-badges.md](svg-badges.md) |
| **Simulation Mode** | `X-Simulation`-Header-Middleware, `ISimulation`/`ISimulationManager`-Trennung, Swagger-Integration | [simulation-mode.md](simulation-mode.md) |
| **Exception Handling Middleware** | Globaler Exception-Handler, standardisiertes ErrorResponse-Format, konsistent mit FluentResults | [exception-handling-middleware.md](exception-handling-middleware.md) |
| **NSwag Client SDK** | `partial`-Klassen-Extension, typisierte `HerkulesApiException`, `TaskExtensions.ToResult()`, URI-Validation | [nswag-client-sdk.md](nswag-client-sdk.md) |

---

## Quell-Verzeichnisse

```
src/
├── API/
│   ├── Auth/               → ApiKey-Authentication-Handler
│   ├── Common/             → Error-DTOs, ResultExtensions, SecurityStampValidator, Badges, Swagger-Filter
│   ├── Endpoints/          → IEndpoint-Interface + DI, SSE-Endpunkt
│   └── Middlewares/        → ApiLogging, ExceptionHandling, SimulationHeader, Swagger-Filter
├── Application/
│   ├── Behaviours/         → CQRS Pipeline Behaviours
│   └── Common/             → PaginatedList, SortOrder, ErrorJsonConverter, CqrsJsonSerializerOptions
├── Infrastructure/
│   ├── Auth/               → ApiKeyStore, LdapService, UserManagementService, Permissions
│   └── Services/           → DeviationChangeNotifier (SSE-Fan-out)
└── Clients/                → NSwag SDK-Klassen, ErrorResponse-DTOs, TaskExtensions
```

---

## Schnell-Referenz: Abhängigkeiten zwischen Themen

- **SSE** verwendet `IEndpoint` (Registrierung) und `DeviationChangeNotifier` (Fan-out)
- **FluentResults-Pipeline** wird von **CQRS Behaviours**, **Exception Handling** und **NSwag Client SDK** verwendet
- **Auth** integriert sich in **Swagger** via `AuthorizeCheckOperationFilter`
- **Swagger** zeigt **SVG Badges** und **Simulation Mode** in der API-Beschreibung
- **API Logging** und **CQRS Logging** nutzen beide das **Simulation Mode**-Interface (`ISimulation`)
