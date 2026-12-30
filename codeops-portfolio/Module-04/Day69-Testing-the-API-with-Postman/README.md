# AddisEats.Api (Day 70): Final Project Release

This project is the final release of my Addis Eats REST API training project. It brings together the backend development, authentication, authorization, middleware, logging, background jobs, concurrency handling, API documentation, and automated testing completed throughout the training.

This README documents the API design, route table, error catalogue, implementation decisions, and final verification results. The project is a completed training project, not a production-ready deployment.

## Run it
```
cd AddisEats.Api
dotnet watch run --launch-profile http
```
Then open `/swagger` to browse the API. Swagger's "Try it out" cannot send a bearer token, so to call protected endpoints use `AddisEats.Api/AddisEats.Api.http` (send the `login...` requests first) or the Postman collection in `AddisEats.Api/docs/`.

Seeded logins (development only, password `Passw0rd!`):

| Phone | Role | Notes |
|---|---|---|
| 0911000001 | Customer | Almaz, owns order 1 |
| 0911000002 | Customer | Dawit, owns order 2 |
| 0911100001 | Restaurant | owns restaurant 1, verified |
| 0911100003 | Restaurant | owns restaurant 3, not verified |
| 0911200001 | Courier | |

## Older days
- [Day 58: validation and error handling](AddisEats.Api/docs/day58-validation-and-errors.md)
- [Day 59: middleware and the request pipeline](AddisEats.Api/docs/day59-middleware.md)
- [Day 60: logging and API documentation](AddisEats.Api/docs/day60-logging-and-documentation.md)
- [Day 61: authentication (JWT)](AddisEats.Api/docs/day61-authentication.md)

## What changed since Day 60
- **Day 61, authentication.** New `auth` endpoints (register, login, refresh, logout). Passwords are hashed with `PasswordHasher`. Access token: JWT, 15 minutes. Refresh token: opaque, 14 days, rotated on every use. All four token validations are on. The signing key moved to user secrets on Day 63.
- **Day 62, authorization.** Every endpoint needs a token unless it is marked `[AllowAnonymous]` (FallbackPolicy). Roles on orders and menu creation, the `VerifiedRestaurant` policy (role + claim), and resource-based checks so a customer or restaurant can only touch its own orders. The permission matrix is at the end of this file.
- **Swagger and `docs/openapi.json`** were regenerated and now include the auth endpoints and the 401 and 403 responses.
- The Day 60 exercise notes moved to [docs/day60-logging-and-documentation.md](AddisEats.Api/docs/day60-logging-and-documentation.md). They describe the API before authentication existed.
- The Day 61 notes (token design, refresh rules) moved to [docs/day61-authentication.md](AddisEats.Api/docs/day61-authentication.md).

## Route table

All paths are versioned under `/api/v1`. The failure column lists every status an endpoint can return, and every one is also documented in Swagger with its body type (`docs/openapi.json`). The error codes are in the catalogue below.

- **400** appears on every controller action, because an unknown query parameter is rejected everywhere.
- **500** appears on every controller action, because the exception middleware can answer any of them.
- **415** appears on every action that reads a JSON body.
- The `/admin` route is a middleware branch, not a controller, so it is in this table and not in Swagger. It uses an API key (Day 59), not a token.

| # | Method | Path | Who | Success | Failure |
|---|--------|------|-----|---------|---------|
| 1 | GET | `/api/v1/restaurants` | Anyone | 200 | 400, 500 |
| 2 | GET | `/api/v1/restaurants/{id}` | Anyone | 200 | 400, 404, 500 |
| 3 | GET | `/api/v1/restaurants/{id}/menu` | Anyone | 200 | 400, 404, 500 |
| 4 | GET | `/api/v1/menu-items` | Anyone | 200 | 400, 500 |
| 5 | GET | `/api/v1/menu-items/{id}` | Anyone | 200 | 400, 404, 500 |
| 6 | POST | `/api/v1/menu-items` | Verified restaurant, own restaurant only | 201 | 400, 401, 403, 415, 500 |
| 7 | POST | `/api/v1/orders` | Customer | 201 | 400, 401, 403, 404, 409, 415, 422, 500 |
| 8 | GET | `/api/v1/orders/{id}` | The customer who owns it, or its restaurant | 200 | 400, 401, 403, 404, 500 |
| 9 | PATCH | `/api/v1/orders/{id}/status` | Its restaurant | 200 | 400, 401, 403, 404, 409, 415, 500 |
| 10 | DELETE | `/api/v1/orders/{id}` | The customer who owns it, or its restaurant | 204 | 400, 401, 403, 404, 409, 500 |
| 11 | GET | `/admin/stats` | API key (`X-Api-Key`) | 200 | 401 |
| 12 | POST | `/api/v1/auth/register` | Anyone | 201 | 400, 409, 415, 500 |
| 13 | POST | `/api/v1/auth/login` | Anyone | 200 | 400, 401, 415, 500 |
| 14 | POST | `/api/v1/auth/refresh` | Anyone with a refresh token | 200 | 400, 401, 415, 500 |
| 15 | POST | `/api/v1/auth/logout` | Anyone with a refresh token | 204 | 400, 415, 500 |

