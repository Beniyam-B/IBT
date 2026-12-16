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

## Results

Before any change (`docs/day63-before.txt`):

```

Q                  Request                                           Status                  Body                                                                                                                                                                   
-                  -------                                           ------                  ----                                                                                                                                                                   
Q1 no token        GET /api/v1/restaurants                           200                     {"data":[{"id":8,"name":"Abay Restaurant","address":"Megenagna","phone":"0911000123","isAc...                                                                          
Q1 no token        GET /api/v1/menu-items                            200                     {"data":[{"id":19,"restaurantId":4,"name":"Sambusa","category":"Snacks","priceEtb":40},{"i...                                                                          
Q1 no token        GET /api/v1/orders/1                              401                                                                                                                                                                                            
Q1 no token        POST /api/v1/orders                               401                                                                                                                                                                                            
Q1 no token        POST /api/v1/menu-items                           401                                                                                                                                                                                            
Q1 no token        GET /admin/stats                                  401                     {"type":"https://addiseats.et/errors/unauthenticated","title":"A valid API key is required...                                                                          
Q1 no token        GET /api/v1/debug/throw                           500                     {"type":"https://addiseats.et/errors/internal-error","title":"Something went wrong on our ...                                                                          
Q2 courier         POST /api/v1/orders                               403                                                                                                                                                                                            
Q2 courier         PATCH /api/v1/orders/1/status                     403                                                                                                                                                                                            
Q2 courier         POST /api/v1/menu-items                           403                                                                                                                                                                                            
Q2 courier         DELETE /api/v1/orders/1                           403                                                                                                                                                                                            
Q3 id swap         GET /api/v1/orders/1                              403                                                                                                                                                                                            
Q3 id swap         GET /api/v1/orders/2                              403                                                                                                                                                                                            
Q3 id swap         DELETE /api/v1/orders/1                           403                                                                                                                                                                                            
Q3 id swap         GET /api/v1/orders/999                            404                     {"type":"https://addiseats.et/errors/order-not-found","title":"The order was not found.","...                                                                          
Q4 baseline        POST /api/v1/orders                               201                     {"id":3,"restaurantId":1,"menuItemId":1,"quantity":2,"totalEtb":370,"status":"Placed","pla...                                                                          
Q4 extra field     POST /api/v1/auth/register                        400                     {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                                                                          
Q4 extra field     POST /api/v1/orders                               400                     {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                                                                          
Q4 extra field     POST /api/v1/orders                               400                     {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                                                                          
Q4 extra field     POST /api/v1/orders                               400                     {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                                                                          
Q5 page size       GET /api/v1/restaurants?limit=1000000             400                     {"type":"https://addiseats.et/errors/invalid-paging","title":"The page or limit is out of ...                                                                          
Q5 10 MB body      POST /api/v1/orders                               400                     {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                                                                          
Q5 30 wrong logins POST /api/v1/auth/login x30                       401 x30                 (any 429 means a limit exists)                                                                                                                                         
Q6 leaks           POST /api/v1/auth/login                           401                     {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.2","title":"Invalid credentials ...                                                                          
Q6 leaks           POST /api/v1/auth/login                           401                     {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.2","title":"Invalid credentials ...                                                                          
Q6 headers         GET /api/v1/restaurants                           -                       Server PRESENT; X-Powered-By absent; X-Content-Type-Options absent; X-Frame-Options absent; Referrer-Policy absent; Content-Security-Policy absent;                    
                                                                                             Strict-Transport-Security absent                                                                                                                                       
Q6 CORS preflight  OPTIONS /api/v1/orders from https://evil.example  HTTP/1.1 204 No Content Allow-Origin: (none)                                                                                                                                                   
Q6 CORS preflight  OPTIONS /api/v1/orders from http://localhost:5173 HTTP/1.1 204 No Content Allow-Origin: http://localhost:5173                                                                                                                                    



```

After all changes (`docs/day63-after.txt`):

