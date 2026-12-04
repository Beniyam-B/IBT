# Day 65: email and notifications

Evidence and decisions for the Day 65 exercises. Test output is in the sections below. Nothing here reaches a real inbox: every address is example.com, the development senders write files to an outbox outside the repository, and no provider credentials exist.
## Exercise 2: the email sender

- `IEmailSender` has one method that returns a `SendResult` (success with the provider's message id, or a transient or permanent failure). A rejected address is an expected outcome, so it is a result and not an exception.
- `EmailMessage` is a record with `To`, `Subject`, `HtmlBody` and `TextBody`. Both bodies are required parameters, so the type itself stops a sender being handed HTML only. `FileEmailSender` also refuses a blank body.
- `FileEmailSender` writes a multipart/alternative `.eml` file (text part and HTML part) with a `Reply-To` of `support@...` (not noreply), a `Message-ID` and a sanitised subject.
- The outbox is `%LOCALAPPDATA%\AddisEats\outbox`, outside the repository, and `outbox/` is also in `.gitignore`.
- The sender is registered scoped. Module 7 swaps the one registration line for a real provider, whose credentials belong in user secrets, not `appsettings.json`. No provider is used today, so there are no credentials anywhere.
## Exercise 3 and 4: a hostile name in the template

A customer was seeded whose stored name is `Hana <b>Tadesse</b> <script>alert(1)</script>` (phone 0911000003, order 3). The first version of the renderer substituted values as they were. The rendered parts of the .eml:

| Part | Before (no encoding) |
|---|---|
| HTML | `<p>Dear Hana <b>Tadesse</b> <script>alert(1)</script>,</p>` |
| Text | `Dear Hana <b>Tadesse</b> <script>alert(1)</script>,` |

The script tag is inside the HTML body exactly as the customer typed it, so a mail client that renders HTML would run or display it. **Fix:** every value is HTML-encoded at the moment it is substituted into the HTML part (`WebUtility.HtmlEncode`). The stored value stays as it is, because it is correct and only unsafe in an HTML context. The plain-text part strips markup instead of encoding it, because `&lt;` looks broken to a reader. Subject lines and every address go through `Clean.Header`, which removes control characters so a newline cannot add headers.

### After the fixes (exercises 4 and 5, same order 3)

| Part | After |
|---|---|
| HTML greeting | `<p>Dear Hana &lt;b&gt;Tadesse&lt;/b&gt; &lt;script&gt;alert(1)&lt;/script&gt;,</p>` |
| Text greeting | `Dear Hana Tadesse,` |
| Text, order line | `Your order AE-2026-0003 from Addis Ababa Restaurant for 530.50 ETB is confirmed.` |
| Text, time line | `Placed at 19:40, 1 December 2026.` |
| Subject header in the .eml | `Subject: Your Addis Eats order is confirmed` |

The HTML greeting now shows the tags as harmless text (`&lt;`, `&gt;`), and the text part keeps only the name. The generated .eml is a multipart/alternative message (`Content-Type: multipart/alternative; boundary="=_ae_7d68c5753c15480d9d8f476487fbc505"`).

## Exercise 5: formatting for Addis Ababa

| | Before | After |
|---|---|---|
| Total | `Your order AE-3 from Addis Ababa Restaurant for 530.50 is confirmed.` | `Your order AE-2026-0003 from Addis Ababa Restaurant for 530.50 ETB is confirmed.` |
| Placed at | `Placed at 2026-12-01T16:40:00.0000000Z.` | `Placed at 19:40, 1 December 2026.` |

- Money is a decimal all the way and is formatted once, at the edge, as `N2` with the invariant culture plus " ETB" (530.50 ETB).
- The order is stored in UTC. Ethiopia is UTC+3 all year, so 16:40 UTC is shown as 19:40. An email that said 16:40 would simply be wrong.
- The reference is `AE-<year>-<id padded to 4>` (for example AE-2026-0003): it can be read aloud on a phone call, and unlike the integer id it does not reveal how many orders we have taken.
- The subject stays generic: no name, amount or area.

## Exercise 6: retry, backoff and an idempotency key

| Scenario | What the dispatcher did | `.eml` files in the outbox |
|---|---|---|
| A: the first two sends time out, the third works (order 1) | Sent, attempts 3 | 1 |
| B: the same notification is dispatched again (duplicate event or a retry of a send that worked) | Duplicate, attempts 3 | 1 |
| C: every attempt times out (order 2) | DeadLettered, attempts 5 (dead letters now: 1) | 1 |

- **Exactly one message** comes out of A and B together. The idempotency key (`kind:order:recipient:channel`) is claimed before the first attempt, so a second dispatch finds it and does not send.
- **Backoff:** the wait doubles after each failed attempt (1, 2, 4, 8 seconds in production; `RetryBaseSeconds` is 0.25 in Development so a test is quick). Retrying immediately would make an outage worse.
- **Cap:** at most 5 attempts (`MaxAttempts`), then the notification is moved to the dead-letter table for a person to look at. Infinite retries hide problems.
- **What is retried:** timeouts and unexpected errors (transient). A permanent failure (an invalid address, bad credentials) is never retried; it is dead-lettered at once.
- **Logging:** every attempt is logged with the kind, order id and channel, and never an address or a body. The logs carry the correlation id when an event is handled for a request (Exercise 7).
- `SendFaults` exists only to simulate timeouts in the development test endpoint.

## Exercise 8: the SMS body and its length

The order-confirmed SMS for order 1, rendered from a template like the email:

| Language | Text | Characters | Encoding | Messages billed |
|---|---|---|---|---|
| English | Addis Eats: order AE-2026-0001 confirmed. Addis Ababa Restaurant, 370.00 ETB. | 77 | GSM-7 | 1 |
| Amharic | አዲስ ኢትስ: ትዕዛዝ AE-2026-0001 ተረጋግጧል። Addis Ababa Restaurant፣ 370.00 ETB። | 70 | UCS-2 | 1 |

**In Amharic the limit drops from 160 to 70 characters, because Ethiopic script forces UCS-2 encoding, so the same message can cost two SMS where the English one costs one.** (The Amharic wording is an example and should be checked by a native speaker before it is used.)

- The number is normalised first: `0911...`, `0711...`, `251...` and `+251...` all become `+251...`. Anything that is not an Ethiopian mobile number is a permanent failure.
- No link, no HTML, no images, and never a token or a password: a message on a lock screen is not a private channel.
- `FileSmsSender` writes a text file to the outbox instead of sending, and records the character count and encoding in it.

## Exercise 7: events instead of direct calls

- `OrderService` now depends on one thing, `IEventBus`, and states facts: `OrderPlaced`, `OrderStatusChanged` (with the previous and new status) and `OrderCancelled`. Cancelling an order that is already cancelled raises nothing, so a repeated DELETE cannot notify twice.
- **Mentions of email, SMS, notification, template or SMTP in `OrderService.cs`: 0.** (Checked with a text search when this commit was made.)
- `OrderNotificationHandler` is the only class that knows the matrix. It listens for the three events, decides who to tell and on which channel, renders the template, and hands the message to the dispatcher from exercise 6.
- Raising an event only writes to an in-memory queue. A hosted service (`EventDispatcherService`) reads the queue and runs the handlers, each in its own try/catch, so no request waits for a message to be sent. Day 68 replaces the queue with real background jobs; `OrderService` and the handler do not change.
- Day 66 plugs in here: the live-status hub is simply another `IEventHandler<OrderStatusChanged>`.

