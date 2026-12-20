# Day 58 notes: validation and error handling

> A record of how the API behaved on Day 58. The current design is in the main README.

## Exercise 1: annotations on every request type

| Request type | Field | Rules (each with its own message) |
|---|---|---|
| `CreateOrderDto` | `restaurantId` | Range 1 or more |
| | `menuItemId` | Range 1 or more |
| | `quantity` | Range 1 to 50 |
| | `phone` | Required, MinLength 10, StringLength 13 |
| `CreateMenuItemDto` | `name` | Required, StringLength 2 to 100 |
| | `category` | Required, StringLength 50 |
| `UpdateOrderStatusDto` | `status` | EnumDataType (must be a real status) |
| `RestaurantQuery` | `area`, `maxFeeEtb` | StringLength 50, Range 0 to 10,000 |

Errors use camelCase field names so a frontend can bind them to form fields. A request with four bad fields reports all four at once.

## Exercise 2: EthiopianMobileAttribute

Shape only: `^(?:\+251|0)(?:9|7)\d{8}$`, compiled once. Whether the number is registered with TeleBirr is a business rule and belongs in layer 4.

| Number | Case | Status |
|---|---|---|
| `0911234567` | valid: 09 form | 201 |
| `0711234567` | valid: 07 form | 201 |
| `+251911234567` | valid: +251 with 9 | 201 |
| `+251711234567` | valid: +251 with 7 | 201 |
| `0811234567` | invalid: 08 is not a mobile prefix | 400 |
| `091123456` | invalid: too short | 400 |
| `+25191123456` | invalid: +251 form too short | 400 |
| `09112x4567` | invalid: contains a letter | 400 |

## Exercise 3: EtbAmountAttribute

Applied to `priceEtb` when creating a menu item. It rejects zero, negatives and more than two decimal places, on a `decimal` (never a `double`).

| priceEtb | Case | Status |
|---|---|---|
| `480.50` | valid: two decimals | 201 |
| `95` | valid: whole number | 201 |
| `480.505` | invalid: three decimals | 400 |
| `12.345` | invalid: three decimals | 400 |
| `0` | invalid: zero | 400 |
| `-5` | invalid: negative | 400 |

## Exercise 4: a rule across two fields

`CreateOrderDto` implements `IValidatableObject` for the scheduled delivery: `scheduledFor` is required (and must be in the future) when `isScheduled` is true, and is not allowed when it is false. It runs after the property attributes and only if they all passed.

Why it cannot be a property attribute: a property attribute only sees the value of the one property it sits on, and this rule needs `isScheduled` and `scheduledFor` together.

## Exercise 5: Result<T>

`OrderService` returns `Result<Order>` from every method. A failure carries a catalogue entry (code, status) and a detail message, so the status travels with the error and the controller never guesses. The controller only checks `IsSuccess` and calls `Fail(result)`.

| Case | Status | Code |
|---|---|---|
| restaurant does not exist | 404 | RESTAURANT_NOT_FOUND |
| restaurant is closed | 409 | RESTAURANT_CLOSED |
| item is on another restaurant's menu | 422 | ITEM_NOT_ON_MENU |
| total below the 150 ETB minimum | 422 | AMOUNT_INVALID |
| a valid order | 201 | - |

## Exercise 6: no client total

The order request type has no total at all: `CreateOrderDto` holds a restaurant, an item, a quantity and a phone. The server computes `totalEtb` as `price x quantity + delivery fee` from the menu. Unknown JSON fields are rejected (`JsonUnmappedMemberHandling.Disallow`), so a client cannot slip one in.

Attempt to order for 1 ETB by sending `"totalEtb": 1`:

Status 400

```json
{"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation errors occurred.","status":400,"detail":"One or more fields are missing or malformed.","instance":"/api/v1/orders","errors":{"request":["The request field is required."],"$.totalEtb":["The JSON property 'totalEtb' could not be mapped to any .NET member contained in type 'AddisEats.Api.Dtos.CreateOrderDto'."]},"code":"VALIDATION_FAILED"}
```

