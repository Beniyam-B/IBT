# Exercise 4 - Repair Three CSV Rows

Expected columns: sku, name, unit_santim, area, note.

## Row 1

Original:
Kitfo, "Leb Leb",41000,Bole

Problem:
There is whitespace before the opening quote. A strict CSV reader may not treat that quote as the beginning of a quoted field.

Corrected:
Kitfo,"Leb Leb",41000,Bole

Naive split-on-comma result:
["Kitfo", " \"Leb Leb\"", "41000", "Bole"]

## Row 2

Original:
shiro,Shiro "no butter",18000,Piassa

Problem:
The embedded double quotes are not escaped using doubled quotes.

Corrected:
shiro,"Shiro ""no butter""",18000,Piassa

Naive split-on-comma result:
["shiro", "Shiro \"no butter\"", "18000", "Piassa"]

## Row 3

Original:
tibs,Tibs<TAB>special,28500,,Bole

Problem:
The dish name contains a tab instead of a normal space. The empty fourth field also places Bole in the fifth column instead of the area column.

Corrected:
tibs,"Tibs special",28500,Bole,

Naive split-on-comma result:
["tibs", "Tibs<TAB>special", "28500", "", "Bole"]

The corrected final empty field represents an empty note.
