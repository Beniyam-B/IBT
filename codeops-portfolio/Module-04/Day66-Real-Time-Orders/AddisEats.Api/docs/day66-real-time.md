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

## Exercise 3: Watch and the push

- `Watch(orderId)` joins a group named for the order. `OrderHubNotifier` handles the same `OrderStatusChanged` event as the SMS channel (Day 65) and pushes to the group. `OrderService` is unchanged.
- Three roles need different data, so there are different groups (`order-N-customer`, `order-N-restaurant`) and different DTOs. The customer receives the order id, the new status, a timestamp and a sequence number; the restaurant also receives the items and the delivery area. No entity, no phone number, no token, no money.
- The push is registered before the notification handler, so it never waits behind an email retry.

The customer who owns order 3 was watching when the restaurant moved it to Preparing (HTTP 200). What her client received, with no request:

```
[hana] EVENT {"orderId":3,"status":"Preparing","changedAtUtc":"2026-12-05T13:23:02.6978027Z","sequence":639320737826978027}
```

## Exercise 5: a customer watching someone else's order (BOLA over a socket)

The second customer (Dawit) invokes `Watch(3)`, but order 3 belongs to another customer.

| | Before the check | After the check |
|---|---|---|
| `Watch(3)` as the second customer | [dawit] WATCH ok | [dawit] WATCH refused: An unexpected error occurred invoking 'Watch' on the server. HubException: Not permitted. |
| Events the second customer received when the restaurant moved the order | 1 (he saw the other customer's order change) | 0 |

Before the check, any signed-in user could join any order's group and read its updates. The fix uses the Day 62 `OrderOp.Read` resource handlers completely unchanged, so the hub and the controller can never disagree about who may see an order. The refusal is a `HubException` (the only exception type whose message reaches the client) and is the same message whether the order does not exist or is not yours, so the hub does not reveal which ids exist.

What each watcher received when the restaurant moved order 3 to Preparing (HTTP 200):

| Watcher | Payload |
|---|---|
| The customer who owns the order | `[hana] EVENT {"orderId":3,"status":"Preparing","changedAtUtc":"2026-12-05T13:23:28.5667713Z","sequence":639320738085667713}` |
| The restaurant that owns the order | `[yod] EVENT {"orderId":3,"status":"Preparing","changedAtUtc":"2026-12-05T13:23:28.5667713Z","sequence":639320738085667713,"items":"1 x Buna","area":"Bole"}` |
| The second customer | nothing |

No payload contains a phone number, a token, an entity field or an amount (checked in the test: 0 matches). The restaurant sees the items and the delivery area; the customer sees only the change.

## Exercise 6: killing the connection

Two clients watched order 3. The API process was stopped and started again, which drops every socket. Both clients reconnected on their own (automatic reconnect with waits of 0, 2, 5 and then 10 seconds). Then the restaurant moved the order to Preparing (HTTP 200).

**Client A reconnects and does nothing else (what the first version of the client did):**

```
[noRejoin] WATCH ok
[noRejoin] RECONNECTING
[noRejoin] RECONNECTED
```

**Client B also re-joins the group when it reconnects (the fix, in `useOrderStatus.js` and the demo page):**

```
[rejoin] WATCH ok
[rejoin] RECONNECTED
[rejoin] WATCH ok
[rejoin] REFETCH status=Placed
[rejoin] EVENT {"orderId":3,"status":"Preparing","changedAtUtc":"2026-12-05T13:23:59.7758681Z","sequence":639320738397758681}
```

A received 0 updates and B received 1. A reconnection is a new connection with a new id and no group membership, so client A's socket was open and completely silent, which looks exactly like a bug in the server. Re-joining on `onreconnected` fixes it.

## Exercise 7: refetch over HTTP after reconnecting

A client went offline, the restaurant moved the order to OnTheWay while it was away, and then the client came back and re-joined:

```
[gap] WATCH ok
[gap] OFFLINE
[gap] WHILE OFFLINE the restaurant moved the order to OnTheWay (HTTP 200)
[gap] WATCH ok
[gap] BACK ONLINE and re-joined
[gap] EVENTS RECEIVED after coming back: 0
[gap] HTTP REFETCH status=OnTheWay
```

**What it would have missed without the refetch:** the change that happened while it was away. The re-join only brings future updates, the socket delivers at most once and never replays, so the client would have kept showing the old status ([gap] HTTP REFETCH status=OnTheWay is what the database says) until the next change. The hook and demo page therefore call `GET /api/v1/orders/{id}` after re-joining, and the demo page polls every 15 seconds and says so when the connection cannot be restored.


## Exercise 4: the Module 3 frontend connects to the hub

A copy of the Module 3 Next.js app is in `addis-eats-live/` (the original in Module 3 is untouched). Three changes, and the rest of the app is as it was:

- `src/lib/useLiveOrder.js`: a hook that connects with `accessTokenFactory`, automatic reconnect (0, 2, 5 and 10 seconds), re-joins the group when it reconnects, refetches the order over HTTP after connecting and reconnecting, ignores an update with an older sequence number, and stops the connection when the component unmounts. It maps the .NET status names to the words this app already uses (Placed to PENDING, OnTheWay to ON THE WAY, and so on).
- `src/app/track/[id]/TrackView.jsx` and `page.js`: the page calls the hook, and when a live order id is configured the hub replaces the old server-sent-events source.
- `src/app/api/live-token/route.js`: gives the signed-in browser a token for the .NET API. The two apps have separate users and orders, so this app logs in to the .NET API from its server with a demo account kept in `.env.local` (not committed; `.env.local.example` shows the shape). The token is cached for ten minutes because the .NET login is limited to five per minute. When this app's own login moves to the .NET API, each user logs in there directly and this route is deleted.

**Limitation, stated plainly:** every signed-in user of the frontend sees the status of the one configured .NET order (`LIVE_ORDER_ID`, order 3). It demonstrates the live connection; it is not a finished integration of the two apps' orders.


## Exercise 4: the Module 3 frontend connects to the hub

A copy of the Module 3 Next.js app is in `addis-eats-live/` (the original in Module 3 is untouched). Three changes, and the rest of the app is as it was:

- `src/lib/useLiveOrder.js`: a hook that connects with `accessTokenFactory`, automatic reconnect (0, 2, 5 and 10 seconds), re-joins the group when it reconnects, refetches the order over HTTP after connecting and reconnecting, ignores an update with an older sequence number, and stops the connection when the component unmounts. It maps the .NET status names to the words this app already uses (Placed to PENDING, OnTheWay to ON THE WAY, and so on).
- `src/app/track/[id]/TrackView.jsx` and `page.js`: the page calls the hook, and when a live order id is configured the hub replaces the old server-sent-events source.
- `src/app/api/live-token/route.js`: gives the signed-in browser a token for the .NET API. The two apps have separate users and orders, so this app logs in to the .NET API from its server with a demo account kept in `.env.local` (not committed; `.env.local.example` shows the shape). The token is cached for ten minutes because the .NET login is limited to five per minute. When this app's own login moves to the .NET API, each user logs in there directly and this route is deleted.

**Limitation, stated plainly:** every signed-in user of the frontend sees the status of the one configured .NET order (`LIVE_ORDER_ID`, order 3). It demonstrates the live connection; it is not a finished integration of the two apps' orders.


## Exercise 4: the Module 3 frontend connects to the hub

A copy of the Module 3 Next.js app is in `addis-eats-live/` (the original in Module 3 is untouched). Three changes, and the rest of the app is as it was:

- `src/lib/useLiveOrder.js`: a hook that connects with `accessTokenFactory`, automatic reconnect (0, 2, 5 and 10 seconds), re-joins the group when it reconnects, refetches the order over HTTP after connecting and reconnecting, ignores an update with an older sequence number, and stops the connection when the component unmounts. It maps the .NET status names to the words this app already uses (Placed to PENDING, OnTheWay to ON THE WAY, and so on).
- `src/app/track/[id]/TrackView.jsx` and `page.js`: the page calls the hook, and when a live order id is configured the hub replaces the old server-sent-events source.
- `src/app/api/live-token/route.js`: gives the signed-in browser a token for the .NET API. The two apps have separate users and orders, so this app logs in to the .NET API from its server with a demo account kept in `.env.local` (not committed; `.env.local.example` shows the shape). The token is cached for ten minutes because the .NET login is limited to five per minute. When this app's own login moves to the .NET API, each user logs in there directly and this route is deleted.

**Limitation, stated plainly:** every signed-in user of the frontend sees the status of the one configured .NET order (`LIVE_ORDER_ID`, order 3). It demonstrates the live connection; it is not a finished integration of the two apps' orders.

