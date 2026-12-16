public class BlockchainRepository
{
    private readonly List<Block> blocks = new List<Block>();

    public IReadOnlyList<Block> Blocks { get; }

    public BlockchainRepository()
    {
        blocks.Add(Block.CreateGenesis());
        Blocks = blocks.AsReadOnly();
    }

    public void AddBlock(Block block)
    {
        string previousHash = GetLatestBlock().CalculateHash();
        if (block.PreviousHash != previousHash)
            throw new ArgumentException("The block's previous hash must match the latest block's hash.", nameof(block));

        blocks.Add(block);
    }

    public Block GetLatestBlock()
    {
        return blocks[blocks.Count - 1];
    }
}
