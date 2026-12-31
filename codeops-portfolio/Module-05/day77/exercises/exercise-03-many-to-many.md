# Exercise 3 - Resolve Two Many-to-Many Relationships

A many-to-many relationship cannot be stored directly as a simple
foreign key on either parent table. Each relationship needs a junction
table.

## 1. Couriers and orders

A courier can be assigned to many orders, and an order can be reassigned
between couriers over time.

### Relations

`couriers(id PK, name, phone)`

`orders(id PK, ...)`

`courier_assignments(order_id FK, courier_id FK, assigned_at, unassigned_at, assignment_status)`

### Keys

- Primary key: `(order_id, courier_id, assigned_at)`.
- `order_id` references `orders(id)`.
- `courier_id` references `couriers(id)`.

The timestamp is part of the key because the same courier may be assigned
to the same order more than once at different times.

### Attributes belonging to the pairing

- `assigned_at`: when this courier assignment began.
- `unassigned_at`: when it ended; NULL while still active.
- `assignment_status`: active, completed or cancelled.

These facts describe a particular assignment, not the courier or order
on its own.

## 2. Restaurants and promotions

A restaurant can participate in many promotions, and one promotion can
run at many restaurants.

### Relations

`restaurants(id PK, ...)`

`promotions(id PK, name, starts_at, ends_at, status)`

`restaurant_promotions(restaurant_id FK, promotion_id FK, joined_at, participation_status)`

### Keys

- Primary key: `(restaurant_id, promotion_id)`, assuming one participation
  record per restaurant-promotion pair.
- `restaurant_id` references `restaurants(id)`.
- `promotion_id` references `promotions(id)`.

### Attributes belonging to the pairing

- `joined_at`: when the restaurant joined the promotion.
- `participation_status`: whether that restaurant's participation is
  active, withdrawn or completed.

If a restaurant can join the same promotion multiple times, the design
must add a participation identifier or a period to the key.

## Result

Both many-to-many relationships are resolved into two one-to-many
relationships through their junction tables.