The same order without the extra field is accepted and the server works out the real total:

Status 201

```json
{"id":3,"restaurantId":1,"menuItemId":1,"quantity":2,"totalEtb":370,"status":"Placed","placedOn":"2026-11-21T06:00:15.2904458Z","customerPhone":"0911234567"}
```

The one amount a client does send is `priceEtb` when creating a menu item. That is the price being defined, not a total, and it goes through `EtbAmountAttribute`.

## Exercise 7: the exception middleware

`ExceptionHandlingMiddleware` is registered first, so it wraps everything after it. It logs the full exception once (with the method, path and trace id) and returns a `ProblemDetails` with a generic message. `GET /api/v1/debug/throw` exists only in Development and throws on purpose:

Status 500

```json
{"type":"https://addiseats.et/errors/internal-error","title":"Something went wrong on our side.","status":500,"detail":"An unexpected error occurred. Quote the trace id if you contact support.","instance":"/api/v1/debug/throw","code":"INTERNAL_ERROR","traceId":"0HNQ7IJEU9DPP:00000001"}
```

The log line carries the same trace id, so support can find the failure from what the customer reads off the screen. The response contains no stack trace, no exception message, no table names and no connection strings.

## Exercise 8: every catalogue code from a real request

Each body below was recorded from the running API (Development, starting data). Every one has the same shape: `type`, `title`, `status`, `detail`, `instance`, a machine `code` and a `traceId`. Validation errors add an `errors` object that lists every bad field.

### VALIDATION_FAILED (400)

Request: `POST /api/v1/orders with {"restaurantId":0,"menuItemId":0,"quantity":99,"phone":"12345"}`

```json
{"type":"https://addiseats.et/errors/validation-failed","title":"One or more validation errors occurred.","status":400,"detail":"One or more fields are missing or malformed.","instance":"/api/v1/orders","errors":{"phone":["A phone number has at least 10 characters.","Enter a valid Ethiopian mobile number, such as 0911234567 or +251911234567."],"quantity":["Quantity must be between 1 and 50."],"menuItemId":["Choose a menu item: menuItemId must be 1 or more."],"restaurantId":["Choose a restaurant: restaurantId must be 1 or more."]},"code":"VALIDATION_FAILED","traceId":"0HNQ7ILF4R8S8:00000001"}
```

### INVALID_PAGING (400)

Request: `GET /api/v1/restaurants?limit=0`

```json
{"type":"https://addiseats.et/errors/invalid-paging","title":"The page or limit is out of range.","status":400,"detail":"page must be 1 or more, and limit must be between 1 and 50.","instance":"/api/v1/restaurants","code":"INVALID_PAGING","traceId":"0HNQ7ILF4R8S9:00000001"}
```

### UNKNOWN_PARAMETER (400)

Request: `GET /api/v1/restaurants?aera=Bole`

```json
{"type":"https://addiseats.et/errors/unknown-parameter","title":"The request has a query parameter this endpoint does not accept.","status":400,"detail":"Unknown query parameter(s): aera. This endpoint accepts: Area, Areas, Limit, MaxFeeEtb, Page.","instance":"/api/v1/restaurants","code":"UNKNOWN_PARAMETER","traceId":"0HNQ7ILF4R8SA:00000001"}
```

### RESTAURANT_NOT_FOUND (404)

Request: `GET /api/v1/restaurants/9999`

```json
{"type":"https://addiseats.et/errors/restaurant-not-found","title":"The restaurant was not found.","status":404,"detail":"Restaurant 9999 does not exist.","instance":"/api/v1/restaurants/9999","code":"RESTAURANT_NOT_FOUND","traceId":"0HNQ7ILF4R8SB:00000001"}
```

### MENU_ITEM_NOT_FOUND (404)

Request: `GET /api/v1/menu-items/9999`