```

Q                                            Request                                                     Status                         Body                                                                                                                        
-                                            -------                                                     ------                         ----                                                                                                                        
Regression                                   GET /api/v1/orders/1                                        401                                                                                                                                                        
Regression                                   GET /api/v1/orders/1                                        403                                                                                                                                                        
Regression                                   POST /api/v1/menu-items                                     403                                                                                                                                                        
Ex2 role in register                         POST /api/v1/auth/register                                  400                            {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                               
Ex3 totalEtb                                 POST /api/v1/orders                                         400                            {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                               
Ex3 customerId                               POST /api/v1/orders                                         400                            {"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation er...                               
Ex3 Almaz posts with Dawit's phone, reads it GET /api/v1/orders/3                                        200                            {"id":3,"restaurantId":1,"menuItemId":1,"quantity":2,"totalEtb":370,"status":"Placed","pla...                               
Ex3 ...and Dawit cannot read it              GET /api/v1/orders/3                                        403                                                                                                                                                        
Ex4 CORS preflight                           OPTIONS POST from https://evil.example                      HTTP/1.1 204 No Content        Allow-Origin: (none)                                                                                                        
Ex4 CORS preflight                           OPTIONS POST from http://localhost:5173                     HTTP/1.1 204 No Content        Allow-Origin: http://localhost:5173                                                                                         
Ex4 CORS preflight                           OPTIONS PUT from http://localhost:5173                      HTTP/1.1 204 No Content        Allow-Origin: http://localhost:5173                                                                                         
Ex5 headers                                  GET /api/v1/restaurants                                     200                            Server absent; X-Content-Type-Options: nosniff; X-Frame-Options: DENY; Referrer-Policy: no-referrer;                        
                                                                                                                                        Content-Security-Policy: default-src 'none'                                                                                 
Ex5 headers                                  GET /api/v1/orders/1 (a 401)                                401                            Server absent; X-Content-Type-Options: nosniff; X-Frame-Options: DENY; Referrer-Policy: no-referrer;                        
                                                                                                                                        Content-Security-Policy: default-src 'none'                                                                                 
Ex5 Swagger UI still works                   GET /swagger/index.html                                     200                            <!-- HTML for static distribution bundle build --> <!DOCTYPE html> <html lang="en"> <head>...                               
Ex6 10 MB body                               POST /api/v1/orders                                         413                            {"type":"https://addiseats.et/errors/payload-too-large","title":"The request body is too l...                               
Ex6 page size                                GET /api/v1/restaurants?limit=1000000                       400                            {"type":"https://addiseats.et/errors/invalid-paging","title":"The page or limit is out of ...                               
Ex8 orders limit                             POST /api/v1/orders x12 as Dawit                            201 x10, 429 x2                10 per minute per user                                                                                                      
Ex8 a different user is still served         POST /api/v1/orders                                         201                            {"id":14,"restaurantId":1,"menuItemId":1,"quantity":2,"totalEtb":370,"status":"Placed","pl...                               
Ex8 login limit                              POST /api/v1/auth/login x30 (after 3 logins and a register) 401 x1, 429 x29                5 per minute per address, shared with register                                                                              
Ex8 rejection                                POST /api/v1/auth/login (over the limit)                    HTTP/1.1 429 Too Many Requests Retry-After: 60 seconds                                                                                                     



```
## Security checklist

| Area | Requirement | Status | Evidence |
|---|---|---|---|
| Identity | Framework password hasher, no user enumeration, short-lived tokens, rotating refresh | Done (Day 61) | Exercise 1, question 6 |
| Permission | Every endpoint protected or anonymous on purpose, FallbackPolicy, resource handlers | Done (Day 62) | Exercise 1, questions 1 to 3 |
| Input | No identity, money or permission field bound from a body; every size capped; DTOs never entities | Done | Exercises 2, 3 and 6 (the order phone now comes from the token) |
| Transport | HTTPS redirect and HSTS outside Development; CORS naming its origins from configuration; four headers; no Server header | Done | Exercises 4 and 5 |
| Abuse | Limits on auth and ordering, Retry-After, per-user partition where a token exists | Done | Exercise 8 |
| Secrets | Nothing in the repository; user secrets in development; environment variable in production | Done for the current code | Exercise 7 |
| Disclosure | No stack trace in a response, no token or personal data in a log, a trace id on every error | Done (Days 55, 58, 60, 61) | Exercise 1, question 6 |
| Evidence | The six answers written down | Done | Exercise 1 |

