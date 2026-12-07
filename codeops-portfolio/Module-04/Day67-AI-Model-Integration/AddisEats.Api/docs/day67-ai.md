# Day 67: AI model integration

Evidence and decisions for the Day 67 exercises. A model is a slow, paid, non-deterministic HTTP dependency that returns untrusted text, so everything below is a discipline the project already had, applied to a stranger.

**Which "model" produced this evidence.** The tests ran against the development stand-in at `/api/v1/debug/ai`, an OpenAI-compatible endpoint inside this API that answers like a small model (and, for the hostile complaints, like a model that *obeys* the injection, which is the worst case the validation has to survive). It is labelled as such wherever it matters. To run the same flow against a real provider, set `Ai:BaseUrl`, `Ai:Model` and `Ai:ApiKey` in user secrets (see the README).
## Exercise 1: the complaint endpoint

`POST /api/v1/orders/{id}/complaints` is authorized against the order with the same resource check as reading it (Day 62), validated (Day 58), stored first (Day 55), and answers 201 with a `Location` header before any model is contacted. The customer sees only `Received`; the routing is internal.

| Request | Result |
|---|---|
| The customer who placed order 1 | 201 in 0.211009 s |
| The same customer reads it back | 200 |
| A different customer | 403 |
| An order that does not exist | 404 ORDER_NOT_FOUND |
| A restaurant | 403 |
| No token | 401 |
| Text of two characters | 400 |
| A body that tries to choose the category itself | 400 (the request type has one field, the text) |

