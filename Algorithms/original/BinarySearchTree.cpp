//============================================================================
// Name        : BinarySearchTree.cpp
// Author      : Ken Richards
// Version     : 1.0
// Copyright   : Copyright � 2023 SNHU COCE
// Description : Lab 5-2 Binary Search Tree
//============================================================================

#include <iostream>
#include <time.h>

#include "CSVparser.hpp"

using namespace std;

//============================================================================
// Global definitions visible to all methods and classes
//============================================================================

// forward declarations
double strToDouble(string str, char ch);

// define a structure to hold bid information
struct Bid {
    string bidId; // unique identifier
    string title;
    string fund;
    double amount;
    Bid() {
        amount = 0.0;
    }
};

// forward declarations
void displayBid(Bid bid);

// Internal structure for tree node
struct Node {
    Bid bid;
    Node *left;
    Node *right;

    // default constructor
    Node() {
        left = nullptr;
        right = nullptr;
    }

    // initialize with a bid
    Node(Bid aBid) :
            Node() {
        bid = aBid;
    }
};

//============================================================================
// Binary Search Tree class definition
//============================================================================

/**
 * Define a class containing data members and methods to
 * implement a binary search tree
 */
class BinarySearchTree {

private:
    Node* root;

    void addNode(Node* node, Bid bid);
    void inOrder(Node* node);
    void postOrder(Node* node);
    void preOrder(Node* node);
    Node* removeNode(Node* node, string bidId);
    int size(Node* node);

public:
    BinarySearchTree();
    virtual ~BinarySearchTree();
    void InOrder();
    void PostOrder();
    void PreOrder();
    void Insert(Bid bid);
    void Remove(string bidId);
    Bid Search(string bidId);
    int Size();
};

/**
 * Default constructor
 */
BinarySearchTree::BinarySearchTree() {
    this->root = nullptr;
}

/**
 * Destructor
 */
BinarySearchTree::~BinarySearchTree() {
	// start at the root
	Node* current = root;

    // recurse from root deleting every node
    while (current != nullptr) {
        removeNode(current, current->bid.bidId);
	}
}

/**
 * Traverse the tree in order
 */
void BinarySearchTree::InOrder() {
    // call inOrder fuction and pass root 
	inOrder(root);
}

/**
 * Traverse the tree in post-order
 */
void BinarySearchTree::PostOrder() {
    // call postOrder fuction and pass root
	postOrder(root);
}

/**
 * Traverse the tree in pre-order
 */
void BinarySearchTree::PreOrder() {
	// call preOrder fuction and pass root
	preOrder(root);
}

/**
 * Insert a bid
 */
void BinarySearchTree::Insert(Bid bid) {
    // if root equarl to null ptr
    if (this->root == nullptr) {
        // root is equal to new node bid
		this->root = new Node(bid);
    }
    else {
        // add Node root and bid
        addNode(this->root, bid);
    }
}

/**
 * Remove a bid
 */
void BinarySearchTree::Remove(string bidId) {
    // remove node root bidID
	removeNode(this->root, bidId);
}

/**
 * Search for a bid
 */
Bid BinarySearchTree::Search(string bidId) {
    // set current node equal to root
	Node* current = this->root;

    // keep looping downwards until bottom reached or matching bidId found
    while (current != nullptr) {
        // if match found, return current bid
        if (current->bid.bidId.compare(bidId) == 0) {
            return current->bid;
		}
        // if bid is smaller than current node then traverse left
        if (current->bid.bidId.compare(bidId) > 0) {
            current = current->left;
		}
        else {
            // else larger so traverse right
            current = current->right;
        }
    }

	// bid was not found so return an empty bid
    Bid bid;
    return bid;
}

/**
 * Add a bid to some node (recursive)
 *
 * @param node Current node in tree
 * @param bid Bid to be added
 */