## Remaining risks

- HSTS cannot be tested on localhost, because it is production-only by design.
- The rate limiter keeps counts in memory per server instance. Behind a reverse proxy the client address needs forwarded-headers configuration (Module 7).
- The retired placeholder key is still in Git history and in the Day 61 and 62 folders. It was only ever used on my machine and is dead.
- Users and refresh tokens are in memory and are lost on restart (until Module 5).
- A courier cannot be restricted to "assigned orders" until orders have a courier assignment (Module 5).
- The `/api/v1/debug/*` routes exist in Development only.
## Uploads (Day 64)

| Risk | Defence |
|---|---|
| A renamed executable | Extension allow-list, declared-type check, and a check of the real first bytes. A text file and an executable-like file renamed `.jpg` are refused. |
| Path traversal and overwriting | The stored name is a GUID plus an extension from our own allow-list. `LocalFileStorage` also refuses any resolved path outside its root. A filename of `../../x.jpg` is kept as display text only. |
| Files served without a check | Stored outside the project and never under `wwwroot`; read only through endpoints that run the Day 62 authorization first. |
| A private photo cached | `Cache-Control: private, no-store` on confirmations; `public` only on menu photos. |
| Resource exhaustion | 5 MB per file, and the 2 MB body cap stays on every other endpoint. |
| Leaking server details | Errors carry a code and a trace id, never a path or an exception message. The API never returns the stored name. |
| Orphan files | Replacing a photo deletes the old file; a failed row write deletes the new file. |
| Photos committed to git | The upload folder is outside the repository and `uploads/` is in `.gitignore`. |
## Notifications (Day 65)

| Risk | Defence |
|---|---|
| Script or markup in a customer's name reaching an HTML email | Every value is HTML-encoded as it enters the HTML part; the text part strips markup. The stored name is left unchanged. Shown with a seeded hostile name in `docs/samples/order-confirmed-hostile-name.eml`. |
| Header injection through a subject or address | Subjects and addresses pass through `Clean.Header`, which removes control characters. |
| Personal data on a lock screen | Subject lines are generic; names, amounts and areas appear only in the body. A test checks every subject. |
| A customer receiving the same message twice | One idempotency key per notification, claimed before the first attempt. |
| Retrying forever, or retrying what can never work | Five attempts with exponential backoff; permanent failures are dead-lettered immediately. |
| Test emails in git | The outbox is outside the repository and `outbox/` is gitignored. Seed data uses example.com addresses only. |
| Provider credentials | None exist today. A future provider's credentials go in user secrets. |
| A slow provider slowing the API | Events are queued; no request waits for a message. |
| Debug routes in production | The notification debug routes return 404 outside Development and are not in Swagger. |
| Leaking details in logs | Logs carry the kind, order id and channel only; never an address, a phone number or a body. |
## Real-time hub (Day 66)

- **Payloads:** a hub pushes only a change (order id, new status, timestamp, sequence) as a DTO, and the restaurant's copy adds the items and the delivery area. Never an entity, a token, a phone number, an address or an amount; a test scans every pushed payload for those.
- **Group joins:** every `Watch` is authorized with the Day 62 `OrderOp.Read` resource handlers and refused with a `HubException` that is identical for a missing order and for someone else's order, so the hub neither leaks data (BOLA over WebSockets) nor reveals which ids exist. The query-string token is read for `/hubs` paths only.