```json
{"type":"https://addiseats.et/errors/menu-item-not-found","title":"The menu item was not found.","status":404,"detail":"Menu item 9999 does not exist.","instance":"/api/v1/menu-items/9999","code":"MENU_ITEM_NOT_FOUND","traceId":"0HNQ7ILF4R8SC:00000001"}
```

### ORDER_NOT_FOUND (404)

Request: `GET /api/v1/orders/999`

```json
{"type":"https://addiseats.et/errors/order-not-found","title":"The order was not found.","status":404,"detail":"Order 999 does not exist.","instance":"/api/v1/orders/999","code":"ORDER_NOT_FOUND","traceId":"0HNQ7ILF4R8SD:00000001"}
```

### RESTAURANT_CLOSED (409)

Request: `POST /api/v1/orders with {"restaurantId":2,"menuItemId":7,"quantity":1,"phone":"0911234567"}`

```json
{"type":"https://addiseats.et/errors/restaurant-closed","title":"This restaurant is closed.","status":409,"detail":"Restaurant 2 is closed.","instance":"/api/v1/orders","code":"RESTAURANT_CLOSED","traceId":"0HNQ7ILF4R8SE:00000001"}
```

### ORDER_STATUS_CONFLICT (409)

Request: `PATCH /api/v1/orders/1/status with {"status":"Preparing"}`

```json
{"type":"https://addiseats.et/errors/order-status-conflict","title":"The order cannot make that move.","status":409,"detail":"An order that is Delivered cannot move to Preparing.","instance":"/api/v1/orders/1/status","code":"ORDER_STATUS_CONFLICT","traceId":"0HNQ7ILF4R8SF:00000001"}
```

### ORDER_ALREADY_DELIVERED (409)

Request: `DELETE /api/v1/orders/1`

```json
{"type":"https://addiseats.et/errors/order-already-delivered","title":"This order cannot be cancelled.","status":409,"detail":"A delivered order cannot be cancelled.","instance":"/api/v1/orders/1","code":"ORDER_ALREADY_DELIVERED","traceId":"0HNQ7ILF4R8SG:00000001"}
```

### AMOUNT_INVALID (422)

Request: `POST /api/v1/orders with {"restaurantId":4,"menuItemId":19,"quantity":1,"phone":"0911234567"}`

```json
{"type":"https://addiseats.et/errors/amount-invalid","title":"The order total is below the minimum order.","status":422,"detail":"The order total must be at least 150.00 ETB (this one is 105.00 ETB).","instance":"/api/v1/orders","code":"AMOUNT_INVALID","traceId":"0HNQ7ILF4R8SH:00000001"}
```

### ITEM_NOT_ON_MENU (422)

Request: `POST /api/v1/orders with {"restaurantId":1,"menuItemId":13,"quantity":1,"phone":"0911234567"}`

```json
{"type":"https://addiseats.et/errors/item-not-on-menu","title":"That item is not on this restaurant's menu.","status":422,"detail":"Menu item 13 is not on restaurant 1's menu.","instance":"/api/v1/orders","code":"ITEM_NOT_ON_MENU","traceId":"0HNQ7ILF4R8SI:00000001"}
```

### INTERNAL_ERROR (500)

Request: `GET /api/v1/debug/throw`

```json
{"type":"https://addiseats.et/errors/internal-error","title":"Something went wrong on our side.","status":500,"detail":"An unexpected error occurred. Quote the trace id if you contact support.","instance":"/api/v1/debug/throw","code":"INTERNAL_ERROR","traceId":"0HNQ7ILF4R8SJ:00000001"}
```



## What changed since Day 57
- A zero or negative price is now a field-level rule (`EtbAmountAttribute`), so it returns 400 `VALIDATION_FAILED`.
- `AMOUNT_INVALID` (422) is now the business rule "the order total must reach the minimum order", worked out on the server.
- Every error body, from the controllers and from the exception middleware, has the same shape with a `code` and a `traceId`.
- `Result<T>` is returned from every `OrderService` method that can fail. The two lookups (`GetById` on restaurants and menu items) still return `null` when nothing is found: that is a lookup, not a rule being broken.



