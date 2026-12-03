using Xunit;

public sealed class BinarySearchTreeTests
{
    /// <summary>
    /// Tests the behavior of the Search method on an empty binary search tree.
    /// Ensures that searching for any bid returns null, the in-order traversal is empty,
    /// and the count of nodes is zero.
    /// </summary>
    [Fact]
    public void Search_OnEmptyTree_ReturnsNull()
    {
        var tree = new BinarySearchTree();

        Assert.Null(tree.Search("missing"));
        Assert.Empty(tree.InOrder());
        Assert.Equal(0, tree.Count);
    }

    /// <summary>
    /// Tests inserting a bid into the binary search tree and searching for it.
    /// Ensures that the inserted bid can be found, searching for a non-existent bid returns null,
    /// and the count of nodes is updated correctly.
    /// </summary>
    [Fact]
    public void InsertAndSearch_ReturnInsertedBid()
    {
        var tree = new BinarySearchTree();
        var bid = new Bid("20", "Chair", "General Fund", 12.50m);

        tree.Insert(bid);

        Assert.Equal(bid, tree.Search("20"));
        Assert.Null(tree.Search("99"));
        Assert.Equal(1, tree.Count);
    }

    /// <summary>
    /// Tests the in-order, pre-order, and post-order traversals of the binary search tree.
    /// Ensures that the traversals return the expected order of bid IDs.
    /// </summary>
    [Fact]
    public void Traversals_ReturnExpectedOrders()
    {
        var tree = CreateTree("20", "10", "30", "05", "15", "25", "35");

        Assert.Equal(new[] { "05", "10", "15", "20", "25", "30", "35" }, GetIds(tree.InOrder()));
        Assert.Equal(new[] { "20", "10", "05", "15", "30", "25", "35" }, GetIds(tree.PreOrder()));
        Assert.Equal(new[] { "05", "15", "10", "25", "35", "30", "20" }, GetIds(tree.PostOrder()));
    }

    /// <summary>
    /// Tests removing leaf nodes and nodes with a single child from the binary search tree.
    /// Ensures that the tree structure and node count are preserved correctly.
    /// </summary>
    [Fact]
    public void Remove_LeafAndOneChild_PreservesTreeAndCount()
    {
        var tree = CreateTree("20", "10", "30", "05", "15", "35");

        Assert.True(tree.Remove("05"));
        Assert.True(tree.Remove("30"));

        Assert.Equal(new[] { "10", "15", "20", "35" }, GetIds(tree.InOrder()));
        Assert.Equal(4, tree.Count);
        Assert.False(tree.Remove("missing"));
        Assert.Equal(4, tree.Count);
    }

    [Fact]
    public void Remove_NodeWithTwoChildren_PreservesTreeAndCount()
    {
        var tree = CreateTree("20", "10", "30", "25", "35", "27");

        Assert.True(tree.Remove("20"));

        Assert.Equal(new[] { "10", "25", "27", "30", "35" }, GetIds(tree.InOrder()));
        Assert.Null(tree.Search("20"));
        Assert.Equal(5, tree.Count);
    }

    /// <summary>
    /// Tests removing the root node when it has a single child from the binary search tree.
    /// Ensures that the tree structure and node count are preserved correctly.
    /// </summary>
    [Fact]
    public void Remove_RootWithSingleChild_UpdatesRoot()
    {
        var tree = CreateTree("20", "10");

        Assert.True(tree.Remove("20"));

        Assert.Equal(new[] { "10" }, GetIds(tree.InOrder()));
        Assert.Equal("10", tree.Search("10")?.BidId);
        Assert.Equal(1, tree.Count);
    }

    /// <summary>
    /// Helper method to create a binary search tree with the specified bid IDs.
    /// </summary>
    /// <param name="ids">The bid IDs to insert into the tree.</param>
    /// <returns>A binary search tree containing the specified bids.</returns>
    private static BinarySearchTree CreateTree(params string[] ids)
    {
        var tree = new BinarySearchTree();
        foreach (string id in ids)
            tree.Insert(new Bid(id, $"Item {id}", "Fund", 1m));
        return tree;
    }

    /// <summary>
    /// Helper method to extract the bid IDs from a collection of bids.
    /// </summary>
    /// <param name="bids">The collection of bids to extract IDs from.</param>
    /// <returns>An array of bid IDs.</returns>
    private static string[] GetIds(IEnumerable<Bid> bids)
    {
        return bids.Select(b => b.BidId).ToArray();
    }
}
