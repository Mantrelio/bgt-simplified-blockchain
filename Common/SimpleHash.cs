using System.Globalization;
using System.Numerics;

public static class SimpleHash
{
    private const ulong InputExpansionMultiplier = 0x9E3779B97F4A7C15UL;
    private const int InputRotationStep = 7;
    private const ulong OutputModulus = ulong.MaxValue - 58;

    public static string Execute(ReadOnlySpan<byte> input)
    {
        ulong[] lanes = [1, 3, 5, 7, 9, 11, 13, 15];

        foreach (byte value in input)
        {
            MixLanes(lanes, value);
        }

        MixLanes(lanes, (ulong)input.Length);
        MixLanes(lanes, 0);

        return FormatHash(lanes);
    }

    private static string FormatHash(ulong[] lanes)
    {
        return string.Concat(
            FinalizeWord(lanes[0], lanes[4]).ToString("x16", CultureInfo.InvariantCulture),
            FinalizeWord(lanes[1], lanes[5]).ToString("x16", CultureInfo.InvariantCulture),
            FinalizeWord(lanes[2], lanes[6]).ToString("x16", CultureInfo.InvariantCulture),
            FinalizeWord(lanes[3], lanes[7]).ToString("x16", CultureInfo.InvariantCulture));
    }

    private static ulong FinalizeWord(ulong laneValue, ulong pairedLaneValue)
    {
        ulong rotatedPair = BitOperations.RotateLeft(laneValue ^ pairedLaneValue, 5);
        UInt128 expandedWord = (UInt128)rotatedPair * 31UL + pairedLaneValue;
        return (ulong)(expandedWord % OutputModulus);
    }

    private static void MixLanes(ulong[] lanes, ulong roundInput)
    {
        ulong expandedInput = unchecked((roundInput + 1) * InputExpansionMultiplier);
        ulong previousLaneValue = lanes[lanes.Length - 1];

        for (int lane = 0; lane < lanes.Length; lane++)
        {
            int rotation = lane * InputRotationStep;
            ulong rotatedInput = BitOperations.RotateLeft(expandedInput, rotation);

            ulong updatedLaneValue = Mix(lanes[lane], previousLaneValue ^ rotatedInput);

            lanes[lane] = updatedLaneValue;
            previousLaneValue = updatedLaneValue;
        }
    }

    private static ulong Mix(ulong laneValue, ulong contribution)
    {
        return unchecked(BitOperations.RotateLeft(laneValue ^ contribution, 5) * 31UL);
    }
}
