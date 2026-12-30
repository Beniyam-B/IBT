# Exercise 5 - Translate a CBE Payment Advice

## Source XML meaning

- Reference: CBE-2026-0314-88214
- Value date: 2026-03-14
- Amount: 1255.00
- Currency attribute: ETB
- Debtor name: Almaz Bekele
- Debtor account: 1000234567890
- AddisEats order reference: ord_4192
- Order status: settled
- Narrative: Addis Eats order & delivery

## Converted JSON

{
  "paymentReference": "CBE-2026-0314-88214",
  "valueDate": "2026-03-14",
  "amountSantim": 125500,
  "currency": "ETB",
  "debtor": {
    "name": "Almaz Bekele",
    "account": "1000234567890"
  },
  "order": {
    "id": "ord_4192",
    "status": "settled"
  },
  "narrative": "Addis Eats order & delivery"
}

## Conversion decisions

1. Currency attribute: XML stores ETB as an attribute of Amount. JSON represents it as a separate currency property.
2. Value date: It remains a date-only ISO-8601 string. No time or timezone is invented.
3. Amount: 1255.00 ETB becomes 125500 santim. Money is represented as an integer, not a floating-point number.
4. Payment and account references are strings to preserve identifier precision.
5. The XML entity &amp; becomes the ordinary ampersand character in the JSON string.
6. The namespaced ae:OrderRef element becomes the order object in the JSON structure.

The debtor account is an identifier, not a number for arithmetic. The source contains no phone number or local time, so those concepts are not invented.
