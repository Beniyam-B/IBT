# Exercise 2 - Extend the Order Schema

The deliveryWindow property is an optional object.

When it exists:
- startsAt is required.
- endsAt is required.
- Both timestamps must be ISO-8601 UTC strings ending in Z.
- instructions is optional and must contain no more than 140 characters.
- Extra properties inside deliveryWindow are rejected.

## Valid payload

{
  "customerPhone": "+251911234567",
  "area": "Bole",
  "items": [{"sku": "doro-wat", "qty": 2}],
  "deliveryWindow": {
    "startsAt": "2026-03-14T09:00:00Z",
    "endsAt": "2026-03-14T10:00:00Z",
    "instructions": "Call when arriving."
  }
}

Result: VALID.

## Invalid payload

{
  "customerPhone": "+251911234567",
  "area": "Bole",
  "items": [{"sku": "doro-wat", "qty": 2}],
  "deliveryWindow": {
    "startsAt": "2026-03-14T09:00:00Z",
    "instructions": "Call when arriving."
  }
}

Result: INVALID.

Expected rejection keyword: required.

Reason: endsAt is missing from an object where both startsAt and endsAt are required.
