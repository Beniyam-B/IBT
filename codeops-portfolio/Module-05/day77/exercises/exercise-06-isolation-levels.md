# Exercise 6 - Choose the Isolation Level

## 1. A courier marks an order delivered

**Choice: Read Committed**, with a conditional status update inside a
transaction.

The operation should update an order only if its current status allows
the transition to delivered. The database update must check the current
row state, rather than trusting an earlier value read by the application.

Read Committed is sufficient for this single-row state transition when
the update is guarded by the expected current status. If the operation
also changes several related records, keep those changes in one
transaction.

## 2. A dashboard sums yesterday's totals

**Choice: Repeatable Read** for a report that performs multiple queries
and must see one consistent snapshot.

A report could otherwise read one set of orders in its first query and
a changed set in a later query. Repeatable Read in PostgreSQL keeps the
transaction's snapshot consistent, including preventing phantom reads
under PostgreSQL's implementation.

If the dashboard uses only one aggregate SQL statement, Read Committed
already gives that statement one consistent snapshot.

## 3. Decrementing the last portion of doro wat

**Choice: Serializable**, with retry handling.

Two customers could attempt to buy the last portion concurrently.
Serializable requires the transactions to behave as if they ran in a
serial order. A serialization failure must be caught and retried safely.

A conditional stock update that only decrements when stock is greater
than zero is also an important safeguard. Isolation does not replace
the domain constraint.

## 4. A customer views their own order history

**Choice: Read Committed**, PostgreSQL's default.

The customer needs to see committed orders. The request normally does
not need a repeatable snapshot across several separate reads. If a
multi-query export must represent one exact point in time, Repeatable
Read would be appropriate instead.

## Summary

Use the weakest isolation level that correctly protects the operation.
Stricter isolation can cause more contention or serialization retries.