| Risk | Defence |
|---|---|
| An unauthenticated or token-less connection | `[Authorize]` on the hub: 401 at negotiation. |
| A token in a URL ending up in logs | Accepted from the query string for `/hubs` only; short 15-minute tokens; nothing logs the query string. |
| One customer watching another's order | The group join is authorized against the order (before: the second customer received the updates; after: refused). |
| Data leaking in a broadcast | One group and one DTO per role; no `Clients.All`. |
| A reconnected client silently seeing nothing, or stale data | Re-join on reconnect and an HTTP refetch; the database stays the source of truth. |
| Something important reaching the customer only over a socket | It does not: the SMS and email from Day 65 are the guaranteed path, the socket is the fast path. |
## AI model integration (Day 67)

| Risk | Defence |
|---|---|
| Prompt injection from a customer's text | No mechanism fully separates instruction from data in a prompt, so the damage is bounded instead: instructions in the system message, the complaint delimited and declared to be data, no secret in the prompt, and the output validated down to one of six labels. The worst case is a misrouted complaint (shown with three hostile complaints). |
| Model output rendered or trusted | Never rendered, never executed, never stored unvalidated, never used for any permission decision. An unknown category becomes `Other`; a reply with no usable JSON is `AI_UNPARSEABLE`. |
| Personal data sent to a third party | Phone numbers, emails, addresses and long numbers are stripped before the call (checked: the provider saw none). Only the complaint text is sent, never an entity or a row. |
| A leaked key | `Ai:ApiKey` is read from user secrets and is not in any committed settings file (the build script refuses to continue if it is). The key is never in a prompt. |
| A hung provider holding a thread | An explicit timeout (3 s in development, 10 s in production), at most three attempts, a timeout retried once, and degradation to the default queue. |
| Runaway cost | `max_tokens` 60, temperature 0, a cache by content hash (failures never cached), token counts logged, and a feature flag that switches every AI call off. |
| The prompt or text ending up in a log | Only lengths, token counts, the routing and the correlation id are logged. |
| The model making a decision | It cannot: it returns one of six labels, and nothing else it says is used. Permission stays deterministic (Day 62). |
## Background jobs (Day 68)

| Risk | Defence |
|---|---|
| A flood of events exhausting memory | Both queues are bounded (1000). The job queue makes a producer wait; the event queue drops and logs rather than ever blocking a request. |
| A single failing job stopping all the others | Each job runs in its own scope with its own try/catch; the failure is counted and logged, and the worker carries on. |
| A job running twice (a retry, a restart, two instances) | Every job is idempotent: notifications and digests are keyed, deleting a missing file is a no-op. |
| A hung application during a deployment | Every `await` in a background loop takes the stopping token; the shutdown budget is explicit (10 seconds) and measured. |
| Personal data in logs from jobs | Job names carry ids only (`notify:OrderPlaced:5`); file names, addresses and message bodies are never logged. |
| A job acting with a request's identity or cancellation | No request token is ever captured; the worker supplies its own. |
| Lost updates on shared state | Counters use `Interlocked`; stores use a lock or a concurrent collection (the known gap is documented). |
| Debug routes in production | The job debug routes return 404 outside Development and are not in Swagger. |
## Background jobs (Day 68)

| Risk | Defence |
|---|---|
| A flood of events exhausting memory | Both queues are bounded (1000). The job queue makes a producer wait; the event queue drops and logs rather than ever blocking a request. |
| A single failing job stopping all the others | Each job runs in its own scope with its own try/catch; the failure is counted and logged, and the worker carries on. |
| A job running twice (a retry, a restart, two instances) | Every job is idempotent: notifications and digests are keyed, deleting a missing file is a no-op. |
| A hung application during a deployment | Every `await` in a background loop takes the stopping token; the shutdown budget is explicit (10 seconds) and measured. |
| Personal data in logs from jobs | Job names carry ids only (`notify:OrderPlaced:5`); file names, addresses and message bodies are never logged. |
| A job acting with a request's identity or cancellation | No request token is ever captured; the worker supplies its own. |
| Lost updates on shared state | Counters use `Interlocked`; stores use a lock or a concurrent collection (the known gap is documented). |
| Debug routes in production | The job debug routes return 404 outside Development and are not in Swagger. |