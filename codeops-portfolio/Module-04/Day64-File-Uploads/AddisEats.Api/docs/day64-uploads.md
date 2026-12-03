# Day 64: file uploads

Evidence and decisions for the Day 64 exercises. Probe output is in the tables below.

## Exercise 1: storage

- `IFileStorage` (save, open, delete, each with a `CancellationToken`) and `LocalFileStorage`, registered **scoped**.
- Files are stored in `%LOCALAPPDATA%\AddisEats\uploads` (override with `Storage:Root`): outside the project folder, so nothing is under `wwwroot` and `UseStaticFiles` can never serve them.
- `uploads/` is in `.gitignore`. Even so, the folder is outside the repository.
- `LocalFileStorage` resolves every path with `Path.GetFullPath` and refuses anything outside the root, as a second defence behind generated names.
## Exercise 4: the signature check

A text file and an executable-like file, both renamed to `.jpg` and sent with `Content-Type: image/jpeg`, and a PNG renamed `.jpg`, were uploaded to a menu item. The real JPEG was uploaded too.

```

Q                                     Request                                             Status Result                                                                           
-                                     -------                                             ------ ------                                                                           
Ex4 real JPEG                         POST /api/v1/menu-items/1/photo (valid.jpg)         201    Location=/api/v1/menu-items/1/photo; Content-Type=application/json; charset=utf-8
Ex4 text file renamed .jpg            POST /api/v1/menu-items/1/photo (fake.jpg)          400    code=FILE_SIGNATURE_MISMATCH                                                     
Ex4 executable-like file renamed .jpg POST /api/v1/menu-items/1/photo (evil.jpg)          400    code=FILE_SIGNATURE_MISMATCH                                                     
Ex4 PNG renamed .jpg                  POST /api/v1/menu-items/1/photo (png-named-jpg.jpg) 400    code=FILE_SIGNATURE_MISMATCH                                                     


```

- The renamed files pass the extension and the declared-type checks and are stopped only by the signature check (`FILE_SIGNATURE_MISMATCH`). That is why the extension and the content type are not enough.
- The real JPEG is accepted (201). The first 12 bytes of every upload are read for the signature (a PNG needs 8, WebP 12, JPEG 3).

## Exercise 5: the stream rewind

The first version of `PhotoService` read the signature from the stream and then saved the same stream without `stream.Position = 0`. A real JPEG was uploaded and the stored file opened:

| | Original | Stored (no rewind) |
|---|---|---|
| Size in bytes | 1912 | 1900 |
| First four bytes | FF-D8-FF-E0 (a JPEG signature) | 01-01-00-60 |
| Opening it as an image | opens | Exception calling "FromFile" with "1" argument(s): "Out of memory." |

The upload returned 201, so nothing looked wrong, but the file is missing its first 12 bytes (the ones the signature check consumed), so no viewer can open it. **Fix:** rewind the stream before saving (`stream.Position = 0`). The final probe uploads the same JPEG again, downloads it, and compares file hashes with the original.

## Exercise 7: reading photos back

| Endpoint | Who | Cache-Control |
|---|---|---|
| `GET /api/v1/menu-items/{id}/photo` | anyone | `public, max-age=604800` (seven days) |
| `POST /api/v1/orders/{id}/confirmation-photo` | a courier, and only for a delivered order | - |
| `GET /api/v1/orders/{id}/confirmation-photo` | anyone who may read the order (the customer who owns it, or its restaurant), checked with the same Day 62 handlers as the order itself | `private, no-store` |

The client asks by menu item or order id and never names a stored file, so there is no path to traverse. The bytes are served by our code (not by static files), which is what lets the Day 62 check run. The content type sent is the one verified from the bytes.
