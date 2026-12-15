public class Block
{
    public BlockHeader Header { get; }
    public List<Transaction> Transactions { get; }

    public Block(BlockHeader header, List<Transaction> transactions)
    {
        Header = header;
        Transactions = transactions;
    }
}
