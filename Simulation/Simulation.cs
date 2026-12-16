using System.Text.Json;

public class Simulation
{
    public void Execute()
    {
        const int version = 1;
        const int difficulty = 3;

        BlockchainRepository blockchainRepository = new();
        Block genesisBlock = blockchainRepository.GetLatestBlock();
        Console.WriteLine($"Genesis previous hash: {genesisBlock.PreviousHash}");
        Console.WriteLine($"Genesis block hash: {genesisBlock.CalculateHash()}");

        Random random = new Random(42);
        UserGenerator userGenerator = new(random);

        List<User> users = userGenerator.Generate(1_000);
        BalanceRepository balanceRepository = new();
        foreach (User user in users)
        {
            balanceRepository.AddAccount(user.PublicKey, user.InitialBalance);
        }

        JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
        string initialStateJson = JsonSerializer.Serialize(users, jsonOptions);
        File.WriteAllText("initial-state.json", initialStateJson);

        TransactionGenerator transactionGenerator = new(random);
        List<Transaction> transactions = transactionGenerator.Generate(users, 10_000);
        string transactionsJson = JsonSerializer.Serialize(transactions, jsonOptions);
        File.WriteAllText("transactions.json", transactionsJson);

        TransactionRepository transactionRepository = new();
        foreach (Transaction transaction in transactions)
        {
            transactionRepository.AddTransaction(transaction);
        }

        Console.WriteLine($"Generated {users.Count} users.");
        Console.WriteLine($"Generated {transactions.Count} transactions.");

        BlockCandidateService blockCandidateService = new(random, balanceRepository, version, difficulty);
        Block? candidate = blockCandidateService.Execute(
            transactionRepository.Transactions,
            blockchainRepository.GetLatestBlock().CalculateHash());

        if (candidate == null)
        {
            Console.WriteLine("No pending transactions can currently execute.");
            return;
        }

        Console.WriteLine($"Created candidate block with {candidate.Transactions.Count} transactions.");

        const int maxMiningAttempts = 100_000;
        MiningService miningService = new();
        string? hash = miningService.Execute(candidate, maxMiningAttempts);

        if (hash == null)
        {
            Console.WriteLine($"No valid hash found within {maxMiningAttempts} mining attempts.");
            return;
        }

        Console.WriteLine($"Mined candidate hash: {hash}");
        Console.WriteLine($"Nonce: {candidate.Nonce}");

        BlockValidationService blockValidationService = new(blockchainRepository, balanceRepository, version, difficulty);
        blockValidationService.Execute(candidate);
        Console.WriteLine("Mined block passed validation.");
    }
}
