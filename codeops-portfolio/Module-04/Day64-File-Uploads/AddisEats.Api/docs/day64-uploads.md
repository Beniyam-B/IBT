# Day 64: file uploads

Evidence and decisions for the Day 64 exercises. Probe output is in the tables below.

## Exercise 1: storage

- `IFileStorage` (save, open, delete, each with a `CancellationToken`) and `LocalFileStorage`, registered **scoped**.
- Files are stored in `%LOCALAPPDATA%\AddisEats\uploads` (override with `Storage:Root`): outside the project folder, so nothing is under `wwwroot` and `UseStaticFiles` can never serve them.
- `uploads/` is in `.gitignore`. Even so, the folder is outside the repository.
- `LocalFileStorage` resolves every path with `Path.GetFullPath` and refuses anything outside the root, as a second defence behind generated names.
