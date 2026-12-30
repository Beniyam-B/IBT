# AddisEats API Data Standard

## 1. Purpose

This document defines the canonical data forms used by AddisEats API requests, responses and data imports. It extends the API conventions established in Module 4.

All request and response bodies use UTF-8 JSON unless an integration explicitly requires another format.

## 2. Six canonical forms

| Concept | Canonical form | Example | Rule |
|---|---|---|---|
| Money | Integer santim | 125500 | Never transmit or store money as a floating-point amount. |
| Currency | ISO 4217 string | "ETB" | Currency accompanies monetary values and is never silently assumed. |
| Timestamp | ISO-8601 UTC string ending in Z | "2026-03-14T08:22:41Z" | Use UTC on the wire. |
| Local time | Africa/Addis_Ababa | UTC+03:00 | Convert to local time at the display edge only. |
| Phone | Canonical +251 string | "+251911234567" | Accept approved input forms, then normalise to one stored form. |
| Identifier | String | "ord_4192" | Never send large identifiers as JSON numbers. |

### Money

1255.00 ETB is represented as 125500 santim. Clients divide by 100 for display. Arithmetic and persistence use integer santim.

### Currency

Use the ISO 4217 code ETB. An amount returned by the API must include its currency.

### Timestamp

Use ISO-8601 UTC timestamps ending in Z. Example: 2026-03-14T08:22:41Z.

### Local time

The Addis Ababa timezone is Africa/Addis_Ababa (UTC+03:00). Local time is a presentation choice, not the canonical wire representation.

### Phone

The canonical stored and transmitted phone form is +251 followed by the mobile number. For example, 0911234567 is normalised to +251911234567.

### Identifier

Order references such as ord_4192 are strings. Long external payment references and account identifiers are also treated as strings.

## 3. Validation error envelope

A failed request validation returns HTTP 422 with a structured error response.

Example:

{
  "type": "https://addiseats.example/errors/validation",
  "title": "Request validation failed",
  "status": 422,
  "code": "VALIDATION_ERROR",
  "traceId": "example-trace-id",
  "message": "One or more fields are invalid.",
  "fieldErrors": [
    {
      "pointer": "/items/0/qty",
      "rule": "minimum",
      "message": "Quantity must be at least 1."
    }
  ]
}

The JSON pointer identifies the failing field. The rule identifies the validation requirement. The message explains the correction.

## 4. Request-processing sequence

1. Receive raw HTTP bytes.
2. Deserialize the JSON and check whether it is well-formed.
3. Validate the payload against its schema.
4. Normalise phone, money and time representations.
5. Map named, validated fields into a domain type.
6. Execute the use case and its business rules.
7. Persist the result.
8. Serialize the response using the canonical forms.

Deserialization and validation are different operations. Validation happens at the boundary where untrusted input becomes trusted. Do not spread the complete request object into a domain model.

## 5. JSON example

{
  "orderId": "ord_4192",
  "totalSantim": 125500,
  "currency": "ETB",
  "placedAt": "2026-03-14T08:22:41Z",
  "customerPhone": "+251911234567"
}

## 6. XML example

<?xml version="1.0" encoding="UTF-8"?>
<PaymentAdvice xmlns="urn:cbe:payments:v1">
  <Reference>CBE-2026-0314-88214</Reference>
  <Amount currency="ETB">1255.00</Amount>
</PaymentAdvice>

XML is used when an external banking or government integration requires it. The currency attribute is mapped to a separate JSON currency property, and the amount is converted to integer santim.

## 7. CSV example

sku,name,unit_santim,area,note
tibs-special,"Tibs, special cut",28500,Bole,"House spice"

Fields containing commas, double quotes or line breaks must be quoted. A double quote inside a quoted field is escaped by doubling it. Empty fields are interpreted according to an explicit import policy.

## 8. Schema contract

The create-order JSON Schema is stored at:

schemas/order.schema.json

The schema uses required, enum, pattern, numeric bounds, array bounds and additionalProperties: false. The fixtures folder contains one valid request and three invalid requests, each designed to fail for one documented reason.

## 9. Database responsibility

Application validation provides useful client-facing errors. Database constraints provide a separate guarantee of stored-data integrity. Both layers are required. Future PostgreSQL tables must use appropriate NOT NULL, CHECK, UNIQUE and foreign-key constraints.

## 10. HTTP 422 validation error example

When a syntactically valid JSON request fails validation, the API returns HTTP 422 with a consistent error envelope.

Example response:

{
  "type": "https://addiseats.example/errors/validation",
  "title": "Request validation failed",
  "status": 422,
  "code": "VALIDATION_ERROR",
  "traceId": "example-trace-422",
  "message": "Three fields failed validation.",
  "fieldErrors": [
    {
      "pointer": "/customerPhone",
      "rule": "pattern",
      "message": "Phone must use the canonical +251 format."
    },
    {
      "pointer": "/area",
      "rule": "enum",
      "message": "Area must be one of the supported delivery areas."
    },
    {
      "pointer": "/items/0/qty",
      "rule": "minimum",
      "message": "Quantity must be at least 1."
    }
  ]
}

The rejected request is fixtures/rejected-order.json.
The matching example response is fixtures/validation-error-422.json.

The three independent failures are:
- customerPhone: fails the canonical phone pattern.
- area: is not one of the permitted delivery areas.
- items[0].qty: is below the minimum quantity of 1.

## 11. One menu item in three formats

The same Doro Wat menu item is represented in three formats.

### JSON

{
  "sku": "doro-wat",
  "name": "Doro Wat",
  "unitSantim": 32000,
  "currency": "ETB",
  "area": "Bole"
}

### XML

<?xml version="1.0" encoding="UTF-8"?>
<MenuItem>
  <Sku>doro-wat</Sku>
  <Name>Doro Wat</Name>
  <UnitSantim currency="ETB">32000</UnitSantim>
  <Area>Bole</Area>
</MenuItem>

### CSV

sku,name,unit_santim,currency,area
doro-wat,Doro Wat,32000,ETB,Bole

The JSON representation uses named properties. XML uses elements and an attribute for currency. CSV uses a header row followed by values in the same column order.

The matching files are:
- fixtures/menu-item.json
- fixtures/menu-item.xml
- fixtures/menu-item.csv
