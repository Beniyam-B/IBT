# AddisEats Relational Schema Design

## 1. Purpose

This document defines the Day 77 relational design for AddisEats.
It is based on the Module 4 API and the Day 77 reading sheet and slides.

The design is intended to be implemented in PostgreSQL 19 on Day 78.
This document is design work, not the database migration itself.

## 2. Canonical data forms

The Day 76 reading sheet defines these forms:

| Concept | Canonical form | Database design |
|---|---|---|
| Money | Integer santim | `BIGINT` or `INTEGER` with non-negative CHECK |
| Currency | ISO 4217 string, `ETB` | `CHAR(3)` with an allowed-value CHECK |
| Timestamp | ISO-8601 UTC with `Z` at API boundary | PostgreSQL `TIMESTAMPTZ`; serialize in UTC |
| Local time | `Africa/Addis_Ababa` | Convert at the display boundary, not as a replacement for UTC |
| Phone | `+251` followed by the national number | Text with a format CHECK |
| Identifier | String at the API boundary | UUID or stable database key serialized as a string |

Money must not be stored as a floating-point value. A value of ETB 1,255.00
is stored as 125500 santim. The currency travels with the amount and is
not silently assumed by a client.

## 3. Relations in third normal form

### customers

`customers(id PK, name, phone UNIQUE, area)`

- `id`: stable primary key.
- `phone`: canonical +251 phone number.
- `area`: one of Bole, Kazanchis, Piassa or Megenagna.

### restaurants

`restaurants(id PK, name, phone, licence_no UNIQUE)`

- `id`: stable primary key.
- `licence_no`: current business licence identifier.
- A licence replacement or reissue must be handled as a business
  identity change without changing the restaurant's internal ID.

### menu_items

`menu_items(id PK, sku UNIQUE, restaurant_id FK, name, unit_santim, is_available)`

- `id`: stable surrogate primary key.
- `sku`: globally unique natural identifier, retained as UNIQUE.
- `restaurant_id`: owner restaurant.
- `unit_santim`: current price, stored as an integer.

### orders

`orders(id PK, customer_id FK, restaurant_id FK, placed_at, status, total_santim, currency)`

- `id`: stable order identifier.
- `customer_id`: customer who placed the order.
- `restaurant_id`: restaurant fulfilling the order.
- `placed_at`: UTC timestamp.
- `status`: constrained order status.
- `total_santim`: non-negative integer.
- `currency`: ISO 4217 code; this design uses ETB.

### order_items

`order_items(order_id PK/FK, sku PK/FK -> menu_items.sku UNIQUE, qty, unit_santim)`

- Composite primary key: `(order_id, sku)`.
- `qty`: positive integer.
- `unit_santim`: price captured for this order line at checkout.
- The historical price is not overwritten when the current menu price changes.

### payments

`payments(id PK, order_id FK UNIQUE, telebirr_ref UNIQUE, amount_santim, currency, status, paid_at)`

- One payment record at most per order in this core design.
- `telebirr_ref` is a string, not a numeric value.
- `amount_santim` is a non-negative integer.
- `paid_at` is a UTC timestamp when payment has completed.

### couriers

`couriers(id PK, name, phone UNIQUE, is_active)`

- `id`: stable courier identifier.
- `phone`: canonical +251 format.
- `is_active`: allows a courier to be deactivated without deleting history.

### courier_assignments

`courier_assignments(order_id PK/FK, courier_id PK/FK, assigned_at PK, unassigned_at, assignment_status)`

- Composite primary key: `(order_id, courier_id, assigned_at)`.
- Records assignment history, including reassignment.
- `unassigned_at` may be NULL while an assignment is active.

### promotions

`promotions(id PK, name, starts_at, ends_at, status)`

- `id`: stable promotion identifier.
- `starts_at` and `ends_at`: UTC timestamps.
- `ends_at` must be later than `starts_at`.

### restaurant_promotions

`restaurant_promotions(restaurant_id PK/FK, promotion_id PK/FK, joined_at, participation_status)`

- Composite primary key: `(restaurant_id, promotion_id)`.
- Stores the participation of a particular restaurant in a promotion.

## 4. Foreign keys and delete rules