void BinarySearchTree::addNode(Node* node, Bid bid) {
    // if node's bidId is larger then add to left
    if (node->bid.bidId.compare(bid.bidId) > 0) {
        // if no left node
		if (node->left == nullptr) {
            // this node becomes left
            node->left = new Node(bid);
        }
        else {
            // else recurse down the left node
            addNode(node->left, bid);
        }
    }
    else {
		// node's bidId is smaller so add to right
        // if no right node
        if (node->right == nullptr) {
            // this node becomes right
            node->right = new Node(bid);
        }
        else {
            // recurse down the right node
            addNode(node->right, bid);
        }
    }
}

/**
 * Traverse the tree in order (recursive)
 */
void BinarySearchTree::inOrder(Node* node) {
    // if node is not equal to null ptr
    if (node != nullptr) {
        // InOrder not left
        inOrder(node->left);
        // output bidID, title, amount, fund
        displayBid(node->bid);
        // InOder right
        inOrder(node->right);
    }
}

/**
 * Traverse the tree in post-order (recursive)
 */
void BinarySearchTree::postOrder(Node* node) {
    // if node is not equal to null ptr
    if (node != nullptr) {
        // postOrder left
        postOrder(node->left);
        // postOrder right
        postOrder(node->right);
        // output bidID, title, amount, fund
        displayBid(node->bid);
    }
}

/**
 * Traverse the tree in pre-order (recursive)
 */
void BinarySearchTree::preOrder(Node* node) {
    // if node is not equal to null ptr
    if (node != nullptr) {
        // output bidID, title, amount, fund
        displayBid(node->bid);
        // preOrder left
        preOrder(node->left);
        // preOrder right
        preOrder(node->right);
    }
}
/**
 * Remove a bid from some node (recursive)
 */
Node* BinarySearchTree::removeNode(Node* node, string bidId) {
    // if node = nullptr return node
    if (node == nullptr) {
        return node;
	}

    // check for match and if so, remove left node using recursive call 
    if (bidId.compare(node->bid.bidId) < 0) {
		// recurse down the left subtree
        node->left = removeNode(node->left, bidId);
    }
    else if (bidId.compare(node->bid.bidId) > 0) {
        // recurse down the right subtree
        node->right = removeNode(node->right, bidId);
    }
    else {
		// we found a match, now we need to remove it
        // if left node = nullptr && right node != nullptr delete node
        if (node->left == nullptr && node->right == nullptr) {
            delete node;
            node = nullptr;
        }
		// only left child exists so replace node with left child
        else if (node->left != nullptr && node->right == nullptr) {
			// replace the node with its left child
            Node* temp = node;
            node = node->left;
            delete temp;
        }
		// only right child exists so replace node with right child
        else if (node->left == nullptr && node->right != nullptr) {
			// replace the node with its right child
            Node* temp = node;
            node = node->right;
            delete temp;
        }
        // node has two children, find the minimum in the right subtree
        else {
            // create temp node to right
            Node* temp = node->right;
            // while left node is not nullptr keep moving temp left
            while (temp->left != nullptr) {
                temp = temp->left;
            }
            // make node bid (right) equal to temp bid (left)
            node->bid = temp->bid;
            // remove right node using recursive call
            node->right = removeNode(node->right, temp->bid.bidId);
        }
	}
    // return node
    return node;
}

/**
 * Calculate the size of the tree (recursive)
 */
int BinarySearchTree::size(Node* node) {
    if (node == nullptr) {
		// empty tree has a size of 0
        return 0;
    }
	// non-empty tree has a size of 1 (for the current node)
    // plus the size of the left and right subtrees
    return 1 + size(node->left) + size(node->right);
}

/**
 * Return the number of bids in the tree
 */
int BinarySearchTree::Size() {
	// call size function and pass root
    return size(root);
}

//============================================================================
// Static methods used for testing
//============================================================================

/**
 * Display the bid information to the console (std::out)
 *
 * @param bid struct containing the bid info
 */
