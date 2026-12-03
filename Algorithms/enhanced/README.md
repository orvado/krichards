# Binary Search Tree

The .NET 8 console app loads CSV records into a binary search tree indexed by a
column you choose. CSV files must have a header, and column names must be
nonempty and unique after trimming whitespace.

## Run the app

Install the .NET 8 SDK or later, then run:

```powershell
dotnet run --project .\BinarySearchTree.csproj
```

Select **Load Records** and enter a CSV path, key column, and key type. Press
Enter to accept each displayed default. The defaults load
`eBid_Monthly_Sales.csv` using `Auction ID` as a text key. After loading, use the
menu to display, find, or remove records. Find and remove prompt for a key;
the original bid ID `98223` is the default for the `Auction ID` text key.

A CSV path and an optional fixed search/removal key can also be supplied:

```powershell
dotnet run --project .\BinarySearchTree.csproj -- .\eBid_Monthly_Sales.csv 98223
```

The optional key is used for every find and remove operation. The path can
still be changed at the load prompt. Loading replaces the previous records
only after the whole file succeeds; on error, the previous records remain.

Key types are `text`, `integer` (64-bit), `decimal`, and `date`. Text uses
case-sensitive ordinal ordering. Numeric and date keys use the requested
culture, with `invariant` as the default; dates also use an exact .NET date
format, defaulting to `yyyy-MM-dd`. For example, choose `decimal` and `fr-FR`
to index values like `1,5` (quoted in CSV), or `date`, `en-GB`, and `dd/MM/yyyy`
for values like `31/12/2024`. All other fields remain text and are displayed
with their headers. Quoted commas, escaped quotes, and multiline fields are
supported.

## Use the tree in code

`BinarySearchTree<TKey, TValue>` accepts an optional key comparer and supports
`Insert`, `TryGetValue`, `Remove`, `Count`, and the three standard traversals:

```csharp
var tree = new BinarySearchTree<int, string>();
tree.Insert(10, "ten");
tree.Insert(2, "two");
if (tree.TryGetValue(2, out string value))
    Console.WriteLine(value);
foreach (string item in tree.InOrder())
    Console.WriteLine(item); // two, then ten
```

The original bid-specific `BinarySearchTree` and `Bid` API remain available.
Duplicate keys are inserted into the right subtree; search and removal act on
the first matching node. The tree is not self-balancing: operations are
typically O(log n) when balanced and can degrade to O(n).

## Run unit tests

```powershell
dotnet test .\BinarySearchTree.Tests\BinarySearchTree.Tests.csproj
```
