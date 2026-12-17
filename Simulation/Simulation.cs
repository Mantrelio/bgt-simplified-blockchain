public class Simulation
{
    private readonly List<Block> blocks;
    private readonly List<Transaction> transactionPool;
    private readonly BlockCandidateService blockCandidateService;
    private readonly MiningCompetitionService miningCompetitionService;
    private readonly BlockAcceptanceService blockAcceptanceService;
    private readonly SimulationReporter reporter;

    public Simulation(List<Block> blocks, List<Transaction> transactionPool,
        BlockCandidateService blockCandidateService, MiningCompetitionService miningCompetitionService,
        BlockAcceptanceService blockAcceptanceService, SimulationReporter reporter)
    {
        this.blocks = blocks;
        this.transactionPool = transactionPool;
        this.blockCandidateService = blockCandidateService;
        this.miningCompetitionService = miningCompetitionService;
        this.blockAcceptanceService = blockAcceptanceService;
        this.reporter = reporter;
    }

    public void Execute()
    {
        List<string> transactionMessages = new();
        while (transactionPool.Count > 0)
        {
            List<BlockCandidateResult> selections = CreateCandidates();
            RemoveRejectedTransactions(selections);
            transactionMessages.AddRange(reporter.ReportSelections(selections, blocks.Count));

            if (selections.All(selection => selection.Candidate == null))
            {
                reporter.ReportNoProgress(transactionPool.Count);
                break;
            }

            Block? winner = miningCompetitionService.Execute(selections);
            if (winner == null) break;

            blockAcceptanceService.Execute(winner);
            reporter.ReportAcceptedBlock(winner, blocks.Count - 1);
        }
        reporter.ReportHistory(transactionMessages);
    }

    private List<BlockCandidateResult> CreateCandidates()
    {
        string previousHash = blocks[blocks.Count - 1].CalculateHash();
        List<BlockCandidateResult> selections = new();
        for (int candidateIndex = 0; candidateIndex < 5; candidateIndex++)
        {
            selections.Add(blockCandidateService.Execute(transactionPool, previousHash));
        }
        return selections;
    }

    private void RemoveRejectedTransactions(List<BlockCandidateResult> selections)
    {
        HashSet<Transaction> rejectedTransactions = new();
        foreach (BlockCandidateResult selection in selections)
        {
            foreach (var rejection in selection.RejectedTransactions)
            {
                if (rejectedTransactions.Add(rejection.Transaction))
                    transactionPool.Remove(rejection.Transaction);
            }
        }
    }
}