void displayBid(Bid bid) {
    cout << bid.bidId << ": " << bid.title << " | " << bid.amount << " | "
            << bid.fund << endl;
    return;
}

/**
 * Load a CSV file containing bids into a container
 *
 * @param csvPath the path to the CSV file to load
 * @return a container holding all the bids read
 */
void loadBids(string csvPath, BinarySearchTree* bst) {
    cout << "Loading CSV file " << csvPath << endl;

    // initialize the CSV Parser using the given path
    csv::Parser file = csv::Parser(csvPath);

    // read and display header row - optional
    vector<string> header = file.getHeader();
    for (auto const& c : header) {
        cout << c << " | ";
    }
    cout << "" << endl;

    try {
        // loop to read rows of a CSV file
        for (unsigned int i = 0; i < file.rowCount(); i++) {

            // Create a data structure and add to the collection of bids
            Bid bid;
            bid.bidId = file[i][1];
            bid.title = file[i][0];
            bid.fund = file[i][8];
            bid.amount = strToDouble(file[i][4], '$');

            //cout << "Item: " << bid.title << ", Fund: " << bid.fund << ", Amount: " << bid.amount << endl;

            // push this bid to the end
            bst->Insert(bid);
        }
    } catch (csv::Error &e) {
        std::cerr << e.what() << std::endl;
    }
}

/**
 * Simple C function to convert a string to a double
 * after stripping out unwanted char
 *
 * credit: http://stackoverflow.com/a/24875936
 *
 * @param ch The character to strip out
 */
double strToDouble(string str, char ch) {
    str.erase(remove(str.begin(), str.end(), ch), str.end());
    return atof(str.c_str());
}

/**
 * The one and only main() method
 */
int main(int argc, char* argv[]) {

    // process command line arguments
    string csvPath, bidKey;
    switch (argc) {
    case 2:
        csvPath = argv[1];
        bidKey = "98223";
        break;
    case 3:
        csvPath = argv[1];
        bidKey = argv[2];
        break;
    default:
        csvPath = "eBid_Monthly_Sales.csv";
        bidKey = "98223";
    }

    // Define a timer variable
    clock_t ticks;

    // Define a binary search tree to hold all bids
    BinarySearchTree* bst;
    bst = new BinarySearchTree();
    Bid bid;

    int choice = 0;
    while (choice != 9) {
        cout << "Menu:" << endl;
        cout << "  1. Load Bids" << endl;
        cout << "  2. Display All Bids" << endl;
        cout << "  3. Find Bid" << endl;
        cout << "  4. Remove Bid" << endl;
        cout << "  9. Exit" << endl;
        cout << "Enter choice: ";
        cin >> choice;

        switch (choice) {

        case 1:
            
            // Initialize a timer variable before loading bids
            ticks = clock();

            // Complete the method call to load the bids
            loadBids(csvPath, bst);

            cout << bst->Size() << " bids read" << endl;

            // Calculate elapsed time and display result
            ticks = clock() - ticks; // current clock ticks minus starting clock ticks
            cout << "time: " << ticks << " clock ticks" << endl;
            cout << "time: " << ticks * 1.0 / CLOCKS_PER_SEC << " seconds" << endl;
            break;

        case 2:
            bst->InOrder();
            break;

        case 3:
            ticks = clock();

            bid = bst->Search(bidKey);

            ticks = clock() - ticks; // current clock ticks minus starting clock ticks

            if (!bid.bidId.empty()) {
                displayBid(bid);
            } else {
            	cout << "Bid Id " << bidKey << " not found." << endl;
            }

            cout << "time: " << ticks << " clock ticks" << endl;
            cout << "time: " << ticks * 1.0 / CLOCKS_PER_SEC << " seconds" << endl;

            break;

        case 4:
            bst->Remove(bidKey);
            break;
        }
    }

    cout << "Good bye." << endl;

	return 0;
}
