using System.Diagnostics;
using System.Text.Json;

SimulationConfig config = new();

Stopwatch totalTimer = Stopwatch.StartNew();

List<Block> blocks = new List<Block>() { Block.CreateGenesis() };
HashSet<string> confirmedTransactionIds = new();

Random random = new Random(config.RandomSeed);
UserGenerator userGenerator = new(random);
List<User> users = userGenerator.Generate(config.UserCount);

Dictionary<string, long> balances = new Dictionary<string, long>();
foreach (User user in users)
{
    balances.Add(user.PublicKey, user.InitialBalance);
}
long initialFunds = balances.Values.Sum();

string outputDirectory = "output";
Directory.CreateDirectory(outputDirectory);

JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
string initialStateJson = JsonSerializer.Serialize(users, jsonOptions);
File.WriteAllText(Path.Combine(outputDirectory, "initial-state.json"), initialStateJson);

TransactionGenerator transactionGenerator = new(random);
List<Transaction> transactionPool = transactionGenerator.Generate(users, config.TransactionCount);
int transactionCount = transactionPool.Count;
string transactionsJson = JsonSerializer.Serialize(transactionPool, jsonOptions);
File.WriteAllText(Path.Combine(outputDirectory, "transactions.json"), transactionsJson);

TransactionValidationService transactionValidationService = new(balances, confirmedTransactionIds);
BlockCandidateService blockCandidateService = new(random, balances, transactionValidationService, config.Version, config.Difficulty);
MiningService miningService = new();
MiningCompetitionService miningCompetitionService = new(miningService, config.MaxMiningAttempts, config.MaxTotalMiningAttempts);
BlockValidationService blockValidationService = new(blocks, balances, transactionValidationService, config.Version, config.Difficulty);

BlockAcceptanceService blockAcceptanceService = new(blocks, transactionPool, balances,
    confirmedTransactionIds, blockValidationService);
Simulation simulation = new(blocks, transactionPool, blockCandidateService,
    miningCompetitionService, blockAcceptanceService, new SimulationReporter());
simulation.Execute();

totalTimer.Stop();
int includedCount = confirmedTransactionIds.Count;
int remainingCount = transactionPool.Count;
int rejectedCount = transactionCount - includedCount - remainingCount;

Console.WriteLine("Simulation summary");
Console.WriteLine($"Users: {users.Count}");
Console.WriteLine($"Transactions: {transactionCount}");
Console.WriteLine($"Accepted blocks (excluding genesis): {blocks.Count - 1}");
Console.WriteLine($"Included payments: {includedCount}");
Console.WriteLine($"Rejected payments: {rejectedCount}");
Console.WriteLine($"Remaining payments: {remainingCount}");
Console.WriteLine($"Initial funds: {initialFunds}");
Console.WriteLine($"Final funds: {balances.Values.Sum()}");
Console.WriteLine($"Total runtime: {totalTimer.Elapsed.TotalSeconds:F3} s");
