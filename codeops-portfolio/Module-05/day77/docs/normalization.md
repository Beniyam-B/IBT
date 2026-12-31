# Normalization Notes - AddisEats

## Example flat order table

| order_id | customer | restaurant | restaurant_phone | items | total |
|---|---|---|---|---|---:|
| 4192 | Almaz Bekele | Yod Abyssinia | +251114661647 | doro-wat x2, tibs x1 | 92500 |
| 4193 | Dawit Tesfaye | Yod Abyssinia | +251114661647 | kitfo x1 | 41000 |
| 4194 | Almaz Bekele | Kategna | +251115503311 | shiro x2, tej x4 | 64000 |

## Three anomalies

### Update anomaly

Yod Abyssinia changes its phone number. The phone is repeated in order
rows 4192 and 4193. If only one row is updated, the database contains
two conflicting phone numbers for the same restaurant.

### Insert anomaly

A new restaurant signs up in Megenagna but has not received an order.
The flat orders table has no independent place to store the restaurant,
so the restaurant cannot be recorded without inventing an order.

### Delete anomaly

Deleting order 4194 also removes the only stored occurrence of Kategna's
phone number and its existence in this table. Deleting an order has
destroyed unrelated restaurant information.

## First normal form

Every cell must contain one atomic value. Split the items list so each
order item occupies its own row.

`order_lines_1nf(order_id, customer_name, restaurant_name, restaurant_phone, sku, qty, item_name, unit_santim)`

Candidate key: `(order_id, sku)`.

Example rows:

| order_id | sku | qty | item_name | unit_santim |
|---|---|---:|---|---:|
| 4192 | doro-wat | 2 | Doro Wat | 32000 |
| 4192 | tibs-special | 1 | Tibs | 28500 |
| 4194 | shiro | 2 | Shiro | 18000 |
| 4194 | tej-glass | 4 | Tej | 7000 |

## Second normal form

The composite key is `(order_id, sku)`. Item description and current
menu price depend on `sku` alone, not on the whole key. Move those
attributes into the menu-item relation.

`order_items(order_id PK/FK, sku PK/FK, qty, unit_santim)`

`menu_items(id PK, sku UNIQUE, restaurant_id FK, name, current_unit_santim)`

`unit_santim` remains on order_items because it records the historical
price paid for that order line. It is not the current menu price.

## Third normal form

Restaurant name and phone depend on restaurant identity, not on the
order identifier. Move restaurant details into their own relation.

`customers(id PK, name, phone UNIQUE, area)`

`restaurants(id PK, name, phone, licence_no UNIQUE)`

`menu_items(id PK, sku UNIQUE, restaurant_id FK, name, unit_santim)`

`orders(id PK, customer_id FK, restaurant_id FK, placed_at, status, total_santim, currency)`

`order_items(order_id PK/FK, sku PK/FK, qty, unit_santim)`

`payments(id PK, order_id FK UNIQUE, telebirr_ref UNIQUE, amount_santim, currency, status, paid_at)`

## Result

- 1NF removes repeating groups and makes values atomic.
- 2NF removes partial dependencies on part of a composite key.
- 3NF removes transitive dependencies through non-key attributes.
- The design stores restaurant facts with restaurants, customer facts
  with customers, menu facts with menu items and order-line facts with
  order items.
