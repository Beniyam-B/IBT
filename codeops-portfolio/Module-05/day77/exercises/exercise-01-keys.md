# Exercise 1 - Name the Keys

The six core Addis Eats relations are customers, restaurants, menu_items,
orders, order_items and payments.

The course default is a surrogate primary key, with a natural candidate
key retained as a UNIQUE constraint. The order_items relation is a weak
entity, so its composite parent-based key is appropriate.

## 1. customers

- Candidate keys: `id`, `phone`.
- Primary key: `id` (surrogate).
- Keep `phone` UNIQUE because it identifies a customer under the current
  business rule, but it may change.
- `phone` must be stored in canonical +251 format.

## 2. restaurants

- Candidate keys: `id`, `licence_no`.
- Primary key: `id` (surrogate).
- Keep `licence_no` UNIQUE because a trade licence is a natural identifier,
  but licences can be reissued and businesses can rename.

## 3. menu_items

- Candidate keys: `id`, `sku`.
- Primary key: `id` (surrogate).
- Keep `sku` UNIQUE because it is the natural menu-item identifier.
- Each menu item belongs to one restaurant.

## 4. orders

- Candidate key: `id`.
- Primary key: `id` (surrogate).
- Customer, restaurant, timestamp and status do not individually identify
  an order. A generated identifier is stable and simple to reference.

## 5. order_items

- Candidate key: `(order_id, sku)`.
- Primary key: `(order_id, sku)` (composite).
- This is a weak entity: an order line has no independent meaning without
  its order and menu item.
- `order_id` references `orders(id)`.
- `sku` references the UNIQUE natural key `menu_items(sku)`.
- `qty` and the historical `unit_santim` belong to this pairing.

## 6. payments

- Candidate keys: `id`, `telebirr_ref`.
- Primary key: `id` (surrogate).
- Keep `telebirr_ref` UNIQUE when present because it identifies the
  provider transaction.
- `order_id` is also UNIQUE under the design rule of at most one payment
  record per order.

## Conclusion

Use surrogate primary keys for the main independent entities and preserve
natural identifiers with UNIQUE constraints. Use the composite key for
order_items because it is a weak entity whose identity comes from its
parent order and menu item.
