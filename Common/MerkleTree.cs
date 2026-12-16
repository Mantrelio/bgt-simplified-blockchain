public static class MerkleTree
{
    public static string CalculateRoot(List<string> transactionIds)
    {
        List<string> currentLevel = transactionIds;

        if (currentLevel.Count == 0)
            return SimpleHash.Execute(Array.Empty<byte>());

        while (currentLevel.Count > 1)
        {
            List<string> nextLevel = new();

            for (int index = 0; index < currentLevel.Count; index += 2)
            {
                string left = currentLevel[index];
                string right = index + 1 < currentLevel.Count ? currentLevel[index + 1] : left;

                byte[] pair = Convert.FromHexString(left + right);
                nextLevel.Add(SimpleHash.Execute(pair));
            }

            currentLevel = nextLevel;
        }

        return currentLevel[0];
    }
}
