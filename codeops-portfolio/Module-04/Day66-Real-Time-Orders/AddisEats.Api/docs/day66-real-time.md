# Day 66: WebSockets and real-time

Evidence and decisions for the Day 66 exercises. Everything below was produced by a small test client (`tools/HubProbe`) that connects to the hub exactly as a browser would, and by requests to the running API.
## Exercise 1: the hub

- `OrderHub` is a hub with `[Authorize]`, mapped at `/hubs/orders` beside `MapControllers`. SignalR is part of the ASP.NET Core framework, so there is no package to add.
- A hub is a second front door into the API: nothing from Days 61 and 62 applies to it automatically, so each of those decisions is made again below.
- A new hub instance is created for every message, so the hub keeps nothing in fields.
- Method names (`Watch`, `OrderStatusChanged`) live in one constants class (`HubMethods`), because a typo in a string fails silently.
- `SubUserIdProvider` maps the user id from the `sub` claim. Our tokens keep `sub` as written, so SignalR's default (the NameIdentifier claim) would find nothing and `Clients.User(...)` would reach nobody.
### Exercise 1 evidence: an unauthenticated connection is refused

```
[unauth] REFUSED HttpRequestException: Response status code does not indicate success: 401 (Unauthorized).
```

## Exercise 2: the token in the query string, only for /hubs

Validation is unchanged (same issuer, audience, lifetime and signing key); only the place the token is read from differs.

| Request | Result |
|---|---|
| A valid token in `?access_token=` on an API route (`GET /api/v1/orders/3`) | 401 (ignored: the query string is read only for /hubs) |
| A valid token in `?access_token=` on the hub negotiation | 200 |
| The hub negotiation with no token | 401 |
| The hub negotiation with a garbage token | 401 |

**Why the path check matters, in one line:** proxies and servers log URLs, so a token accepted from the query string on every path would turn every log into a source of working credentials and let a leaked URL call any API route, whereas limiting it to /hubs confines that risk to the one place that needs it (the 15-minute lifetime from Day 61 does a second job here).

The browser origin of the demo page is allowed by the CORS policy from Day 63, which now also lists the two headers the SignalR JavaScript client sends (`X-SignalR-User-Agent`, `X-Requested-With`). Nothing logs the query string: the timing middleware writes the path only, and the framework categories are at Warning.

