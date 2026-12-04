# Day 65: email and notifications

Evidence and decisions for the Day 65 exercises. Test output is in the sections below. Nothing here reaches a real inbox: every address is example.com, the development senders write files to an outbox outside the repository, and no provider credentials exist.
## Exercise 2: the email sender

- `IEmailSender` has one method that returns a `SendResult` (success with the provider's message id, or a transient or permanent failure). A rejected address is an expected outcome, so it is a result and not an exception.
- `EmailMessage` is a record with `To`, `Subject`, `HtmlBody` and `TextBody`. Both bodies are required parameters, so the type itself stops a sender being handed HTML only. `FileEmailSender` also refuses a blank body.
- `FileEmailSender` writes a multipart/alternative `.eml` file (text part and HTML part) with a `Reply-To` of `support@...` (not noreply), a `Message-ID` and a sanitised subject.
- The outbox is `%LOCALAPPDATA%\AddisEats\outbox`, outside the repository, and `outbox/` is also in `.gitignore`.
- The sender is registered scoped. Module 7 swaps the one registration line for a real provider, whose credentials belong in user secrets, not `appsettings.json`. No provider is used today, so there are no credentials anywhere.
