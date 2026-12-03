/// <summary>A binary search tree with a configurable key comparison.</summary>
public sealed class BinarySearchTree<TKey, TValue>
{
    /// <summary>
    /// Represents a node in the binary search tree.
    /// </summary>
    private sealed class Node(TKey key, TValue value)
    {
        // The key and value stored in this node.
        public TKey Key = key;
        public TValue Value = value;
        public Node? Left;
        public Node? Right;
    }

    // The comparer used to compare keys and the root node of the tree.
    private readonly IComparer<TKey> _comparer;
    // The root node of the tree.
    private Node? _root;

    /// <summary>
    /// Initializes a new instance of the binary search tree with an optional key comparer.
    /// </summary>
    /// <param name="comparer">The comparer used to compare keys. If null, the default comparer is used.</param>
    public BinarySearchTree(IComparer<TKey>? comparer = null) =>
        _comparer = comparer ?? Comparer<TKey>.Default;

    public int Count { get; private set; }

    /// <summary>
    /// Inserts a new key-value pair into the binary search tree. If the key already exists, it will be added as a new node in the appropriate position.
    /// </summary>
    /// <param name="key">The key to insert.</param>
    /// <param name="value">The value associated with the key.</param>
    public void Insert(TKey key, TValue value)
    {
        var newNode = new Node(key, value);
        if (_root is null)
            _root = newNode;
        else
        {
            // Traverse the tree to find the appropriate position for the new node.
            Node current = _root;
            while (true)
            {
                // Compare the new key with the current node's key to decide the direction of traversal.
                if (_comparer.Compare(key, current.Key) < 0)
                {
                    if (current.Left is null)
                    {
                        current.Left = newNode;
                        break;
                    }
                    current = current.Left;
                }
                else
                {
                    if (current.Right is null)
                    {
                        current.Right = newNode;
                        break;
                    }
                    current = current.Right;
                }
            }
        }
        Count++;
    }

    /// <summary>
    /// Attempts to get the value associated with the specified key.
    /// </summary>
    /// <param name="key">The key to locate.</param>
    /// <param name="value">The output value if found.</param>
    /// <returns>True if the key was found; otherwise, false.</returns>
    public bool TryGetValue(TKey key, out TValue value)
    {
        Node? current = _root;
        while (current is not null)
        {
            int comparison = _comparer.Compare(key, current.Key);
            if (comparison == 0)
            {
                value = current.Value;
                return true;
            }
            current = comparison < 0 ? current.Left : current.Right;
        }
        value = default!;
        return false;
    }

    /// <summary>
    /// Removes the node with the specified key from the binary search tree.
    /// </summary>
    /// <param name="key">The key of the node to remove.</param>
    /// <returns>True if the node was removed; otherwise, false.</returns>
    public bool Remove(TKey key)
    {
        Node? parent = null;
        Node? current = _root;
        while (current is not null)
        {
            // Traverse the tree to find the node to remove, keeping track of its parent.
            int comparison = _comparer.Compare(key, current.Key);
            if (comparison == 0)
                break;
            parent = current;
            current = comparison < 0 ? current.Left : current.Right;
        }
        if (current is null)
            return false;

        // Case 1: Node has two children.
        if (current.Left is not null && current.Right is not null)
        {
            Node successorParent = current;
            Node successor = current.Right;
            while (successor.Left is not null)
            {
                successorParent = successor;
                successor = successor.Left;
            }
            current.Key = successor.Key;
            current.Value = successor.Value;
            ReplaceChild(successorParent, successor, successor.Right);
        }
        // Case 2: Node has at most one child.
        else
            ReplaceChild(parent, current, current.Left ?? current.Right);

        // Decrement the count and return true to indicate successful removal.
        Count--;
        return true;
    }

    /// <summary>
    /// Performs an in-order traversal of the binary search tree.
    /// </summary>
    /// <returns>An enumerable of values in in-order sequence.</returns>
    public IEnumerable<TValue> InOrder()
    {
        var stack = new Stack<Node>();
        Node? current = _root;
        while (current is not null || stack.Count > 0)
        {
            while (current is not null)
            {
                stack.Push(current);
                current = current.Left;
            }
            current = stack.Pop();
            yield return current.Value;
            current = current.Right;
        }
    }

    /// <summary>
    /// Performs a pre-order traversal of the binary search tree.
    /// </summary>
    /// <returns>An enumerable of values in pre-order sequence.</returns>
    public IEnumerable<TValue> PreOrder()
    {
        if (_root is null)
            yield break;
        var stack = new Stack<Node>();
        stack.Push(_root);
        while (stack.Count > 0)
        {
            Node current = stack.Pop();
            yield return current.Value;
            if (current.Right is not null)
                stack.Push(current.Right);
            if (current.Left is not null)
                stack.Push(current.Left);
        }
    }

    /// <summary>
    /// Performs a post-order traversal of the binary search tree.
    /// </summary>
    /// <returns>An enumerable of values in post-order sequence.</returns>
    public IEnumerable<TValue> PostOrder()
    {
        if (_root is null)
            yield break;
        var stack = new Stack<(Node Node, bool Visited)>();
        stack.Push((_root, false));
        while (stack.Count > 0)
        {
            (Node node, bool visited) = stack.Pop();
            if (visited)
            {
                yield return node.Value;
                continue;
            }
            stack.Push((node, true));
            if (node.Right is not null)
                stack.Push((node.Right, false));
            if (node.Left is not null)
                stack.Push((node.Left, false));
        }
    }

    /// <summary>
    /// Replaces the child node of a parent with a new node.
    /// </summary>
    /// <param name="parent">The parent node.</param>
    /// <param name="oldChild">The existing child node to be replaced.</param>
    /// <param name="newChild">The new child node.</param>
    /// <remarks>
    /// This method updates the parent's reference to the old child with the new child.
    /// If the parent is null, it means the old child is the root, and the root will be updated.
    /// </remarks>
    /// </summary>
    private void ReplaceChild(Node? parent, Node oldChild, Node? newChild)
    {
        if (parent is null)
            _root = newChild;
        else if (parent.Left == oldChild)
            parent.Left = newChild;
        else
            parent.Right = newChild;
    }
}
