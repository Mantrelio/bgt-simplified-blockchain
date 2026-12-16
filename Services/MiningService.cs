public class MiningService
{
    public string Execute(Block block)
    {
        string hash = block.CalculateHash();
        string requiredPrefix = new string('0', block.Difficulty);

        while (!hash.StartsWith(requiredPrefix, StringComparison.Ordinal))
        {
            block.Nonce++;
            hash = block.CalculateHash();
        }

        return hash;
    }
}
