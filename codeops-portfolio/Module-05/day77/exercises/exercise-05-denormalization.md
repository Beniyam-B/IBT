# Exercise 5 - Justify One Denormalization

## Chosen case: historical menu price on an order item

The current menu price is stored in:

`menu_items.unit_santim`

The price actually charged at checkout is also stored in:

`order_items.unit_santim`

At first this looks like duplicated data, but the two values represent
different facts:

- `menu_items.unit_santim` is the current advertised price.
- `order_items.unit_santim` is the historical price paid for that order.

## Read path served

When a customer opens an old order or the business produces an invoice,
the system can show the exact price paid without depending on the
menu's current price.

## Authoritative copy

- For a new order, `menu_items.unit_santim` is the source from which
  the checkout price is captured.
- After the order is accepted, `order_items.unit_santim` is authoritative
  for that historical order line.

## Keeping the value correct

At checkout, the application reads the current menu price and copies it
into the order item as part of the order transaction. After checkout,
the historical order-item price must not be changed when the menu price
changes.

This is a deliberate historical snapshot, not a value that should be
synchronised to the current menu price.

## Engineering rule

Normalize first. Denormalize only for a documented reason. State which
copy is authoritative and what process creates or maintains the other.
