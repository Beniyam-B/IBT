# Security review (Day 63)

Everything here was tested against my own API, running locally. Probe output: `AddisEats.Api/docs/day63-before.txt` (before any change) and `AddisEats.Api/docs/day63-after.txt` (after all changes).

## Exercise 1: the six threat-model questions (before any change)

| # | Question | What I checked | Answer | Verdict |
|---|---|---|---|---|
| 1 | What can I reach without a token? | Every route with no Authorization header | The five GET browse endpoints (restaurants, menu items) return 200: a public catalogue, on purpose. Register, login, refresh and logout are anonymous by necessity. GET order, POST order and POST menu item return 401. `/admin/stats` returns 401 without the API key. The `/api/v1/debug/*` routes are anonymous but are only mapped in Development. | Fine |
| 2 | What can I reach with the wrong token? | A courier token on POST order, PATCH status, POST menu item, DELETE order | All four return 403. | Fine |
| 3 | What if I change the id? | Dawit reads and cancels Almaz's order 1, Almaz reads order 2, order 999 | 403, 403, 403, and 404 for the order that does not exist. The Day 62 resource handlers hold. | Fine |
| 4 | What if I send extra fields? | `role` on register; `totalEtb`, `customerId`, `isPaid` on an order | All four return 400 validation failed. The request types are allow-lists and unknown JSON members are rejected (stricter than silently discarding). Reading `CreateOrderDto` showed one more problem: it carries `phone`, and orders are owned by phone, so a customer could place an order under someone else's phone. | Gap, fixed in exercise 3 |
| 5 | What if I send far too much? | `limit=1000000`; a 10 MB body; 30 wrong logins in a row | The page size returns 400 INVALID_PAGING (I chose reject over clamp). The 10 MB body was read in full and only then rejected with 400, because the default body limit is 30 MB. All 30 logins returned 401, so there is no rate limit. | Gap, fixed in exercises 6 and 8 |
| 6 | What does the error tell me? | Login with an unknown phone and a wrong password; the deliberate 500; response headers; CORS preflights | Unknown phone and wrong password return the same response, so accounts cannot be enumerated. The 500 body is generic with a trace id and no stack trace. The `Server` header is present, none of the four security headers is set, and HSTS is absent. CORS refused `evil.example` but the origins were hard-coded and every method and header was allowed. The JWT signing key sits in `appsettings.json` and was committed on Day 61. | Gaps, fixed in exercises 4, 5 and 7 |
## Exercise 2: `role` sent to register

| | Result |
|---|---|
| Before | `POST /api/v1/auth/register` with `"role": "Restaurant"` returned 400 validation failed. No user was created. |
| Why | `RegisterDto` only declares `fullName`, `phone` and `password`, and the JSON options reject unknown members. The role is assigned inside `UserStore.Register` and is always Customer. |
| Change | None needed. |
| After | Same 400 (see `docs/day63-after.txt`). |
## Exercise 3: `totalEtb` and `customerId` in an order body

| Field sent | Before | Why |
|---|---|---|
| `totalEtb` | 400 validation failed | Not on `CreateOrderDto`. The total is computed by the server from the menu price, quantity and delivery fee. |
| `customerId` | 400 validation failed | Not on `CreateOrderDto`. |
| `isPaid` | 400 validation failed | Not on `CreateOrderDto`. |

**Gap found while doing this:** `phone` is on `CreateOrderDto`, and an order is owned by its phone, so a customer could place an order under another customer's phone. **Fix:** `[UseCallerPhone]` on `POST /orders` overwrites the body phone with the phone of the logged-in customer. The field is still accepted (existing clients keep working) but ignored. The final probe checks it: Almaz posts an order with Dawit's phone, then Almaz can read it (200) and Dawit cannot (403).
## Exercise 4: CORS

| | Before | After |
|---|---|---|
| Origins | Hard-coded in `Program.cs` (localhost 5173 and 3000) | Read from `Cors:Origins`. `appsettings.json` lists only `https://addiseats.et`; `appsettings.Development.json` adds the two localhost origins. |
| Methods | Any | GET, POST, PATCH, DELETE |
| Headers | Any | Authorization, Content-Type, X-Correlation-Id |
| Credentials | Not allowed | Allowed (only possible because the origins are named) |

