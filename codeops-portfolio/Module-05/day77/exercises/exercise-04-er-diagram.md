# Exercise 4 - Draw the AddisEats ER Diagram

The diagram source is:

`../diagrams/addiseats-erd.mmd`

It uses Mermaid ER notation with crow's-foot cardinality.

## Relationship sentences

1. A customer may place zero or more orders.
   Each order belongs to exactly one customer.

2. A restaurant may receive zero or more orders.
   Each order belongs to exactly one restaurant.

3. A restaurant may offer zero or more menu items.
   Each menu item belongs to exactly one restaurant.

4. An order contains one or more order items.
   Each order item belongs to exactly one order.

5. A menu item may appear in zero or more order items.
   Each order item refers to exactly one menu item.

6. An order may have zero or one payment.
   Each payment belongs to exactly one order.

7. A courier may have zero or more courier assignments.
   Each courier assignment refers to exactly one courier.

8. An order may have zero or more courier assignments over its lifetime.
   Each courier assignment refers to exactly one order.

9. A restaurant may participate in zero or more restaurant promotions.
   Each restaurant-promotion record refers to exactly one restaurant.

10. A promotion may involve zero or more restaurant promotions.
    Each restaurant-promotion record refers to exactly one promotion.

## Design note

`order_items`, `courier_assignments` and `restaurant_promotions` are
junction relations. They resolve many-to-many relationships and hold
attributes that belong to each pairing.
