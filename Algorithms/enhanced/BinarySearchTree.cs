/// <summary>
/// Represents a bid in the auction system.
/// We use the record struct to represent bids immutably and efficiently.
/// </summary>
public readonly record struct Bid(string BidId, string Title, string Fund, decimal Amount);

/// <summary>A bid-specific tree retained for existing callers.</summary>
public sealed class BinarySearchTree
{
    private readonly BinarySearchTree<string, Bid> _tree = new(StringComparer.Ordinal);

    public int Count => _tree.Count;
    public void Insert(Bid bid) => _tree.Insert(bid.BidId, bid);
    public Bid? Search(string bidId) => _tree.TryGetValue(bidId, out Bid bid) ? bid : null;
    public bool Remove(string bidId) => _tree.Remove(bidId);
    public IEnumerable<Bid> InOrder() => _tree.InOrder();
    public IEnumerable<Bid> PreOrder() => _tree.PreOrder();
    public IEnumerable<Bid> PostOrder() => _tree.PostOrder();
}