`UseCors` already runs before `UseAuthentication`, so the preflight OPTIONS request is answered before authentication. Preflight results are in `docs/day63-after.txt`: `https://evil.example` gets no `Access-Control-Allow-Origin`, `http://localhost:5173` does, and a preflight for PUT gets none.
## Exercise 5: security headers, Server header, HSTS

| Header | Value | Set on |
|---|---|---|
| X-Content-Type-Options | nosniff | every response |
| Referrer-Policy | no-referrer | every response |
| X-Frame-Options | DENY | every response except Swagger UI pages |
| Content-Security-Policy | default-src 'none' | every response except Swagger UI pages |

- The middleware is registered first, so error responses and 401s carry the headers too.
- The Swagger UI pages (development only) are exempt from the strict policy because the UI needs scripts and styles; the API itself returns only JSON.
- The `Server` header is removed (`AddServerHeader = false`).
- HSTS is enabled outside Development only. It cannot be tested on localhost, because it would pin localhost to https.
- Headers as sent are in `docs/day63-after.txt`; the browser network-tab screenshot is `docs/day63-headers.png`.
## Exercise 6: size limits

| Limit | Value | Result when exceeded |
|---|---|---|
| Request body | 2 MB (`RequestLimits.MaxBodyBytes`, also set on Kestrel) | 413 `PAYLOAD_TOO_LARGE` ProblemDetails. Before the change, a 10 MB body was read in full and rejected with 400. |
| Collections in a DTO | No DTO has a collection today (an order holds one item), so there is nothing to cap. Rule for the future: every collection gets `[MaxLength]`. | |
| Page size | `limit` must be 1 to 50 | 400 `INVALID_PAGING`. I chose reject over silent clamping, because a clamp hides the client's mistake. |

Day 64's upload endpoints will raise the body cap for themselves with `[RequestSizeLimit]`; everything else stays at 2 MB.
## Exercise 7: the signing key

| | Before | After |
|---|---|---|
| Where the key lives | A literal in `appsettings.json`, committed and pushed on Day 61 | Development: `dotnet user-secrets` (stored outside the repository). Production: the `Jwt__SigningKey` environment variable. |
| `appsettings.json` | Contained `Jwt:SigningKey` | Contains no key. |
| Missing key | An unclear crypto exception | The app stops at startup with a message that names the setting and never prints a value. |

- **Rotated.** The new key is 48 random bytes, generated on this machine and never written to a file in the repository. Every token signed with the old key is invalid.
- **The old key is still in Git history** (Day 61 and 62 commits and the Day 61 and 62 folders). Removing it in a later commit does not remove it from history, so the old value is treated as leaked. It was a placeholder that was only ever used on my machine, and it is dead. The remedy is the rotation above, not a history rewrite.
- Reading code did not change: `builder.Configuration["Jwt:SigningKey"]` works because only the source moved.
- On a new machine: `dotnet user-secrets set "Jwt:SigningKey" "<48 random bytes, base64>"` in `AddisEats.Api`.
## Exercise 8: rate limits

| Endpoint | Limit | Counted by | When exceeded |
|---|---|---|---|
| `POST /auth/login` and `POST /auth/register` | 5 per minute, shared | client address (no token yet) | 429 `RATE_LIMITED` with a `Retry-After` header |
| `POST /orders` | 10 per minute | the user (`sub` claim); the address only if there is no token | 429 `RATE_LIMITED` with a `Retry-After` header |

- Limits come from `RateLimits:AuthPerMinute` and `RateLimits:OrdersPerMinute`, so production can differ from development without code changes.
- `UseRateLimiter` is placed after `UseAuthentication` (not directly after routing) because the per-user partition needs the authenticated user.
- Refresh and logout are not limited: they need a 64-character random refresh token, which cannot be guessed.
- The limiter keeps its counts in memory, per server instance.
- Results (including the `Retry-After` value and a second user still being served) are in `docs/day63-after.txt`.
