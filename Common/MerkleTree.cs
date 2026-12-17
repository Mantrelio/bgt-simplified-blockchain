using System.Buffers;

public static class MerkleTree
{
    public static string CalculateRoot(List<string> transactionIds)
    {
        List<string> currentLevel = transactionIds;

        if (currentLevel.Count == 0)
            return SimpleHash.Execute(Array.Empty<byte>());

        // Each hash is 32 bytes. Reuse the pair buffer for every parent node.
        Span<byte> pair = stackalloc byte[64];
        while (currentLevel.Count > 1)
        {
            List<string> nextLevel = new((currentLevel.Count + 1) / 2);

            for (int index = 0; index < currentLevel.Count; index += 2)
            {
                string left = currentLevel[index];
                string right = index + 1 < currentLevel.Count ? currentLevel[index + 1] : left;

                if (left.Length != 64 || right.Length != 64)
                    throw new FormatException("Merkle hashes must contain 64 hexadecimal characters.");

                if (Convert.FromHexString(left, pair[..32], out _, out _) != OperationStatus.Done ||
                    Convert.FromHexString(right, pair[32..], out _, out _) != OperationStatus.Done)
                    throw new FormatException("Merkle hashes must contain valid hexadecimal characters.");

                nextLevel.Add(SimpleHash.Execute(pair));
            }

            currentLevel = nextLevel;
        }

        return currentLevel[0];
    }
}
