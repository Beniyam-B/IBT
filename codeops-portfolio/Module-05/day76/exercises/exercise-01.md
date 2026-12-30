# Exercise 1 - Classify Ten Datasets

| Dataset | Classification | Module 5 storage | Justification |
|---|---|---|---|
| Order totals | Structured | PostgreSQL | Order totals have predictable fields and require exact numeric storage. |
| Dish photograph | Unstructured | Object storage | An image has no relational field structure; the database stores its file path. |
| Courier GPS trail | Semi-structured | MongoDB | GPS events contain timestamp and location information and may have changing metadata. |
| Restaurant opening hours | Structured | PostgreSQL | Opening schedules have predictable days, opening times and closing times. |
| Support-call recording | Unstructured | Object storage | Audio recordings are files rather than relational records. |
| TeleBirr settlement report | Structured | PostgreSQL | Settlement records have identifiable references, amounts, dates and statuses. |
| Customer addresses | Structured | PostgreSQL | Address information has defined fields and belongs to customer records. |
| Scanned CBE slip | Unstructured | Object storage | A scanned slip is an image or document file. |
| Delivery status events | Semi-structured | MongoDB | Events may contain different metadata depending on the event type. |
| Menu prices | Structured | PostgreSQL | Menu prices are predictable monetary fields associated with menu items. |

Note: The storage classification describes the recommended primary storage for this project.
