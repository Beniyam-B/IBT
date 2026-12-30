# Day 76 - Review Questions and Answers

## 1. Why should money not be sent as 1255.00?

Binary floating-point cannot represent every decimal exactly. This can cause rounding and reconciliation errors. Send 125500 as an integer number of santim and include ETB as the currency.

## 2. What is the difference between an empty string, null and an omitted key?

- "" means the customer supplied an empty string.
- null means the field has no value.
- An omitted key means the field was not supplied at all.

These meanings must not be mixed because reports and validation may treat them differently.

## 3. What can a JSON Schema not catch?

A schema cannot establish every business fact. For example, it cannot reliably establish that a restaurant is currently open or that a menu item is still available. Those require business-rule checks.

## 4. Which XML features have no direct JSON equivalent?

XML namespaces and attributes have no direct equivalent in JSON. The application maps them into an agreed JSON structure, such as converting a currency attribute into a currency property and mapping namespaced elements into clearly named objects.

## 5. Why might Excel cause a CSV header to be read incorrectly?

Excel may add a UTF-8 byte-order mark. A naive parser may include the BOM in the first column name. Read as UTF-8 and strip the BOM before matching headers.

## 6. Where does untrusted input become trusted?

At the API boundary, after deserialization, schema validation and normalisation. Only then should validated named fields be mapped into the domain model.
