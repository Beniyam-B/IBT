# Exercise 3 - Break JSON on Purpose

Five independent failure examples:

## 1. Trailing comma

Payload:
{"customerPhone":"+251911234567","area":"Bole",}

Expected result: JSON parsing error. JSON does not allow a trailing comma.

## 2. Single quotes

Payload:
{'customerPhone': '+251911234567', 'area': 'Bole'}

Expected result: JSON parsing error. JSON keys and string values require double quotes.

## 3. Money represented as a float

Payload:
{"totalSantim":1255.50}

Expected result: Schema validation failure. The type keyword must reject a decimal when an integer is required.

## 4. Quantity outside its allowed range

Payload:
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":0}]}

Expected result: Schema validation failure. The minimum keyword rejects qty because it must be at least 1.

## 5. Unexpected property

Payload:
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2}],"isAdmin":true}

Expected result: Schema validation failure. additionalProperties rejects isAdmin.

## Result notes

Cases 1 and 2 fail during JSON parsing, before schema validation.
Cases 3, 4 and 5 are syntactically valid JSON but fail schema validation.
The validator must distinguish malformed JSON from valid JSON that violates the contract.
