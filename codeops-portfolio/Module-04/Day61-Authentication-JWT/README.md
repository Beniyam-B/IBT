# AddisEats.Api (Day 60): logging and API documentation

This README is the design for the Addis Eats API: its route table, its error catalogue and the decisions behind them. The code is brought into line with it.

## Run it
```
cd AddisEats.Api
dotnet watch run --launch-profile http
```
Then open `/swagger`, or use `AddisEats.Api/AddisEats.Api.http`.

## Older days
- [Day 58: validation and error handling](AddisEats.Api/docs/day58-validation-and-errors.md)
- [Day 59: middleware and the request pipeline](AddisEats.Api/docs/day59-middleware.md)

## Route table

All paths are versioned under `/api/v1`. The failure column lists every status an endpoint can return, and every one is also documented in Swagger with its body type (`docs/openapi.json`). The error codes are in the catalogue below.

- **400** appears on every controller action, because an unknown query parameter is rejected everywhere.
- **500** appears on every controller action, because the exception middleware can answer any of them.
- **415** appears on the three actions that read a JSON body.
- The `/admin` route is a middleware branch, not a controller, so it is in this table and not in Swagger. Authentication arrives on Day 61.

| # | Method | Path | Purpose | Success | Failure |
|---|--------|------|---------|---------|---------|
| 1 | GET | `/api/v1/restaurants` | List restaurants, filtered and paged | 200 | 400, 500 |
| 2 | GET | `/api/v1/restaurants/{id}` | Read one restaurant | 200 | 400, 404, 500 |
| 3 | GET | `/api/v1/restaurants/{id}/menu` | That restaurant's menu, paged | 200 | 400, 404, 500 |
| 4 | GET | `/api/v1/menu-items` | The whole menu, filtered and paged | 200 | 400, 500 |
| 5 | GET | `/api/v1/menu-items/{id}` | Read one menu item | 200 | 400, 404, 500 |
| 6 | POST | `/api/v1/menu-items` | Create a menu item | 201 | 400, 415, 500 |
| 7 | POST | `/api/v1/orders` | Place an order | 201 | 400, 404, 409, 415, 422, 500 |
| 8 | GET | `/api/v1/orders/{id}` | Read one order | 200 | 400, 404, 500 |
| 9 | PATCH | `/api/v1/orders/{id}/status` | Move an order forward | 200 | 400, 404, 409, 415, 500 |
| 10 | DELETE | `/api/v1/orders/{id}` | Cancel an order | 204 | 400, 404, 409, 500 |
| 11 | GET | `/admin/stats` | Counts of everything (needs the `X-Api-Key` header) | 200 | 401 |

## Status code rules
- **200** a read succeeded, or an update returned the changed resource. An empty collection is still a 200 with an empty `data` array.
- **201** a resource was created, always with a `Location` header (`CreatedAtAction`).
- **204** it worked and there is nothing to say: no body at all (cancelling an order).
- **400** the request could not be understood (malformed body, bad type, bad paging, unknown parameter).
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

No named-verb route remains. Login, which resists this, arrives on Day 63 and will be written as `POST /api/v1/auth/login` with that reason documented.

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

## Day 60, exercise 2: levels per category

Levels are configured in `appsettings.json`, not in code, and the category is the filter: `ILogger<T>` puts the full type name in the category, so the prefix `AddisEats` controls every one of our own services at once.

```json
"LogLevel": {
  "Default": "Information",
  "Microsoft": "Warning",
  "Microsoft.AspNetCore": "Warning",
  "Microsoft.EntityFrameworkCore": "Warning",
  "Microsoft.Hosting.Lifetime": "Information",
  "AddisEats": "Debug"
}
```

The same single `POST /api/v1/orders`, counted by its correlation id:

| Configuration | Log lines for that one request |
|---|---|
| Everything at Debug (no policy) | 38 |
| This policy (our code at Debug, the framework at Warning) | 5 |

The lines left under the policy:

