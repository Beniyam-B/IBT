# Day 66: WebSockets and real-time

Evidence and decisions for the Day 66 exercises. Everything below was produced by a small test client (`tools/HubProbe`) that connects to the hub exactly as a browser would, and by requests to the running API.
## Exercise 1: the hub

- `OrderHub` is a hub with `[Authorize]`, mapped at `/hubs/orders` beside `MapControllers`. SignalR is part of the ASP.NET Core framework, so there is no package to add.
- A hub is a second front door into the API: nothing from Days 61 and 62 applies to it automatically, so each of those decisions is made again below.
- A new hub instance is created for every message, so the hub keeps nothing in fields.
- Method names (`Watch`, `OrderStatusChanged`) live in one constants class (`HubMethods`), because a typo in a string fails silently.
- `SubUserIdProvider` maps the user id from the `sub` claim. Our tokens keep `sub` as written, so SignalR's default (the NameIdentifier claim) would find nothing and `Clients.User(...)` would reach nobody.
