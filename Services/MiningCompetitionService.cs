using System.Diagnostics;

public class MiningCompetitionService
{
    private readonly MiningService miningService;
    private readonly int initialAttemptBudget;
    private readonly int maxTotalMiningAttempts;

    public MiningCompetitionService(MiningService miningService, int initialAttemptBudget, int maxTotalMiningAttempts)
    {
        if (initialAttemptBudget <= 0 || maxTotalMiningAttempts <= 0)
            throw new ArgumentException("Mining attempt limits must be positive.");

        if (initialAttemptBudget > maxTotalMiningAttempts)
            throw new ArgumentException("Initial attempt budget must not exceed the total mining attempt limit.", nameof(initialAttemptBudget));

        this.miningService = miningService;
        this.initialAttemptBudget = initialAttemptBudget;
        this.maxTotalMiningAttempts = maxTotalMiningAttempts;
    }

    public Block? Execute(List<BlockCandidateResult> selections)
    {
        List<MiningCandidate> candidates = new();
        for (int index = 0; index < selections.Count; index++)
        {
            Block? block = selections[index].Candidate;
            if (block != null)
                candidates.Add(new MiningCandidate(block, index + 1));
        }

        int budget = initialAttemptBudget;
        int round = 1;

        while (candidates.Any(candidate => candidate.TotalAttempts < maxTotalMiningAttempts))
        {
            MiningCandidate? winner = null;

            foreach (MiningCandidate candidate in candidates)
            {
                bool foundHash = MineCandidateRound(candidate, budget, round);

                if (foundHash && winner == null)
                    winner = candidate;
            }

            if (winner != null)
            {
                Console.WriteLine($"Winner: candidate {winner.Number} (first successful candidate in round {round}).");
                Console.WriteLine($"Mining attempts: {winner.TotalAttempts}");
                Console.WriteLine($"Mining time: {winner.TotalMilliseconds:F3} ms");
                return winner.Block;
            }

            budget = (int)Math.Min((long)budget * 2, maxTotalMiningAttempts);
            round++;
        }

        Console.WriteLine($"Mining stopped: no candidate found a valid hash within " +
            $"{maxTotalMiningAttempts} total attempts per candidate.");
        return null;
    }

    private bool MineCandidateRound(MiningCandidate candidate, int budget, int round)
    {
        int remainingAttempts = maxTotalMiningAttempts - candidate.TotalAttempts;
        int attemptLimit = Math.Min(budget, remainingAttempts);
        if (attemptLimit == 0) return false;

        long startingNonce = candidate.Block.Nonce;
        Stopwatch timer = Stopwatch.StartNew();
        string? hash = miningService.Execute(candidate.Block, attemptLimit);
        timer.Stop();

        int attempts = (int)(candidate.Block.Nonce - startingNonce);
        
        if (hash != null) attempts++;
        candidate.TotalAttempts += attempts;
        candidate.TotalMilliseconds += timer.Elapsed.TotalMilliseconds;

        string outcome = hash == null ? "no valid hash" : "valid hash found";
        Console.WriteLine($"Round {round}, candidate {candidate.Number}: {attempts}/{attemptLimit} attempts, " +
            $"{timer.Elapsed.TotalMilliseconds:F3} ms, {outcome}. " +
            $"Total: {candidate.TotalAttempts} attempts, {candidate.TotalMilliseconds:F3} ms.");

        return hash != null;
    }
}
