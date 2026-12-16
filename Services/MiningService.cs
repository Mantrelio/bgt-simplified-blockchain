public class MiningService
{
    public string? Execute(Block block, int maxAttempts)
    {
        if (maxAttempts <= 0)
            throw new ArgumentException("Maximum mining attempts must be positive.", nameof(maxAttempts));

        string requiredPrefix = new string('0', block.Difficulty);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            string hash = block.CalculateHash();
            if (hash.StartsWith(requiredPrefix, StringComparison.Ordinal))
                return hash;

            block.Nonce++;
        }

        return null;
    }
}
