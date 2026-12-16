using Xunit;

public class MerkleTreeTests
{
    [Fact]
    public void CalculateRoot_OneLeaf_ReturnsLeafUnchanged()
    {
        List<string> leaves = CreateLeaves(1);

        Assert.Equal(leaves[0], MerkleTree.CalculateRoot(leaves));
    }

    [Fact]
    public void CalculateRoot_TwoLeaves_ReturnsHashOfPair()
    {
        List<string> leaves = CreateLeaves(2);
        string expected = HashPair(leaves[0], leaves[1]);

        Assert.Equal(expected, MerkleTree.CalculateRoot(leaves));
    }

    [Fact]
    public void CalculateRoot_ThreeLeaves_DuplicatesLastLeaf()
    {
        List<string> leaves = CreateLeaves(3);
        string leftParent = HashPair(leaves[0], leaves[1]);
        string rightParent = HashPair(leaves[2], leaves[2]);
        string expected = HashPair(leftParent, rightParent);

        Assert.Equal(expected, MerkleTree.CalculateRoot(leaves));
    }

    [Fact]
    public void CalculateRoot_FiveLeaves_DuplicatesLastNodeAtEachOddLevel()
    {
        List<string> leaves = CreateLeaves(5);
        string firstParent = HashPair(leaves[0], leaves[1]);
        string secondParent = HashPair(leaves[2], leaves[3]);
        string thirdParent = HashPair(leaves[4], leaves[4]);
        string leftBranch = HashPair(firstParent, secondParent);
        string rightBranch = HashPair(thirdParent, thirdParent);
        string expected = HashPair(leftBranch, rightBranch);

        Assert.Equal(expected, MerkleTree.CalculateRoot(leaves));
    }

    [Fact]
    public void CalculateRoot_SwappedTransactions_ChangesRoot()
    {
        List<string> leaves = CreateLeaves(5);
        string originalRoot = MerkleTree.CalculateRoot(leaves);

        (leaves[0], leaves[1]) = (leaves[1], leaves[0]);

        Assert.NotEqual(originalRoot, MerkleTree.CalculateRoot(leaves));
    }

    [Fact]
    public void CalculateRoot_ChangedAmountWithRecalculatedId_ChangesRoot()
    {
        List<string> leaves = CreateLeaves(5);
        string originalRoot = MerkleTree.CalculateRoot(leaves);

        Transaction changedTransaction = new("alice", "bob", 11, 1);
        leaves[0] = changedTransaction.TransactionId;

        Assert.NotEqual(originalRoot, MerkleTree.CalculateRoot(leaves));
    }

    private static List<string> CreateLeaves(int count)
    {
        List<string> leaves = new();
        for (int sequence = 1; sequence <= count; sequence++)
        {
            Transaction transaction = new("alice", "bob", 10, sequence);
            leaves.Add(transaction.TransactionId);
        }

        return leaves;
    }

    private static string HashPair(string left, string right)
    {
        byte[] leftBytes = Convert.FromHexString(left);
        byte[] rightBytes = Convert.FromHexString(right);
        byte[] pair = new byte[leftBytes.Length + rightBytes.Length];
        leftBytes.CopyTo(pair, 0);
        rightBytes.CopyTo(pair, leftBytes.Length);
        return SimpleHash.Execute(pair);
    }
}
