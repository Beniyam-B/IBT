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