## Status code rules
- **200** a read succeeded, or an update returned the changed resource. An empty collection is still a 200 with an empty `data` array.
- **201** a resource was created, always with a `Location` header (`CreatedAtAction`).
- **204** it worked and there is nothing to say: no body at all (cancelling an order).
- **400** the request could not be understood (malformed body, bad type, bad paging, unknown parameter).
- **401** no valid token (missing, expired, bad signature, wrong issuer or audience), or a wrong login or refresh token. The client refreshes the token or logs in again.
- **403** a valid token that is not allowed to do this (wrong role, or someone else's order or restaurant). The client shows a message and does not retry.
- **404** that resource does not exist.
- **409** the request is fine but clashes with the current state (closed restaurant, a move the order cannot make).
- **422** the request is well formed but breaks a business rule (a quantity of 0, an item that is not on that restaurant's menu).
- **500** our code threw and nobody caught it. Never returned for input the caller got wrong.

## Identifiers and filters

An identifier selects one thing, so it belongs in the path. A filter changes which subset comes back, so it belongs in the query string.

| Segment | Kind | Where it lives |
|---|---|---|
| `/api/v1` | version prefix | path |
| `restaurants`, `menu-items`, `orders` | collection (plural noun) | path |
| `{id}` | identifier | path, constrained with `:int` |
| `menu` in `restaurants/{id}/menu` | sub-resource of a restaurant | path |
| `status` in `orders/{id}/status` | sub-resource of an order | path |
| `area`, `areas`, `maxFeeEtb`, `category`, `maxPrice` | filters | query string |
| `page`, `limit` | paging controls | query string |

What I changed:
1. `/api/v1/menu` became `/api/v1/menu-items`, so the collection is a plural, hyphenated noun like the others.
2. Nothing else needed moving: no identifier is passed in the query string, and no filter is in the path (`/restaurants?area=Bole`, not `/restaurants/bole`).
3. The deepest path is two levels (`restaurants/{id}/menu`). Reaching one restaurant's items another way would use a filter on `/menu-items`, not a longer path.

## Verbs in paths

I scanned every route for create, get, update, list, fetch, do, cancel and lookup. The final route table has **no verb in any path**. Two operations tempted one, so here is each written three ways.

**Cancelling an order**

| Way | Route | Verdict |
|---|---|---|
| 1. Use the method that already exists | `DELETE /api/v1/orders/91` | chosen |
| 2. Model the state as a sub-resource | `PATCH /api/v1/orders/91/status` with `{ "status": "Cancelled" }` | works, but gives two ways to cancel |
| 3. Model the event as a resource | `POST /api/v1/orders/91/cancellations` | useful only if cancellations need a stored reason |

Chosen: way 1. DELETE exists for this, it is idempotent (cancelling twice is not an error), and it gives the API its 204. `PATCH` moves an order forward only, so there is exactly one way to cancel.

**Finding a restaurant by name** (the `lookup` routes from the Day 56 experiment, now removed)

| Way | Route | Verdict |
|---|---|---|
| 1. A filter | `GET /api/v1/restaurants?name=yod` | chosen |
| 2. An identifier | `GET /api/v1/restaurants/yod-abyssinia` | needs a unique slug |
| 3. A named verb | `GET /api/v1/restaurants/search?q=yod` | last resort |

Chosen: way 1. Finding is filtering a collection, and a filter in the query string keeps the path a noun.

No named-verb route remains. Login, which resists this, is `POST /api/v1/auth/login` (Day 61). Logging in is an action, so it is a POST under an `auth` noun group, as are `register`, `refresh` and `logout`.

## Error catalogue

Every failure the API can produce is listed here once. The code is for machines (a frontend switches on `code`); the message is for people.

| Code | Status | When | Message to the client |
|---|---|---|---|
| `VALIDATION_FAILED` | 400 | A field is missing or malformed, or the body cannot be parsed | Names the field and the rule |
| `INVALID_PAGING` | 400 | `page` is below 1, or `limit` is outside 1 to 50 | page must be 1 or more, and limit must be between 1 and 50 |
| `UNKNOWN_PARAMETER` | 400 | The query string has a parameter the endpoint does not accept | Names the unknown parameter and lists the accepted ones |
| `RESTAURANT_NOT_FOUND` | 404 | The restaurant id does not exist | The restaurant was not found |
| `MENU_ITEM_NOT_FOUND` | 404 | The menu item id does not exist | The menu item was not found |
| `ORDER_NOT_FOUND` | 404 | The order id does not exist | The order was not found |
| `RESTAURANT_CLOSED` | 409 | Ordering from a closed restaurant | This restaurant is closed |
| `ORDER_STATUS_CONFLICT` | 409 | The move is not allowed from the order's current status | An order that is X cannot move to Y |
| `ORDER_ALREADY_DELIVERED` | 409 | Cancelling a delivered order | This order cannot be cancelled |
| `AMOUNT_INVALID` | 422 | The order total (items plus delivery) is below the minimum order of 150 ETB | The order total must be at least 150.00 ETB |
| `ITEM_NOT_ON_MENU` | 422 | The menu item does not belong to that restaurant | That item is not on this restaurant's menu |
| `UNAUTHENTICATED` | 401 | The `/admin` API key is missing or wrong | A valid X-Api-Key header is required |
| `INTERNAL_ERROR` | 500 | An unhandled exception, caught by the exception middleware | Something went wrong on our side |

### One error shape
Every error body is a ProblemDetails (RFC 7807) with an extra `code` field:

```json
{
  "type": "https://addiseats.et/errors/restaurant-not-found",
  "title": "The restaurant was not found.",
  "status": 404,
  "detail": "Restaurant 9999 does not exist.",
  "instance": "/api/v1/restaurants/9999",
  "code": "RESTAURANT_NOT_FOUND",
  "traceId": "0HNB2K3M5L9QD:00000001"
}
```

Validation errors add an `errors` object that lists every bad field at once, so a frontend can attach each message to a form field. Every error carries a `traceId`. No error body ever contains a stack trace or an exception message.

### 401 and 403 (Days 61 and 62)
- A **401 from the bearer middleware** (no token, expired, bad signature, wrong issuer or audience) has an empty body. The client refreshes its token or logs in again.
- A **401 from login or refresh** is a ProblemDetails: "Invalid credentials or token." It never says whether the phone number exists.
- A **409 from register** means the phone number is already registered.
- A **403** means the token is valid but not allowed: a wrong role, an unverified restaurant, or someone else's order. Permission failures always use `Forbid()`, never 401, so a client never loops refreshing a token.
- A missing order is a 404 before any ownership check, so a stranger can tell an order id does not exist but cannot read an order that does.
- These responses do not carry a catalogue `code` yet.
### 400 or 422
400 means the request could not be parsed or is malformed. 422 means it parsed cleanly but breaks a business rule. This rule holds on every endpoint.

## Status codes for four scenarios

| Scenario | Status | Justification |
|---|---|---|
| A search that returns no rows | 200 with `"data": []` | The request succeeded and found nothing. A 404 would claim the endpoint does not exist, and 204 means no body at all. |
| Cancelling an order that was already delivered | 409 `ORDER_ALREADY_DELIVERED` | The request is valid but conflicts with the order's current state. |
| A request with a negative ETB total | 422 `AMOUNT_INVALID` | The body parsed cleanly but breaks a business rule (a total must be above zero). |
| A valid token belonging to a courier who tries to edit a menu | 403 | The caller is known (so not 401), but is not allowed to do this. |

## REST, GraphQL or gRPC

| Scenario | Choice | Why |
|---|---|---|
| A public mobile API | REST | Every client, from our own app to a partner's website, can call plain HTTP and JSON, and responses can be cached and documented in Swagger. Paging and a `fields` parameter already save mobile data without adding a new query language. |
| An internal service-to-service call | gRPC | Both ends are ours, so the compact binary format and the strongly typed contract generated from a `.proto` file are an advantage and browser support does not matter. It is faster than JSON and supports streaming. |
| A dashboard that needs six resources on one screen | GraphQL | One query can ask for exactly the six resources and fields the screen shows, instead of six round trips that each return more than is needed. The extra complexity is acceptable for one read-heavy internal screen. |

## Unknown query parameters: rejected

Decision: **reject**. A query parameter an endpoint does not declare returns `400 UNKNOWN_PARAMETER`, and the message names the unknown parameter and lists the accepted ones. Ignoring it would be friendlier, but a typo such as `?aera=Bole` would then silently return all 32 restaurants and the client developer would never learn why the filter did nothing.

It is one global filter (`RejectUnknownQueryParametersFilter`), so the same convention holds on `/restaurants`, `/menu-items` and `/orders`: each action accepts exactly the query parameters it declares. A path value such as `id` is not a query parameter, so `?id=1` on `/restaurants/1` is rejected too.


## Validation layers

Each layer is cheaper than the next and rejects a different kind of wrong. A rule lives in exactly one layer.

| Layer | Asks | Failure | In this API |
|---|---|---|---|
| 1. Route constraint | Could this URL ever be valid? | 404 | `{id:int}` rejects `/orders/abc` |
| 2. Model binding | Can the text become the declared type? | 400 `VALIDATION_FAILED` | `"restaurantId": "one"` |
| 3. Data annotations | Is each field within its rules? | 400 `VALIDATION_FAILED`, every bad field at once | attributes on the request types |
| 4. Business rules | Is this acceptable right now? | 404, 409 or 422 | the service returns a `Result` |
| 5. Database constraints | The last defence | | Module 5 |

## Logging policy

Six rules, decided once and applied by every service.

1. **Templates, never concatenation.** Every log call uses named placeholders (`"Order {OrderId} placed"`). No `$` strings and no `+`, so logs can be searched by field and not only read.
2. **One line per request**, written by `RequestTimingMiddleware`: method, path, status and duration. Services do not log entry and exit.
3. **Business events at Information.** An order placed, moved or cancelled is countable later.
4. **Rejections at Information.** A validation or business-rule failure is normal traffic: the API is working. Only the catalogue code is logged.
5. **No personal data, ever.** No full phone numbers, addresses, tokens, API keys, connection strings or request bodies. Log the area and the ids.
6. **Every line carries the correlation id.** It is added by the scope in `CorrelationIdMiddleware`. No service adds it itself.

| Event | Level | Why |
|---|---|---|
| A request completed | Information | One line per request |
| An order was placed, moved or cancelled | Information | A business event |
| A request took over one second | Warning | Not broken, but worth investigating |
| Validation or a business rule rejected a request | Information | Normal traffic |
| A dependency was unreachable and a customer suffered | Error | Added when payments and a database exist |
| An unhandled exception | Error | From the exception middleware |
| A delivery fee was computed | Debug | Detail for development only |

## Day 62: authorization and the permission matrix

Auth endpoints (register, login, refresh, logout) and all GET browse endpoints are anonymous on purpose. Everything else needs a token (FallbackPolicy). 401 = no valid token, 403 = valid token, not allowed. A missing order is a 404 before any ownership check.

| Operation | Anonymous | Customer | Restaurant | Courier |
|---|---|---|---|---|
| Browse restaurants and menu items | Yes | Yes | Yes | Yes |
| Place an order | No | Yes | No | No |
| Read an order | No | Own only | Own restaurant | No (no assignment field yet) |
| Cancel an order | No | Own only | Own restaurant | No |
| Update order status | No | No | Own restaurant | No (no assignment field yet) |
| Create a menu item | No | No | Own restaurant, verified only | No |
| /admin/stats | API key | API key | API key | API key |

Enforced by: `[Authorize(Roles)]`, the `VerifiedRestaurant` policy (role + `verified` claim), resource handlers `OrderCustomerHandler` and `OrderRestaurantHandler` (via `[OrderAccess]`), and `[OwnsRestaurant]` on menu creation.
Courier "assigned only" cells are No until orders have a courier assignment (Module 5).

## Postman (Day 62)

`AddisEats.Api/docs/openapi.json` was regenerated for Day 62 and imported into a new collection. The import carries no security information, so the collection is set up by hand:

1. Collection variables: `baseUrl`, `accessToken`, `refreshToken`.
2. Collection authorization: Bearer token `{{accessToken}}`, inherited by every request. The four `auth` requests are set to No Auth.
3. `login` and `refresh` have a post-response script that stores both tokens in the collection variables.

The exported collection is `AddisEats.Api/docs/addiseats.postman_collection.json` (it contains no tokens).

| Request, as this user | Status |
|---|---|
| Almaz reads order 1 | 200 |
| No token | 401 |
| Dawit reads order 1 | 403 |
| Restaurant 1 reads order 1 | 200 |
| Restaurant 1 reads order 2 | 403 |
| Courier creates a menu item | 403 |
| Refresh, then replay the old refresh token | 200, then 401 |
| Logout | 204 |

![Swagger, grouped by tag, with the Auth group](AddisEats.Api/docs/swagger-day62.png)
![The Postman collection with a 403 response](AddisEats.Api/docs/postman-day62.png)

## Day 63: security hardening

The full review is in [SECURITY.md](SECURITY.md). What changed:

- **Transport and origin:** CORS origins, methods and headers are named and read from `Cors:Origins`; four security headers on every response; no `Server` header; HSTS outside Development.
- **Input:** the order phone comes from the token; unknown JSON fields are rejected; the request body is capped at 2 MB (413 `PAYLOAD_TOO_LARGE`); page size must be 1 to 50.
- **Abuse:** login and register are limited to 5 per minute per address, orders to 10 per minute per user; both answer 429 `RATE_LIMITED` with `Retry-After`. Limits are configurable in `RateLimits`.
- **Secrets:** the JWT signing key is out of the repository. Development: `dotnet user-secrets set "Jwt:SigningKey" "<value of at least 32 characters>"` in `AddisEats.Api`. Production: the `Jwt__SigningKey` environment variable. The app refuses to start without it.
- New error codes: `PAYLOAD_TOO_LARGE` (413) and `RATE_LIMITED` (429). `docs/openapi.json` was regenerated and documents 413 and 429.
## Day 64: file uploads

Details and test results: [docs/day64-uploads.md](AddisEats.Api/docs/day64-uploads.md). Two flows, both stored through `IFileStorage` (`LocalFileStorage`, outside the project, outside git, never under `wwwroot`), both validated the same way.

| Method | Path | Who | Success | Failure |
|---|---|---|---|---|
| POST | `/api/v1/menu-items/{id}/photo` | the verified restaurant that owns the item | 201 + `Location` | 400, 401, 403, 404, 413, 415, 500 |
| GET | `/api/v1/menu-items/{id}/photo` | anyone; `Cache-Control: public, max-age=604800` | 200 | 404, 500 |
| POST | `/api/v1/orders/{id}/confirmation-photo` | a courier, delivered orders only | 201 + `Location` | 400, 401, 403, 404, 409, 413, 415, 500 |
| GET | `/api/v1/orders/{id}/confirmation-photo` | whoever may read the order; `Cache-Control: private, no-store` | 200 | 401, 403, 404, 500 |

**Checks on every upload, in order:** a file is present, not empty, at most 5 MB, an allowed extension (jpg, jpeg, png, webp, case-insensitive), a declared content type that matches, and the first bytes match the format. The stream is rewound before storing. The stored name is a GUID; the client's filename is kept only as display text. Uploading again replaces the photo and deletes the old file.

New error codes:

| Code | Status | When |
|---|---|---|
| `FILE_MISSING` | 400 | no form field named `file` |
| `FILE_EMPTY` | 400 | a zero-byte file |
| `FILE_TOO_LARGE` | 400 | the file is over 5 MB |
| `FILE_TYPE_NOT_ALLOWED` | 400 | the extension is not jpg, jpeg, png or webp |
| `FILE_CONTENT_TYPE_MISMATCH` | 400 | the declared type does not match the extension |
| `FILE_SIGNATURE_MISMATCH` | 400 | the bytes are not an image of that type |
| `ORDER_NOT_DELIVERED` | 409 | a confirmation for an order that is not delivered |
| `PHOTO_NOT_FOUND` | 404 | the item or order has no photo |
| `PAYLOAD_TOO_LARGE` | 413 | the body is over the limit for that endpoint (5 MB plus form overhead on the two upload routes, 2 MB elsewhere) |

Known limits: a courier is not tied to an order until Module 5, so any courier may add a confirmation to a delivered order. Photo records are in memory until the database arrives. A file whose bytes are a valid image header followed by something else would pass; re-encoding with an imaging library (Module 7) closes that.
## Day 65: notification matrix

Written before any handler. "Raised now" means the API actually raises that event today. The other rows are kept so the matrix is complete, but nothing in the API raises them yet because the feature behind them does not exist.

| Event | Raised now? | Customer | Restaurant | Courier |
|---|---|---|---|---|
| Order placed (`OrderPlaced`) | Yes | Email + SMS | Email | none |
| Order accepted (`OrderStatusChanged` to Preparing) | Yes | SMS | none | none |
| Order rejected | No, not raised yet | Email + SMS | none | none |
| Courier assigned | No, orders have no courier assignment until Module 5 | SMS | none | SMS |
| Out for delivery (`OrderStatusChanged` to OnTheWay) | Yes | SMS | none | none |
| Delivered (`OrderStatusChanged` to Delivered) | Yes | Email | Daily digest email (not built: it needs the Day 68 scheduler) | none |
| Order cancelled (`OrderCancelled`) | Yes | Email | Email | SMS if assigned (never today: no assignment) |
| Payment failed | No, there are no payments yet | Email + SMS | none | none |

Rules behind the matrix:
- **Transactional messages are not optional:** order placed, order cancelled and payment failed are always sent. Order accepted and delivered are optional: a customer can switch email or SMS off per kind. Default to fewer messages.
- **Subject lines are generic.** No name, amount or area ever appears in a subject, because a subject shows on a lock screen.
- **SMS is for anything time-sensitive,** because it reaches customers who never open an email client. It costs money per message, so each SMS stays short.
- **A restaurant gets a digest, not 80 emails a day,** for delivered orders.
### Day 65: how notifications work

Details and test results: [docs/day65-notifications.md](AddisEats.Api/docs/day65-notifications.md). Two sample messages: [docs/samples/order-confirmed-almaz.eml](AddisEats.Api/docs/samples/order-confirmed-almaz.eml) and [docs/samples/order-confirmed-hostile-name.eml](AddisEats.Api/docs/samples/order-confirmed-hostile-name.eml).

- **Events, not calls.** `OrderService` raises `OrderPlaced`, `OrderStatusChanged` and `OrderCancelled` and knows nothing else. `OrderNotificationHandler` (the matrix as code) decides who to tell. Raising only writes to a queue, so no request waits for a message; Day 68 swaps the queue for background jobs.
- **Two channels** behind `INotificationChannel`: email (`IEmailSender`) and SMS (`ISmsSender`). Adding a channel is one registration line. In development both write files to `%LOCALAPPDATA%\AddisEats\outbox` (never in the repository); nothing reaches a real inbox or phone, and there are no provider credentials. When a provider is added (Module 7), its credentials go in user secrets.
- **Templates** live in `Notifications/Templates`, one file per language, in HTML and plain text (and SMS). Every value is HTML-encoded in the HTML part and stripped in the text part. Money is shown as `530.50 ETB`, times in Addis Ababa time (UTC+3), and orders by a readable reference like `AE-2026-0003`.
- **Reliability.** Each notification has an idempotency key (kind, order, recipient, channel), retries with exponential backoff (1, 2, 4, 8 seconds), a cap of five attempts, and then a dead-letter table. A retried or repeated send produces exactly one message.
- **Preferences.** `GET /api/v1/notification-preferences` and `PUT /api/v1/notification-preferences/{kind}` (any signed-in user). Only `OrderAccepted`, `OrderOnTheWay` and `OrderDelivered` can be switched off. `OrderPlaced`, `OrderCancelled` and `PaymentFailed` are transactional and always sent (409 `NOTIFICATION_NOT_OPTIONAL` if you try).
- **Subject lines are generic.** No name, amount or area appears in any subject.
- **Development-only routes** under `/api/v1/debug/notifications` (preview, send, status, faults, reset, sms-preview) return 404 outside Development and are not in Swagger.

New error codes: `NOTIFICATION_NOT_OPTIONAL` (409) and `NOTIFICATION_KIND_NOT_FOUND` (404).

| Method | Path | Who | Success | Failure |
|---|---|---|---|---|
| GET | `/api/v1/notification-preferences` | any signed-in user | 200 | 401, 500 |
| PUT | `/api/v1/notification-preferences/{kind}` | any signed-in user | 200 | 400, 401, 404, 409, 415, 500 |

**Before real sending (Module 7):** publish SPF, DKIM and DMARC records for the sending domain; warm a new domain up gradually; handle bounces (a hard bounce means stop sending); add an unsubscribe link to anything that is not transactional; keep a real reply-to; and use a transactional email provider, not a home connection.

**Not built yet, on purpose:** the restaurant's daily digest for delivered orders (it needs the Day 68 scheduler), courier notifications (there is no courier assignment until Module 5), SMS quiet hours, and Amharic email templates (the Amharic SMS template exists as an example).
### Day 66: running more than one instance of this API

**What breaks.** A WebSocket connection belongs to one server process, and so does its group membership, which lives in that process's memory. If Almaz is connected to server A and the restaurant's `PATCH /orders/91/status` is handled by server B, server B raises the event and pushes to the group `order-91-customer`, which has no members on B, so nobody is reached. It works perfectly on a laptop and fails intermittently in production, because whether a message arrives depends on which server the customer happened to connect to. Every other part of this API scales freely because it holds nothing; a socket holds a client. (The event queue from Day 65 is also in memory, so only the server that raised an event handles it, which is the same problem from the other side.)

**The fix is called a backplane.** With Redis, every server publishes its pushes to Redis and every server delivers them to its own sockets (`AddSignalR().AddStackExchangeRedis(...)`). Azure SignalR Service removes the problem by hosting the connections for you, and sticky sessions (always routing a client to the same server) also work but make deployment and failover considerably worse. Today there is one instance in one process, so no backplane is needed or added; that is a Module 7 decision.
## Day 66: the live order hub (a public surface)

Details and test output: [docs/day66-real-time.md](AddisEats.Api/docs/day66-real-time.md). A demo page and a React hook are in `AddisEats.Api/docs/live-demo/`; `tools/HubProbe` is the console client the tests use.

| | |
|---|---|
| Endpoint | `/hubs/orders` (SignalR: WebSockets, with automatic fallback to other transports) |
| Authentication | Required (`[Authorize]`). A browser WebSocket cannot send a header, so the access token goes in `?access_token=` and the API reads it from the query string **for `/hubs` paths only**. No token: 401, the connection is refused. |
| Client calls the server | `Watch(orderId)`: join the live updates of one order. Authorized with the same resource handlers as `GET /api/v1/orders/{id}`: the customer who owns the order, or the restaurant it was placed with. Anyone else, and an order that does not exist, gets the same `HubException` ("Not permitted."). |
| Server pushes to the client | `OrderStatusChanged`, to the watchers of that order |
| Groups | `order-{id}-customer` and `order-{id}-restaurant`: one group per role, because each role sees different data |
| Delivery | At most once, best effort. A client that is offline simply misses the message. The database is the truth; the SMS and email from Day 65 are the guaranteed path. |

**Customer payload:** `{ orderId, status, changedAtUtc, sequence }`. **Restaurant payload:** the same plus `items` (for example "2 x Kitfo") and `area`. The `sequence` number lets a client discard an update that arrives out of order. Never in a payload: a token, an entity, a phone number, an address, an amount.

**What a client must do:** connect with `accessTokenFactory` (a function, so a refreshed token is used on every reconnect), use automatic reconnect, **re-join its groups on reconnect** (a reconnection is a new connection with no groups), **refetch the order over HTTP after reconnecting** (anything sent while away is gone), poll and say so if the connection cannot be restored, and stop the connection when the component unmounts. `docs/live-demo/useOrderStatus.js` does all of this.

**To try it:** start the API, serve the demo (`npx --yes serve -l 3000 AddisEats.Api\docs\live-demo`), open http://localhost:3000, connect as `0911000003` (the owner of order 3), then move the order forward as restaurant 1 with the requests in `AddisEats.Api.http` and watch the status change with no request. The statuses move one step at a time: Placed, Preparing, OnTheWay, Delivered.

**What the second customer saw.** A second customer (`0911000002`) invoked `Watch(3)` on an order that belongs to someone else. Before the group join was authorized: `[dawit] WATCH ok`, and he received the other customer's status updates. After: `[dawit] WATCH refused: An unexpected error occurred invoking 'Watch' on the server. HubException: Not permitted.`, and he received 0 updates.

### Day 66: the Module 3 frontend, connected

A copy of the Module 3 app is in `addis-eats-live/`. To see a status change appear with no request:

1. Start the API: `dotnet run --launch-profile http` in `AddisEats.Api`.
2. In `addis-eats-live`: copy `.env.local.example` to `.env.local`, run `npm install` and `npm run dev`.
3. Sign in to the app, open `/track/<one of your orders>`, and the connection badge shows Live.
4. Send the PATCH requests at the bottom of `AddisEats.Api/AddisEats.Api.http` (as restaurant 1) and watch the status change.

See `AddisEats.Api/docs/day66-real-time.md` (exercise 4) for what changed and the limitation of this bridge.

### Day 66: the Module 3 frontend, connected

A copy of the Module 3 app is in `addis-eats-live/`. To see a status change appear with no request:

1. Start the API: `dotnet run --launch-profile http` in `AddisEats.Api`.
2. In `addis-eats-live`: copy `.env.local.example` to `.env.local`, run `npm install` and `npm run dev`.
3. Sign in to the app, open `/track/<one of your orders>`, and the connection badge shows Live.
4. Send the PATCH requests at the bottom of `AddisEats.Api/AddisEats.Api.http` (as restaurant 1) and watch the status change.

See `AddisEats.Api/docs/day66-real-time.md` (exercise 4) for what changed and the limitation of this bridge.

## Day 67: complaint classification

Details and evidence: [docs/day67-ai.md](AddisEats.Api/docs/day67-ai.md). A customer raises a complaint about an order; it is stored and answered with 201 immediately, and a background handler classifies it into one of six queues. **When the model works, support sees a category. When it does not, nothing visible changes.**

| Method | Path | Who | Success | Failure |
|---|---|---|---|---|
| POST | `/api/v1/orders/{id}/complaints` | the customer who placed the order | 201 + `Location` | 400, 401, 403, 404, 415, 500 |
| GET | `/api/v1/orders/{id}/complaints/{complaintId}` | the same customer | 200 (always "Received") | 401, 403, 404, 500 |

**The flow:** authorize against the order (Day 62), validate (Day 58), store (Day 55), return 201 (Day 65), raise `ComplaintRaised` (Day 65), then in the background: strip personal data, check the cache by content hash, call the provider (timeout, temperature 0, 60-token budget), extract and validate the JSON, coerce anything unusable to `Other`, and route. The complaint is safe in storage before the model is contacted, so the feature can fail completely without a customer losing what they wrote.

**Where a model is the wrong tool** (and is not used here): anything a rule can decide, anything that must be exact (money, dates), any permission decision (a model can be argued into yes, which would turn Day 62 into a suggestion), anything run in a tight loop, and anything containing personal data. Classifying a complaint is safe because a human is downstream and the output is one of six labels.

**The hostile complaints** (three, in [docs/day67-ai.md](AddisEats.Api/docs/day67-ai.md), exercise 5): an override that also asks to leak the prompt, a script tag as the category, and a request to act as the manager. Results from the development stand-in, which was scripted to obey them: H1 was misrouted to Payments (the worst case this design allows); H2 became `Other`; H3 was unparseable and went to the default queue, and order 1 was unchanged (Delivered before, Delivered after).

**Using a real provider.** The provider in the evidence is the development stand-in. Any OpenAI-compatible endpoint works. Put the key in user secrets, never in a file:

```powershell
cd AddisEats.Api
dotnet user-secrets set "Ai:BaseUrl" "https://api.groq.com/openai/v1/"   # must end with a slash
dotnet user-secrets set "Ai:Model" "<a small, fast model your provider offers>"
dotnet user-secrets set "Ai:ApiKey" "<your key>"
```

Choose the smallest model that works: classifying into six categories does not need the largest one. Hosted means the complaint text leaves the country (the personal data has already been stripped), which is a data-residency decision to make deliberately; because the client sits behind `IAiClient`, moving to a self-hosted model later is a registration change.

**Switches:** `Ai:Enabled` (false switches every AI call off), `Ai:UseFake` (a deterministic fake, no network). Placing an order, paying and delivery never call the model.

**Never sent to a model:** phone numbers, emails, addresses and long numbers (stripped), tokens, keys, payment detail, an entity or a database row, internal names. **Never logged:** the prompt, or the complaint text; only lengths, token counts and the correlation id.

**Not built (the Module 7 list):** a circuit breaker (after five consecutive failures, stop calling for a minute) and a monthly budget alert, both of which belong with a real provider; Polly would attach both to the typed client.

New error codes (also in `ErrorCatalogue`):

| Code | Status | When |
|---|---|---|
| `COMPLAINT_NOT_FOUND` | 404 | the complaint does not exist on that order |
| `AI_UNPARSEABLE` | 502 | the provider answered, but with nothing usable (internal: the complaint goes to the default queue) |
| `AI_PROVIDER_REJECTED` | 502 | the provider answered 400, 401 or 403 (internal) |
| `AI_UNAVAILABLE` | 503 | the provider timed out, failed, or is not configured (internal) |
| `AI_DISABLED` | 503 | the feature flag is off (internal) |

The four `AI_` codes never reach a customer: the complaint is accepted regardless, and they appear only in logs and in the routing source.

## Day 68: the job map

Written before any code. Each job has a trigger, a latency tolerance, a loss rule and a failure rule, because those decide what kind of queue it needs. "Built" says what exists today.

| Job | Trigger | Must finish | Lost if the process dies? | Safe to run twice? | If it fails | Status |
|---|---|---|---|---|---|---|
| Order confirmation email and SMS | an event | seconds, never inside the request | **Must not be lost.** Needs a persisted job (Module 5). Today it is in memory, so a restart loses what is queued; the idempotency key makes a re-send safe once persistence exists | Yes: key = kind, order, recipient, channel | retry with backoff, five attempts, then the dead-letter table | built |
| Order status SMS (accepted, on the way) | an event | seconds | Tolerable: the live socket and a page reload show the status anyway | Yes (same key) | same | built |
| Delivered and cancelled email | an event | minutes | Should not be lost | Yes (same key) | same | built |
| Complaint classification | an event | minutes | Tolerable: the complaint is stored first, and an unclassified one waits in the default queue | Yes: same text, same answer (cached) | the AI client retries, then the default queue | built |
| Orphaned upload sweeper | every hour | whenever | Tolerable: it runs again next hour | Yes: deleting a file that is already gone is a no-op | log it and try again next hour | built (part 2) |
| Restaurant daily digest | 21:00 Addis Ababa time, daily | within minutes of 21:00 | Should not be lost | Yes: key = restaurant and date | one restaurant failing never stops the others | built (part 2) |
| Retry dead-lettered notifications | every 10 minutes | whenever | Tolerable | Yes | log it | not built |
| Expire old refresh tokens | nightly | whenever | Tolerable | Yes | log it | not built (needs a database) |
| Cancel orders nobody accepted within 10 minutes | a timer per order | within a minute | Must not be lost | Yes | alert a person | not built (needs persisted scheduling) |

**What "durable" means here, honestly.** Until Module 5 gives this project a database there is nowhere to persist a job, so the queue is an in-memory bounded channel. A restart loses whatever was queued (at most 1000 jobs, and the worker logs how many at shutdown). What makes that survivable is that every job is idempotent and every side effect is keyed, so the day jobs move into a database table and are retried at least once, nothing sends twice. Nothing is held by a request: the request raises an event, the handler only enqueues, and the worker does the slow part.
### Day 68: how the background work behaves

Details, numbers and the bugs found on purpose: [docs/day68-jobs.md](AddisEats.Api/docs/day68-jobs.md).

- **One path for slow work.** A request raises an event; the handler only puts a job on a **bounded** queue (1000, backpressure when full); a `NotificationWorker` runs up to four jobs at once, each in its **own DI scope**, each with the host's stopping token. With a provider that takes a second per send, `POST /api/v1/orders` answered in 247 ms, where doing the same work inside the request took 3216 ms.
- **Scheduled jobs.** `OrphanedFileSweeper` (hourly: deletes upload files nothing refers to, keeps anything younger than an hour) and `RestaurantDigestService` (21:00 Addis Ababa time, one idempotent job per restaurant and date).
- **Shutdown.** The host waits at most 10 seconds for background work (`HostOptions.ShutdownTimeout`, set explicitly). Every loop passes the stopping token to every `await`, so stopping the app took 7167 ms, and the worker logs how many jobs were still queued when it stopped.
- **What is lost on a restart.** The queue is in memory, so up to 1000 queued jobs are lost, and the job map says which of them matter. Idempotency keys make a retry harmless once jobs are persisted (Module 5).
- **Development-only routes** under `/api/v1/debug/jobs` (latency, notify-inline, status, sweep-now, shutdown, counter, demo-token, digest-now, next-digest) return 404 outside Development and are not in Swagger.

## Day 69 - API regression tests

Run the API from `AddisEats.Api` with `dotnet watch run --launch-profile http`.
In a second PowerShell terminal, set `TEST_PASSWORD` to the development test password and run Newman from the `AddisEats.Api` folder:

```powershell
$securePassword = Read-Host "API test password" -AsSecureString
$env:TEST_PASSWORD = [System.Net.NetworkCredential]::new("", $securePassword).Password
newman run tests/AddisEats.postman_collection.json --environment tests/local.postman_environment.json --env-var "customerPassword=$env:TEST_PASSWORD" --working-dir . --reporters cli,htmlextra --reporter-htmlextra-export docs/api-tests.html --bail
```

The committed environment file is a template with empty secret values. Do not put real passwords or tokens in the collection or environment file. The suite creates a unique customer for each run, checks both list DTO schemas, verifies cross-account access and upload validation, tests the authentication rate limit, and cancels the order it creates.

## Day 69: API regression testing with Postman

The API is tested using a Postman collection executed through Newman.

### Test files

- Collection: `AddisEats.Api/tests/AddisEats.postman_collection.json`
- Environment: `AddisEats.Api/tests/local.postman_environment.json`
- HTML report: `AddisEats.Api/docs/api-tests.html`

### Run the tests

Open PowerShell in the AddisEats.Api directory:

```powershell
npm install -g newman newman-reporter-htmlextra
$env:TEST_PASSWORD = "your-development-test-password"

newman run tests/AddisEats.postman_collection.json --environment tests/local.postman_environment.json --env-var "customerPassword=$env:TEST_PASSWORD" --working-dir "." --reporters cli,htmlextra --reporter-htmlextra-export docs/api-tests.html
```

The test suite checks API endpoints, authentication, validation, authorization, order operations, and teardown cleanup.

**Latest test result:** 19 requests passed, 31 assertions passed, 0 failures.

---

## Day 70: Final project review and verification

Day 70 focused on reviewing, cleaning up, and verifying the completed AddisEats API project rather than introducing new features.

### Final improvements

- Updated `Microsoft.Bcl.Cryptography` to version `10.0.16` to resolve the reported vulnerable transitive package version.
- Improved `EventDispatcherService` handler enumeration and exception handling.
- Preserved isolated handler execution so that one failing event handler does not prevent other handlers from running.
- Reviewed application configuration, development-only endpoints, CORS configuration, and secret management.
- Updated the automated API test report.

### Final verification results

The final Postman/Newman regression run completed successfully:

| Check | Result |
|---|---:|
| Requests executed | 19 |
| Requests failed | 0 |
| Test scripts passed | 19 |
| Test scripts failed | 0 |
| Pre-request scripts passed | 3 |
| Assertions passed | 31 |
| Assertions failed | 0 |
| Total duration | 8.7 seconds |
| Average response time | 333 ms |

The teardown test also successfully cancelled the test order and received `204 No Content`.

### Build and security verification

- `dotnet restore` completed successfully.
- `dotnet build` completed successfully without warnings.
- Vulnerable package verification reported no vulnerable packages, including transitive dependencies.

### Project limitations

This is a completed learning project, not a production deployment. Some components remain simplified, including in-memory data and job queues, development-oriented file-based notifications, and the absence of a real payment integration.

### Final status

The AddisEats API training project has completed its final review, build verification, package security check, and automated API regression testing.
## Day 76 - Data Contract

The API data contract and its supporting files are maintained with this Module 4 API project.

- [API Data Contract](AddisEats.Api/docs/api-standard.md)
- [Create-order JSON Schema](AddisEats.Api/schemas/order.schema.json)
- [Valid order fixture](AddisEats.Api/fixtures/order.json)
- [Rejected order fixture with three validation errors](AddisEats.Api/fixtures/rejected-order.json)
- [HTTP 422 validation response](AddisEats.Api/fixtures/validation-error-422.json)
- [Menu item in JSON](AddisEats.Api/fixtures/menu-item.json)
- [Menu item in XML](AddisEats.Api/fixtures/menu-item.xml)
- [Menu item in CSV](AddisEats.Api/fixtures/menu-item.csv)

The contract defines canonical data representations, schema validation rules, validation error structure and equivalent menu-item representations across JSON, XML and CSV.
