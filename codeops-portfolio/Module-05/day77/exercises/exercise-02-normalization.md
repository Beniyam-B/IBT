# Exercise 2 - Diagnose the Delivery-Tracking Table

Given:

`tracking(order_id, courier_name, courier_phone, event_at, status, area_name, area_code)`

## Assumptions

- One row represents one tracking event.
- `(order_id, event_at)` identifies an event. If the application permits
  two events for the same order at the exact same timestamp, introduce
  a separate `event_id` primary key and retain a suitable uniqueness rule.
- `courier_phone` identifies a courier at the time of this design.
- `area_code` identifies one area and determines its `area_name`.

## 1NF

The supplied columns are atomic if each row contains exactly one courier,
one event time, one status and one area. There are no repeating groups
in the stated relation.

Relation:

`tracking(order_id, event_at, courier_phone, courier_name, status, area_code, area_name)`

Candidate key: `(order_id, event_at)`.

## 2NF

There is no partial dependency on only `order_id` or only `event_at`
under the stated candidate-key assumption. The non-key values describe
the complete tracking event.

Therefore the relation satisfies 2NF under these assumptions.

## 3NF violations

There are transitive dependencies:

- `courier_phone -> courier_name` (under the assumption that the phone
  identifies the courier).
- `area_code -> area_name`.

The courier's name and the area's name describe their own entities,
not the tracking event itself. Keeping these facts in every event row
creates update anomalies.

## Relations in 3NF

### couriers
`couriers(courier_id PK, courier_name, courier_phone UNIQUE)`

### areas
`areas(area_code PK, area_name UNIQUE)`

### tracking_events
`tracking_events(event_id PK, order_id FK, courier_id FK, event_at, status, area_code FK)`

Add `UNIQUE(order_id, event_at)` if the original assumption that one
event per order can occur at a timestamp is valid.

The tracking event references the courier and area rather than copying
their descriptive facts into every row.

## Integrity rules

- `courier_phone` must use the canonical +251 phone form.
- `event_at` is a UTC timestamp.
- `status` must be one of the statuses defined by the application.
- `area_code` must reference an existing area.
- Every tracking event must reference an existing order.
