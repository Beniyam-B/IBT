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
## Final probe (all exercises, against the finished API)

```

Q                                                      Request                                                      Status Result                                                                                    
-                                                      -------                                                      ------ ------                                                                                    
Upload: no token                                       POST /api/v1/menu-items/1/photo                              401                                                                                              
Upload: a customer                                     POST /api/v1/menu-items/1/photo (valid.jpg)                  403                                                                                              
Upload: unverified restaurant, its own item            POST /api/v1/menu-items/13/photo (valid.jpg)                 403                                                                                              
Upload: verified restaurant, another restaurant's item POST /api/v1/menu-items/13/photo (valid.jpg)                 403                                                                                              
Upload: a menu item that does not exist                POST /api/v1/menu-items/9999/photo (valid.jpg)               404    code=MENU_ITEM_NOT_FOUND                                                                  
Validate: no file part                                 POST /api/v1/menu-items/1/photo                              400    code=FILE_MISSING                                                                         
Validate: empty file                                   POST /api/v1/menu-items/1/photo (empty.jpg)                  400    code=FILE_EMPTY                                                                           
Validate: 5 MB + 10 KB                                 POST /api/v1/menu-items/1/photo (big-5mb.jpg)                400    code=FILE_TOO_LARGE                                                                       
Validate: 6 MB                                         POST /api/v1/menu-items/1/photo (big-6mb.jpg)                413    code=PAYLOAD_TOO_LARGE                                                                    
Validate: disallowed extension (.exe)                  POST /api/v1/menu-items/1/photo (setup.exe)                  400    code=FILE_TYPE_NOT_ALLOWED                                                                
Validate: wrong declared type                          POST /api/v1/menu-items/1/photo (valid.jpg)                  400    code=FILE_CONTENT_TYPE_MISMATCH                                                           
Validate: text renamed .jpg                            POST /api/v1/menu-items/1/photo (fake.jpg)                   400    code=FILE_SIGNATURE_MISMATCH                                                              
Validate: executable-like renamed .jpg                 POST /api/v1/menu-items/1/photo (evil.jpg)                   400    code=FILE_SIGNATURE_MISMATCH                                                              
Validate: PNG renamed .jpg                             POST /api/v1/menu-items/1/photo (png-named-jpg.jpg)          400    code=FILE_SIGNATURE_MISMATCH                                                              
Validate: not multipart                                POST /api/v1/menu-items/1/photo                              400    code=FILE_MISSING                                                                         
Names: ../../ in the filename                          POST /api/v1/menu-items/1/photo (../../appsettings.json.jpg) 201    Location=/api/v1/menu-items/1/photo; Content-Type=application/json; charset=utf-8         
Names: upper-case extension                            POST /api/v1/menu-items/1/photo (PHOTO.JPG)                  201    Location=/api/v1/menu-items/1/photo; Content-Type=application/json; charset=utf-8         
Names: third upload (replacement)                      POST /api/v1/menu-items/1/photo (valid.jpg)                  201    Location=/api/v1/menu-items/1/photo; Content-Type=application/json; charset=utf-8         
Cleanup                                                files on disk after 3 uploads to one menu item               -      1 file(s)                                                                                 
Read: menu photo, no token                             GET /api/v1/menu-items/1/photo                               200    Cache-Control=public, max-age=604800; Content-Type=image/jpeg                             
Read: downloaded bytes                                 hash of the download vs the original                         -      identical                                                                                 
Read: item with no photo                               /api/v1/menu-items/2/photo                                   404    code=PHOTO_NOT_FOUND                                                                      
Read: item that does not exist                         /api/v1/menu-items/9999/photo                                404    code=MENU_ITEM_NOT_FOUND                                                                  
Confirm: courier, delivered order                      POST /api/v1/orders/1/confirmation-photo (valid.jpg)         201    Location=/api/v1/orders/1/confirmation-photo; Content-Type=application/json; charset=utf-8
Confirm: courier, order not delivered                  POST /api/v1/orders/2/confirmation-photo (valid.jpg)         409    code=ORDER_NOT_DELIVERED                                                                  
Confirm: customer uploads                              POST /api/v1/orders/1/confirmation-photo (valid.jpg)         403                                                                                              
Confirm: courier, order that does not exist            POST /api/v1/orders/999/confirmation-photo (valid.jpg)       404    code=ORDER_NOT_FOUND                                                                      
Confirm read: the customer who owns the order          GET /api/v1/orders/1/confirmation-photo                      200    Cache-Control=private, no-store; Content-Type=image/jpeg                                  
Confirm read: the order's restaurant                   GET /api/v1/orders/1/confirmation-photo                      200    Cache-Control=private, no-store; Content-Type=image/jpeg                                  
Confirm read: another customer                         GET /api/v1/orders/1/confirmation-photo                      403                                                                                              
Confirm read: no token                                 GET /api/v1/orders/1/confirmation-photo                      401                                                                                              
Confirm read: a courier                                GET /api/v1/orders/1/confirmation-photo                      403                                                                                              
Confirm read: order without a photo                    /api/v1/orders/2/confirmation-photo                          404    code=PHOTO_NOT_FOUND                                                                      
Checks                                                 upload folder under the project?                             -      no                                                                                        
Checks                                                 wwwroot folder exists?                                       -      no                                                                                        
Checks                                                 a server path in any response body?                          -      no                                                                                        
Checks                                                 confirmation download identical to the original?             -      identical                                                                                 


```

- Three uploads to one menu item leave **1** file on disk (exercise 8).
- A filename of `../../appsettings.json.jpg` is stored as a GUID; only its last part is kept as display text.
- The downloaded photo has the same hash as the original, so the rewind fix works.

