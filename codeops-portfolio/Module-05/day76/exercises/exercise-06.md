# Exercise 6 - Trace the API Conversions

Endpoint selected: POST /api/v1/orders

## Eight steps

| Step | Conversion | What can silently break |
|---|---|---|
| 1. Receive raw bytes | HTTP request bytes arrive at the API | Incorrect content type or encoding may cause decoding problems. |
| 2. Deserialize | UTF-8 JSON bytes become a request object | Invalid JSON or an unexpected number representation may fail. |
| 3. Validate | Request object is checked against the order schema | Missing fields, invalid quantities or extra properties may pass if validation is incomplete. |
| 4. Normalise | Phone and other accepted values become canonical forms | A phone number may be stored in multiple formats or a timestamp may lose its UTC zone. |
| 5. Map to a domain type | Validated request becomes an Order domain model | Copying client-controlled fields such as id or status may allow invalid state. |
| 6. Execute the use case | Domain model is used to create the order | Business rules such as restaurant availability may be ignored. |
| 7. Persist | Domain model becomes stored records | Monetary precision or relationships may be lost if storage types are wrong. |
| 8. Serialize response | Stored result becomes UTF-8 JSON response bytes | Dates, identifiers or money may be emitted in non-canonical forms. |

## Important boundary rules

Deserialization checks whether the input is well-formed.
Validation checks whether the input is acceptable.
These are separate steps.

After validation, named fields are mapped into the domain model. The entire request object must not be blindly spread into the domain model.

The response uses canonical forms and the API's established response envelope.