| Foreign key | Delete rule | Reason |
|---|---|---|
| orders.customer_id -> customers.id | RESTRICT | Preserve financial/order history; anonymise a person instead |
| orders.restaurant_id -> restaurants.id | RESTRICT | Preserve the restaurant identity on historical orders |
| menu_items.restaurant_id -> restaurants.id | RESTRICT | Do not remove a restaurant while menu items refer to it |
| order_items.order_id -> orders.id | CASCADE | An order line has no meaning without its parent order; orders should normally be retained |
| order_items.sku -> menu_items.sku | RESTRICT | Preserve menu-item references in historical orders |
| payments.order_id -> orders.id | RESTRICT | Payment records are financial records and must not be orphaned |
| courier_assignments.order_id -> orders.id | RESTRICT | Preserve assignment history for an order |
| courier_assignments.courier_id -> couriers.id | RESTRICT | Preserve courier assignment history; deactivate couriers instead |
| restaurant_promotions.restaurant_id -> restaurants.id | RESTRICT | Preserve promotion participation history |
| restaurant_promotions.promotion_id -> promotions.id | RESTRICT | Preserve promotion participation history |

## 5. Domain and CHECK constraints

The following constraints are intended for the PostgreSQL implementation:

- `customers.phone` and `couriers.phone`: canonical +251 phone pattern.
- `customers.area`: `Bole`, `Kazanchis`, `Piassa` or `Megenagna`.
- `orders.total_santim >= 0`.
- `orders.currency = 'ETB'` for the current AddisEats scope.
- `orders.status`: an explicitly enumerated set of valid order states.
- `menu_items.unit_santim >= 0`.
- `order_items.qty > 0`.
- `order_items.unit_santim >= 0`.
- `payments.amount_santim >= 0`.
- `payments.currency = 'ETB'` for the current scope.
- `promotions.ends_at > promotions.starts_at`.
- `courier_assignments.unassigned_at IS NULL OR unassigned_at >= assigned_at`.

All required identifiers and relationship columns are NOT NULL unless
the relationship is explicitly optional.

## 6. Cardinality and optionality

- One customer can have zero or many orders; every order has exactly one customer.
- One restaurant can receive zero or many orders; every order has exactly one restaurant.
- One restaurant can have zero or many menu items; every menu item has exactly one restaurant.
- One order has one or more order items; every order item belongs to exactly one order.
- One menu item can appear in zero or many order items; every order item refers to exactly one menu item.
- One order has zero or one payment; every payment belongs to exactly one order.
- One courier has zero or many assignment records; each assignment has exactly one courier.
- One order has zero or many assignment records; each assignment has exactly one order.
- One restaurant has zero or many promotion participation records; each record refers to one restaurant.
- One promotion has zero or many restaurant participation records; each record refers to one promotion.

## 7. Deliberate denormalization and historical facts

`order_items.unit_santim` stores the price charged at checkout, while
`menu_items.unit_santim` stores the current menu price.

These are different facts: current price versus historical transaction
price. At checkout, the current price is copied into the order item
within the order transaction. The order-item price is then retained for
historical invoices and must not be updated when the menu price changes.

The authoritative value for a new order is the menu item's current price.
The authoritative value for an old order line is its captured order-item
price.

## 8. Many-to-many relationships

### Couriers and orders

`courier_assignments` resolves the many-to-many relationship. Its
assignment timestamps and status belong to the pairing and preserve
reassignment history.

### Restaurants and promotions

`restaurant_promotions` resolves the many-to-many relationship.
Participation status and joined time belong to the restaurant-promotion
pair.

## 9. Diagram

See `../diagrams/addiseats-erd.mmd`.

## 10. Design decisions and assumptions

1. Menu-item SKU is globally unique. If it is only unique per restaurant,
   the key must become `(restaurant_id, sku)`.
2. Each order has at most one payment record in this version.
3. An order can have multiple courier assignment records over time.
4. A restaurant can participate in a given promotion once in this version.
5. Orders and payments are retained for financial history; deletion is
   not the normal way to cancel or close an order.
6. API identifiers are strings. The database may use UUIDs internally,
   but API serialization must preserve string identifiers.
7. PostgreSQL is the relational store for orders, customers, restaurants
   and payments. Flexible delivery telemetry can be considered separately.

## 11. Design review

- Every relation has a primary key.
- Every foreign key has a delete rule and reason.
- Many-to-many relationships have junction tables.
- Monetary values use integer santim.
- Timestamps are stored as `TIMESTAMPTZ` and serialized as UTC.
- The design is normalized to 3NF except for the documented historical
  price snapshot, which represents a separate historical fact.


## 12. Additional implementation integrity rule

An order item must reference a menu item owned by the same restaurant
that is fulfilling the order.

A foreign key from order_items.sku to menu_items.sku confirms that
the menu item exists, but does not independently verify restaurant
ownership.

Day 78 must enforce this rule inside the order-creation transaction,
using application validation or an appropriate database constraint.
An order containing another restaurant's menu item must be rejected.