```
07:18:17 info: AddisEats.Api.Common.Filters.AuditActionFilter[0] => SpanId:ef2f43b5cc68c8d8, TraceId:9e5ab816fa013cdaa7ec9e525b9bb6e0, ParentId:0000000000000000 => ConnectionId:0HNQEJ3QHVD8P => RequestPath:/api/v1/orders RequestId:0HNQEJ3QHVD8P:00000001 => CorrelationId:vol-test => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Action AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) with {}, withheld: request
07:18:17 dbug: AddisEats.Api.Services.OrderServices.OrderService[0] => SpanId:ef2f43b5cc68c8d8, TraceId:9e5ab816fa013cdaa7ec9e525b9bb6e0, ParentId:0000000000000000 => ConnectionId:0HNQEJ3QHVD8P => RequestPath:/api/v1/orders RequestId:0HNQEJ3QHVD8P:00000001 => CorrelationId:vol-test => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Delivery fee for Bole is 50 ETB
07:18:17 info: AddisEats.Api.Services.OrderServices.OrderService[0] => SpanId:ef2f43b5cc68c8d8, TraceId:9e5ab816fa013cdaa7ec9e525b9bb6e0, ParentId:0000000000000000 => ConnectionId:0HNQEJ3QHVD8P => RequestPath:/api/v1/orders RequestId:0HNQEJ3QHVD8P:00000001 => CorrelationId:vol-test => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Order 3 placed at restaurant 1 in Bole: 2 x item 1, total 370 ETB
07:18:17 info: AddisEats.Api.Common.Filters.AuditActionFilter[0] => SpanId:ef2f43b5cc68c8d8, TraceId:9e5ab816fa013cdaa7ec9e525b9bb6e0, ParentId:0000000000000000 => ConnectionId:0HNQEJ3QHVD8P => RequestPath:/api/v1/orders RequestId:0HNQEJ3QHVD8P:00000001 => CorrelationId:vol-test => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Action AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) finished with 201
07:18:17 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:ef2f43b5cc68c8d8, TraceId:9e5ab816fa013cdaa7ec9e525b9bb6e0, ParentId:0000000000000000 => ConnectionId:0HNQEJ3QHVD8P => RequestPath:/api/v1/orders RequestId:0HNQEJ3QHVD8P:00000001 => CorrelationId:vol-test POST /api/v1/orders -> 201 in 170ms
```

In Module 7 these logs go to an aggregator and storage becomes a line on a bill. The framework logs every routing decision and every filter it runs, which is rarely useful. `Microsoft.Hosting.Lifetime` stays at Information so the startup line (Now listening on...) is still printed.

## Day 60, exercise 3: the correlation id inside OrderService

A real line written by `OrderService`, with the id from the `X-Correlation-Id` header:

```
09:32:11 info: AddisEats.Api.Services.OrderServices.OrderService[0] => SpanId:f4f42f9a8d27d0ef, TraceId:150473bcca60ebe3e66dddaa7778a19e, ParentId:0000000000000000 => ConnectionId:0HNQBGRATD28K => RequestPath:/api/v1/orders RequestId:0HNQBGRATD28K:00000001 => CorrelationId:corr-in-service => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Order 3 placed at restaurant 1 in Bole: 2 x item 1, total 370 ETB
```

**How it got there:** `CorrelationIdMiddleware` opens a logger scope (`BeginScope`) around the rest of the pipeline, and a scope follows the request through every call and `await` it makes (it travels in async-local state), so every log call made while that request is being handled picks it up automatically. `OrderService` receives nothing and passes nothing along.

## Day 60, exercise 4: a log audit for personal data

I sent a realistic mix of traffic (orders with phone numbers, a scheduled order, invalid orders, a typo in a query parameter, a fake bearer token, the admin key, a deliberate crash, and a person's name typed into a query) and scanned the log for anything that identifies a person or lets someone act as them. Lines found per category, before and after the fixes:

| Looking for | Before | After |
|---|---|---|
| a full phone number | 0 | 0 |
| an email address | 0 | 0 |
| a token or a bearer header | 0 | 0 |
| the admin api key | 0 | 0 |
| a connection string or a password | 1 | 0 |
| an address | 0 | 0 |
| a name typed by a client | 1 | 0 |
| request body fields | 2 | 0 |

**What I found and how I fixed each one**

1. **Request bodies and a name typed by a client, in the audit log.** `AuditActionFilter` logged every bound argument as JSON. The phone number was redacted, but the rest of each request body was still written, and the restaurant query object carried whatever text the client typed into `area`. Fixed: the filter now logs only numeric, boolean and enum arguments (ids and paging) and names the others as withheld, so no body and no free text is ever written.
2. **A connection string and password in an exception message.** The deliberate-throw route put `Server=...;Password=...` in an exception message, and the exception middleware logs the exception. The client never saw it (Day 58), but the log did. Fixed: our code never puts secrets in an exception message, and the test route now says only `deliberate failure for testing`. A framework exception can still carry a message we did not write, so the rule for Day 63, when a database exists, is that the connection string only lives in configuration.
3. **Query strings in framework logs.** The framework logs the full URL, query string included, at Information. This is why `Microsoft.AspNetCore` is set to Warning (exercise 2).

Not found, and why: the phone number, the admin key and the bearer token were never logged. `RequestTimingMiddleware` writes the path only (never the query string), and the correlation id accepts only a short, safe value from the caller.

## Day 60, exercise 5: every status code, with its body type

Swagger now documents 44 responses across the ten operations, each with the right body type. The table below is read from the live `/swagger/v1/swagger.json`, so it cannot drift from the code.

- A **400 that carries a field list** (a body or query that failed validation) is a `ValidationProblemDetails`. A 400 with no field list (a typo in a query parameter, an invalid page) is a `ProblemDetails`.
- Every other error (404, 409, 422, 500) is a `ProblemDetails`, with the machine-readable `code` and `traceId` described in the error catalogue.
- **400 appears on every action** because the unknown-parameter filter runs on all of them, and **500 appears on every action** because the exception middleware can answer any of them.
- **415** appears on the three actions that read a JSON body. `[ApiController]` documents it as a `ProblemDetails`, and a real request confirms it: sending `text/plain` to `POST /api/v1/orders` returns 415 with a standard problem body. The framework writes that body itself, so it has `type`, `title`, `status` and `traceId` but not our own `code` field.
- The `/admin/stats` route and its 401 belong to a middleware branch, not a controller, so they are documented in the route table and not in Swagger.

A real 415 from the running API:

```
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.16","title":"Unsupported Media Type","status":415,"traceId":"00-eeac8179b3ac7d66fb1349324de6360d-e120511b9eac02e5-00"}
```

| Operation | Status | Body type |
|---|---|---|
| GET `/api/v1/restaurants` | 200 | RestaurantDtoPagedResponse |
| GET `/api/v1/restaurants` | 400 | ValidationProblemDetails |
| GET `/api/v1/restaurants` | 500 | ProblemDetails |
| GET `/api/v1/restaurants/{id}` | 200 | RestaurantDto |
| GET `/api/v1/restaurants/{id}` | 400 | ProblemDetails |
| GET `/api/v1/restaurants/{id}` | 404 | ProblemDetails |
| GET `/api/v1/restaurants/{id}` | 500 | ProblemDetails |
| GET `/api/v1/restaurants/{id}/menu` | 200 | MenuItemDtoPagedResponse |
| GET `/api/v1/restaurants/{id}/menu` | 400 | ValidationProblemDetails |
| GET `/api/v1/restaurants/{id}/menu` | 404 | ProblemDetails |
| GET `/api/v1/restaurants/{id}/menu` | 500 | ProblemDetails |
| GET `/api/v1/menu-items` | 200 | MenuItemDtoPagedResponse |
| GET `/api/v1/menu-items` | 400 | ValidationProblemDetails |
| GET `/api/v1/menu-items` | 500 | ProblemDetails |
| GET `/api/v1/menu-items/{id}` | 200 | MenuItemDto |
| GET `/api/v1/menu-items/{id}` | 400 | ProblemDetails |
| GET `/api/v1/menu-items/{id}` | 404 | ProblemDetails |
| GET `/api/v1/menu-items/{id}` | 500 | ProblemDetails |
| POST `/api/v1/menu-items` | 201 | MenuItemDto |
| POST `/api/v1/menu-items` | 400 | ValidationProblemDetails |
| POST `/api/v1/menu-items` | 415 | ProblemDetails |
| POST `/api/v1/menu-items` | 500 | ProblemDetails |
| POST `/api/v1/orders` | 201 | OrderDto |
| POST `/api/v1/orders` | 400 | ValidationProblemDetails |
| POST `/api/v1/orders` | 404 | ProblemDetails |
| POST `/api/v1/orders` | 409 | ProblemDetails |
| POST `/api/v1/orders` | 415 | ProblemDetails |
| POST `/api/v1/orders` | 422 | ProblemDetails |
| POST `/api/v1/orders` | 500 | ProblemDetails |
| GET `/api/v1/orders/{id}` | 200 | OrderDto |
| GET `/api/v1/orders/{id}` | 400 | ProblemDetails |
| GET `/api/v1/orders/{id}` | 404 | ProblemDetails |
| GET `/api/v1/orders/{id}` | 500 | ProblemDetails |
| PATCH `/api/v1/orders/{id}/status` | 200 | OrderDto |
| PATCH `/api/v1/orders/{id}/status` | 400 | ValidationProblemDetails |
| PATCH `/api/v1/orders/{id}/status` | 404 | ProblemDetails |
| PATCH `/api/v1/orders/{id}/status` | 409 | ProblemDetails |
| PATCH `/api/v1/orders/{id}/status` | 415 | ProblemDetails |
| PATCH `/api/v1/orders/{id}/status` | 500 | ProblemDetails |
| DELETE `/api/v1/orders/{id}` | 204 | (no body) |
| DELETE `/api/v1/orders/{id}` | 400 | ProblemDetails |
| DELETE `/api/v1/orders/{id}` | 404 | ProblemDetails |
| DELETE `/api/v1/orders/{id}` | 409 | ProblemDetails |
| DELETE `/api/v1/orders/{id}` | 500 | ProblemDetails |

## Day 60, exercise 6: XML documentation

Two lines in the `.csproj` turn ordinary C# comments into the descriptions on the Swagger page:

```xml
<GenerateDocumentationFile>true</GenerateDocumentationFile>
<NoWarn>$(NoWarn);1591</NoWarn>
```

`NoWarn 1591` is not optional. With only `GenerateDocumentationFile`, the compiler warns about 204 public members that have no comment. With it suppressed, the build has 0 warnings and any real mistake in a comment still shows up.

The four order endpoints have a summary, a parameter description and a `<response>` tag for every status code. Where one status can mean several things, the description names every `code` from the error catalogue, so a client can switch on `code` and never needs to ask what a 409 means. From the live specification:

- **POST /api/v1/orders, 409:** The order conflicts with the current state. `RESTAURANT_CLOSED`: the restaurant is not open now.
- **POST /api/v1/orders, 422:** The request is well formed but breaks a business rule. `ITEM_NOT_ON_MENU`: the item belongs to another restaurant. `AMOUNT_INVALID`: the total is below the 150 ETB minimum order.

`CreateOrderDto` has a description and a realistic Addis Ababa example on every property. The examples agree with each other (`isScheduled` is true when a delivery time is given), because Swagger builds the "Try it out" body from them and a contradictory example would be rejected by the API's own cross-field rule. The body below was built from the examples in `swagger.json`:

```json
{"restaurantId":1,"menuItemId":1,"quantity":2,"phone":"0911001234","isScheduled":true,"scheduledFor":"2030-01-01T10:00:00Z"}
```



## Day 60, exercise 7: tags and the document header

Every controller is tagged with `[Tags("...")]`, so the Swagger page is grouped by what a client wants to do and not by class names. The document has a header with a title, a version and a Markdown description that says what the API is for, how errors look, how to correlate a request, and that amounts are in ETB.

| Group | Operations |
|---|---|
| Menu items | 3 |
| Orders | 4 |
| Restaurants | 3 |

The description, read from the live specification:

```
Ordering and delivery for restaurants in Addis Ababa.

**Errors.** Every error body is an RFC 7807 `ProblemDetails` with a machine-readable `code` and a `traceId`. Switch on `code`, never on the message.

**Correlation.** Send an `X-Correlation-Id` header to follow one request through the logs. It comes back on every response.

**Money.** Every amount is in Ethiopian birr (ETB), a decimal with at most two places.

**Authentication.** Not yet: it arrives in a later release.
```

![The Swagger page grouped by tag](AddisEats.Api/docs/swagger-grouped.png)
## Day 60, exercise 8: docs/openapi.json and Postman

The specification is exported while the app is running, and committed, so a reviewer, a frontend developer or Postman needs the file and not a running server:

```powershell
curl.exe -s -o AddisEats.Api\docs\openapi.json http://localhost:5217/swagger/v1/swagger.json
```

The file has a `servers` entry for `http://localhost:5217`. Before importing it was checked: valid OpenAPI 3, all ten operations present, every schema reference resolves, and no debug, lab or admin route in it.

Imported into Postman as a collection, with no edits to the file. What the import did:

- The collection is grouped into folders that follow the URL path (`api > v1 > orders > {id} > status`), not the Swagger tags.
- The `servers` entry became a `{{baseUrl}}` collection variable, so every request pointed at the local API with no environment to set up.
- The descriptions written in the XML comments became the names of the saved example responses.

![The collection imported into Postman](AddisEats.Api/docs/postman-import.png)

Each of the ten requests was sent as imported (only a path value filled in, and optional query parameters unticked):

| Request | Expected | What happened | Why |
|---|---|---|---|
| `GET /restaurants` | 200 | 200 | as expected |
| `GET /restaurants/{id}` | 200 | 200 | as expected |
| `GET /restaurants/{id}/menu` | 200 | 200 | as expected |
| `GET /menu-items` | 200 | 200 | as expected |
| `GET /menu-items/{id}` | 200 | 200 | as expected |
| `POST /menu-items` | 201 | **400** `VALIDATION_FAILED` | `CreateMenuItemDto` had no example, so Postman filled `priceEtb` with a random number (it started 89) that has more than two decimal places. `EtbAmountAttribute` correctly rejected it: `errors.priceEtb` said "The amount can have at most two decimal places." The API was right, the specification was incomplete. |
| `POST /orders` | 201 | 201 | as expected: `CreateOrderDto` has an example on every property (exercise 6) |
| `GET /orders/{id}` | 200 | 200 | as expected |
| `PATCH /orders/{id}/status` | 200 | **409** `ORDER_STATUS_CONFLICT` | `UpdateOrderStatusDto` had no example, so Postman picked a random status, `Delivered`. Order 3 was `Placed`, and an order moves one step at a time: "An order that is Placed cannot move to Delivered." The API was right, the specification was incomplete. |
| `DELETE /orders/{id}` | 204 | 204 | as expected |

**What it taught:** the two failures have one cause. An importer builds sample values from the examples in the specification, and where there is none it invents one that breaks the API's own rules. The fix is an example on every DTO property (done in the capstone), not a change to the API.

## Day 60, capstone: the documentation standard

What a reviewer opens, in order, and where each item lives in this repository:

| Artifact | What it contains | Where |
|---|---|---|
| README | What the API is, how to run it, the route table, the error catalogue, the logging policy | this file |
| Swagger page | Every endpoint tagged and grouped (Restaurants, Menu items, Orders), a header describing the API, a summary for each endpoint | `/swagger` |
| Every action | `ProducesResponseType` for every status code it can return, with the right body type | exercise 5 |
| Every DTO | A summary and a realistic Addis Ababa example on each property, including the request bodies, the responses and the query object | `DTOs/` |
| `docs/openapi.json` | Committed, current, and imported into Postman with no edits | `AddisEats.Api/docs/openapi.json` |
| Logs | One line per request with a correlation id, and no personal data (audited in exercise 4) | the logging policy above |

**Three rough edges found in the API's own responses and fixed:**

1. The unknown-parameter message listed C# property names (`Area, Limit`). It now lists what callers type (`area, limit`).
2. A 400 for an unknown body field quoted an internal type name. It now names only the field the caller sent.
3. The 415 body written by the framework had none of our `code` or correlation id. It now has `UNSUPPORTED_MEDIA_TYPE` and the same `traceId` as every other error.

**The Postman import, before and after the examples were added.** Two imported requests failed the first time because their request DTOs had no examples, so Postman invented values that broke the API's own rules (exercise 8). After the fix, the schema carries an example on every property:

| Request, sent exactly as imported | Before | After |
|---|---|---|
| `POST /menu-items` | 400 (a random price with too many decimals) | 200 Properly works |
| `PATCH /orders/{id}/status` | 409 (a random status, Delivered) | 200 Properly works |

