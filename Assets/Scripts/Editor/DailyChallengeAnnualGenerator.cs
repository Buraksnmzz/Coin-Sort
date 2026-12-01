using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DailyChallenge;
using Gameplay;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    public static class DailyChallengeAnnualGenerator
    {
        private const int DayCount = 365;
        private const int RoundCount = 16;
        private const int CandidateCountPerRound = 400;
        private const int BotPlayCount = 100;
        private const int MinimumReverseMoveCount = 30;
        private const int MaximumNormalReverseMoveCount = 50;
        private const int MaximumReverseMoveCount = 80;
        private const int MaximumBotMoveCount = 250;
        private const int GeneratorSeed = 731942;
        private const string PuzzleDirectory = "Assets/Resources/DailyChallenge/Puzzles";
        private const string DevelopmentDirectory = "Assets/DailyChallengeDevelopmentData";
        private const double NormalDoubleRunRatio = 0.3d;
        private const double NormalTripleRunRatio = 0.2d;
        private const double NormalQuadrupleRunRatio = 0.3d;
        private const double NormalQuintupleRunRatio = 0.2d;
        private const int NormalMinimumTargetWinRatePercent = 50;
        private const int NormalMaximumTargetWinRatePercent = 75;
        private const int HardMinimumTargetWinRatePercent = 25;
        private const int HardMaximumTargetWinRatePercent = 40;
        private const double NormalMinimumCyclicTierRatio = 0.15d;
        private const double HardMinimumCyclicTierRatio = 0.75d;
        private const double NormalMaximumInitialMergeMultiplier = 1d;
        private const double HardMaximumInitialMergeMultiplier = 1.5d;
        private const float StructuralDifficultyFailurePenalty = 1000f;
        private const float MissingCyclicTierPenalty = 100f;
        private const float ExcessInitialMergePenalty = 10f;
        private const int GenerationAttemptsPerRelaxationStep = 4;
        private const int ReverseMoveRelaxationStep = 5;

        private static readonly int[][] NormalRunPatterns =
        {
            new[] { 5, 5 },
            new[] { 2, 3, 5 },
            new[] { 2, 4, 4 },
            new[] { 3, 3, 4 },
            new[] { 2, 2, 2, 4 },
            new[] { 2, 2, 3, 3 },
            new[] { 2, 2, 2, 2, 2 }
        };

        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() }
        };

        [MenuItem("Tools/Daily Challenge/Generate Missing 365 Puzzles")]
        public static void GenerateMissingPuzzles()
        {
            Directory.CreateDirectory(PuzzleDirectory);
            Directory.CreateDirectory(DevelopmentDirectory);
            var configurations = CreateAnnualConfigurations();
            var generatedCount = 0;
            var generationCancelled = false;

            try
            {
                for (var dayIndex = 1; dayIndex <= DayCount; dayIndex++)
                {
                    var puzzlePath = GetPuzzlePath(dayIndex);
                    if (File.Exists(puzzlePath))
                    {
                        continue;
                    }

                    var searchAttempt = 1;
                    while (!File.Exists(puzzlePath))
                    {
                        if (EditorUtility.DisplayCancelableProgressBar(
                                "Daily Challenge Generation",
                                $"Generating day {dayIndex} of {DayCount}, attempt {searchAttempt}",
                                (dayIndex - 1f) / DayCount))
                        {
                            generationCancelled = true;
                            break;
                        }

                        try
                        {
                            var result = GeneratePuzzle(
                                configurations[dayIndex - 1],
                                searchAttempt);
                            File.WriteAllText(
                                GetDevelopmentPath(dayIndex),
                                JsonConvert.SerializeObject(result.DevelopmentData, JsonSettings));
                            File.WriteAllText(
                                puzzlePath,
                                JsonConvert.SerializeObject(result.Puzzle, JsonSettings));
                            generatedCount++;
                        }
                        catch (InvalidOperationException exception)
                        {
                            Debug.LogWarning(
                                $"Daily Challenge day {dayIndex} generation attempt {searchAttempt} failed. " +
                                $"The day will be retried with new seeds.{Environment.NewLine}{exception}");
                            searchAttempt++;
                        }
                        catch (AggregateException exception) when (ContainsOnlyGenerationFailures(exception))
                        {
                            Debug.LogWarning(
                                $"Daily Challenge day {dayIndex} generation attempt {searchAttempt} failed. " +
                                $"The day will be retried with new seeds.{Environment.NewLine}{exception.Flatten()}");
                            searchAttempt++;
                        }
                    }

                    if (generationCancelled)
                    {
                        break;
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }

            Debug.Log($"Daily Challenge generation finished. {generatedCount} puzzle files were created.");
        }

        [MenuItem("Tools/Daily Challenge/Validate Generated Puzzles")]
        public static void ValidateGeneratedPuzzles()
        {
            var configurations = CreateAnnualConfigurations();
            var errors = new List<string>();

            for (var dayIndex = 1; dayIndex <= DayCount; dayIndex++)
            {
                var path = GetPuzzlePath(dayIndex);
                if (!File.Exists(path))
                {
                    errors.Add($"Day {dayIndex}: puzzle file is missing.");
                    continue;
                }

                var puzzle = JsonConvert.DeserializeObject<DailyChallengePuzzleData>(File.ReadAllText(path));
                ValidatePuzzle(puzzle, configurations[dayIndex - 1], errors);
            }

            if (errors.Count > 0)
            {
                throw new InvalidDataException(string.Join(Environment.NewLine, errors));
            }

            Debug.Log("All 365 Daily Challenge puzzle files are valid.");
        }

        private static DailyChallengeGenerationResult GeneratePuzzle(
            DailyChallengeConfiguration configuration,
            int searchAttempt)
        {
            DailyChallengeCandidateResult bestCandidate = null;
            var candidateSummaries = new List<DailyChallengeCandidateSummary>(
                RoundCount * CandidateCountPerRound);

            for (var roundIndex = 0; roundIndex < RoundCount; roundIndex++)
            {
                EditorUtility.DisplayProgressBar(
                    "Daily Challenge Generation",
                    $"Day {configuration.DayIndex}: round {roundIndex + 1} of {RoundCount}",
                    roundIndex / (float)RoundCount);

                var results = new ConcurrentBag<DailyChallengeCandidateResult>();
                Parallel.For(0, CandidateCountPerRound, candidateIndex =>
                {
                    var seed = CombineSeed(
                        configuration.DayIndex,
                        roundIndex,
                        candidateIndex,
                        searchAttempt);
                    var candidate = CreateCandidate(configuration, seed);
                    var result = EvaluateCandidate(configuration, candidate, seed);
                    results.Add(result);
                });

                foreach (var result in results.OrderBy(result => result.Seed))
                {
                    candidateSummaries.Add(result.CreateSummary(roundIndex));
                    if (result.SuccessfulPlayCount > 0 &&
                        (bestCandidate == null || result.Score < bestCandidate.Score))
                    {
                        bestCandidate = result;
                    }
                }
            }

            if (bestCandidate == null)
            {
                throw new InvalidOperationException(
                    $"No solvable candidate was generated for Daily Challenge day {configuration.DayIndex}.");
            }

            var moveLimit = (bestCandidate.ShortestSolutionLength + 12) / 5 * 5;
            var timer = GetTimer(moveLimit);
            var puzzle = CreatePuzzleData(configuration, bestCandidate, moveLimit, timer);
            var developmentData = new DailyChallengeDevelopmentData
            {
                DayIndex = configuration.DayIndex,
                GeneratorSeed = GeneratorSeed,
                SearchAttempt = searchAttempt,
                RoundCount = RoundCount,
                CandidateCountPerRound = CandidateCountPerRound,
                BotPlayCount = BotPlayCount,
                TargetWinRatePercent = configuration.TargetWinRatePercent,
                SelectedCandidateSeed = bestCandidate.Seed,
                ReverseHistory = CreateReverseMoveData(
                    bestCandidate.Candidate,
                    configuration.CoinTypeCount),
                SelectedBotPlays = CreateBotPlayData(
                    configuration,
                    bestCandidate.Candidate,
                    bestCandidate.Seed),
                CandidateSummaries = candidateSummaries
            };

            return new DailyChallengeGenerationResult(puzzle, developmentData);
        }

        private static bool ContainsOnlyGenerationFailures(AggregateException exception)
        {
            return exception
                .Flatten()
                .InnerExceptions
                .All(innerException => innerException is InvalidOperationException);
        }

        private static DailyChallengeCandidate CreateCandidate(
            DailyChallengeConfiguration configuration,
            int seed)
        {
            var random = new System.Random(seed);
            var generationAttempt = 0;

            while (true)
            {
                var reverseMoveRelaxation =
                    generationAttempt / GenerationAttemptsPerRelaxationStep *
                    ReverseMoveRelaxationStep;
                if (!TryCreateReverseBoard(
                        configuration,
                        random,
                        reverseMoveRelaxation,
                        out var state,
                        out var reverseHistory) ||
                    !ValidateReverseHistory(
                        state,
                        reverseHistory,
                        configuration.CoinTypeCount))
                {
                    generationAttempt++;
                    continue;
                }

                ShuffleSlots(state, reverseHistory, random);
                if (!HasRequiredMixedness(state, configuration.MaximumSameTierRun))
                {
                    generationAttempt++;
                    continue;
                }

                if (configuration.Difficulty == DailyChallengeDifficulty.Hard &&
                    !HasBalancedHardRuns(state))
                {
                    generationAttempt++;
                    continue;
                }

                if (configuration.Difficulty == DailyChallengeDifficulty.Normal &&
                    !HasValidNormalRuns(state))
                {
                    generationAttempt++;
                    continue;
                }

                if (!HasMultipleTiersInEverySlot(state))
                {
                    generationAttempt++;
                    continue;
                }

                var hiddenCoinCount = AddHiddenCoinGroups(state, random);
                if (!ValidateCandidateState(state, configuration, hiddenCoinCount))
                {
                    generationAttempt++;
                    continue;
                }

                return new DailyChallengeCandidate(
                    state,
                    reverseHistory.Count,
                    hiddenCoinCount,
                    reverseHistory);
            }

        }

        private static int GetHardReverseMoveCount(
            DailyChallengeConfiguration configuration,
            System.Random random)
        {
            var balancedMoveCount = (int)Math.Round(
                configuration.CoinTypeCount * 17d / 3d);
            var minimum = Math.Max(MinimumReverseMoveCount, balancedMoveCount - 2);
            var maximum = Math.Min(MaximumReverseMoveCount, balancedMoveCount + 2);
            return random.Next(minimum, maximum + 1);
        }

        private static bool TryCreateReverseBoard(
            DailyChallengeConfiguration configuration,
            System.Random random,
            int reverseMoveRelaxation,
            out DailyChallengeSimulationState state,
            out List<DailyChallengeReverseStep> reverseHistory)
        {
            var generatedState = CreateSolvedState(configuration);
            state = generatedState;
            var chunkSizesByDonor = configuration.Difficulty == DailyChallengeDifficulty.Normal
                ? CreateNormalChunkSizesByDonor(
                    configuration.CoinTypeCount,
                    reverseMoveRelaxation,
                    random)
                : CreateHardChunkSizesByDonor(configuration, random);
            var emptiedDonorIndex = random.Next(configuration.CoinTypeCount);
            var constructiveReverseMoveCount =
                chunkSizesByDonor.Sum(chunkSizes => chunkSizes.Count - 1) + 1;
            reverseHistory = new List<DailyChallengeReverseStep>(
                constructiveReverseMoveCount + 2);
            var availableDestinationIndexes = new List<int>();

            for (var donorIndex = 0;
                 donorIndex < chunkSizesByDonor.Count;
                 donorIndex++)
            {
                chunkSizesByDonor[donorIndex].Sort((first, second) =>
                    second.CompareTo(first));
                if (donorIndex != emptiedDonorIndex)
                {
                    chunkSizesByDonor[donorIndex].RemoveAt(
                        chunkSizesByDonor[donorIndex].Count - 1);
                }
            }

            for (var slotIndex = configuration.CoinTypeCount;
                 slotIndex < configuration.SlotCount;
                 slotIndex++)
            {
                availableDestinationIndexes.Add(slotIndex);
            }

            while (reverseHistory.Count < constructiveReverseMoveCount)
            {
                var selectedMove = default(ConstructiveReverseMove);
                var minimumDonorPriority = int.MaxValue;
                var minimumDestinationPriority = int.MaxValue;
                var minimumRemainingChunkCount = int.MaxValue;
                var prioritizedMoveCount = 0;
                var hasEmptyDestination = availableDestinationIndexes.Any(
                    destinationIndex => generatedState.Slots[destinationIndex].Count == 0);
                for (var donorIndex = 0;
                     donorIndex < configuration.CoinTypeCount;
                     donorIndex++)
                {
                    var remainingChunks = chunkSizesByDonor[donorIndex];
                    if (remainingChunks.Count == 0)
                    {
                        continue;
                    }

                    var chunkSize = remainingChunks[remainingChunks.Count - 1];
                    var donor = generatedState.Slots[donorIndex];
                    var tier = donor[donor.Count - 1].Tier;
                    foreach (var destinationIndex in availableDestinationIndexes)
                    {
                        var destination = generatedState.Slots[destinationIndex];
                        if (destination.Count + chunkSize <=
                            DailyChallengePuzzleRules.SlotCapacity &&
                            (destination.Count == 0 ||
                             destination[destination.Count - 1].Tier != tier))
                        {
                            var donorPriority = donorIndex == emptiedDonorIndex ? 1 : 0;
                            var destinationPriority = GetDestinationPriority(
                                destination,
                                hasEmptyDestination);
                            var remainingChunkCount = remainingChunks.Count;
                            if (donorPriority < minimumDonorPriority ||
                                donorPriority == minimumDonorPriority &&
                                destinationPriority < minimumDestinationPriority ||
                                donorPriority == minimumDonorPriority &&
                                destinationPriority == minimumDestinationPriority &&
                                remainingChunkCount < minimumRemainingChunkCount)
                            {
                                minimumDonorPriority = donorPriority;
                                minimumDestinationPriority = destinationPriority;
                                minimumRemainingChunkCount = remainingChunkCount;
                                prioritizedMoveCount = 1;
                                selectedMove = new ConstructiveReverseMove(
                                    donorIndex,
                                    destinationIndex,
                                    chunkSize);
                            }
                            else if (donorPriority == minimumDonorPriority &&
                                     destinationPriority == minimumDestinationPriority &&
                                     remainingChunkCount == minimumRemainingChunkCount)
                            {
                                prioritizedMoveCount++;
                                if (random.Next(prioritizedMoveCount) == 0)
                                {
                                    selectedMove = new ConstructiveReverseMove(
                                        donorIndex,
                                        destinationIndex,
                                        chunkSize);
                                }
                            }
                        }
                    }
                }

                if (prioritizedMoveCount == 0)
                {
                    return false;
                }

                var moveDonor = generatedState.Slots[selectedMove.DonorIndex];
                var moveDestination = generatedState.Slots[selectedMove.DestinationIndex];
                var transferStartIndex = moveDonor.Count - selectedMove.ChunkSize;
                for (var index = 0; index < selectedMove.ChunkSize; index++)
                {
                    moveDestination.Add(moveDonor[transferStartIndex + index]);
                }

                moveDonor.RemoveRange(transferStartIndex, selectedMove.ChunkSize);
                reverseHistory.Add(new DailyChallengeReverseStep(
                    new DailyChallengeMove(
                        selectedMove.DestinationIndex,
                        selectedMove.DonorIndex),
                    DailyChallengeReverseOperationType.Transfer));

                var donorChunks = chunkSizesByDonor[selectedMove.DonorIndex];
                donorChunks.RemoveAt(donorChunks.Count - 1);
                if (donorChunks.Count == 0 &&
                    selectedMove.DonorIndex != emptiedDonorIndex &&
                    !availableDestinationIndexes.Contains(selectedMove.DonorIndex))
                {
                    availableDestinationIndexes.Add(selectedMove.DonorIndex);
                }
            }

            return TryCompleteStartingSlots(
                generatedState,
                configuration.Difficulty,
                reverseHistory,
                random);
        }

        private static int GetDestinationPriority(
            IReadOnlyList<CoinState> destination,
            bool hasEmptyDestination)
        {
            if (destination.Count == 0)
            {
                return hasEmptyDestination ? 0 : 2;
            }

            var firstTier = destination[0].Tier;
            foreach (var coin in destination)
            {
                if (coin.Tier != firstTier)
                {
                    return hasEmptyDestination ? 2 : 1;
                }
            }

            return hasEmptyDestination ? 1 : 0;
        }

        private static bool TryCompleteStartingSlots(
            DailyChallengeSimulationState state,
            DailyChallengeDifficulty difficulty,
            ICollection<DailyChallengeReverseStep> reverseHistory,
            System.Random random)
        {
            var transferCount = difficulty == DailyChallengeDifficulty.Normal ? 2 : 1;
            var maximumTransferCount = state.Slots.Count * 2;
            for (var completedTransferCount = 0;
                 completedTransferCount < maximumTransferCount;
                 completedTransferCount++)
            {
                var targetIndex = GetIncompleteSlotIndex(state);
                if (targetIndex < 0)
                {
                    return true;
                }

                var target = state.Slots[targetIndex];
                if (target.Count + transferCount > DailyChallengePuzzleRules.SlotCapacity)
                {
                    return false;
                }

                var targetTier = target.Count > 0 ? target[target.Count - 1].Tier : -1;
                var sourceIndexes = new List<int>();
                for (var candidateSourceIndex = 0;
                     candidateSourceIndex < state.Slots.Count;
                     candidateSourceIndex++)
                {
                    if (candidateSourceIndex == targetIndex)
                    {
                        continue;
                    }

                    var candidateSource = state.Slots[candidateSourceIndex];
                    if (candidateSource.Count > transferCount &&
                        GetTopRunLength(candidateSource) >= transferCount * 2 &&
                        candidateSource[candidateSource.Count - 1].Tier != targetTier &&
                        HasMultipleTiers(candidateSource))
                    {
                        sourceIndexes.Add(candidateSourceIndex);
                    }
                }

                if (sourceIndexes.Count == 0)
                {
                    return false;
                }

                var sourceIndex = sourceIndexes[random.Next(sourceIndexes.Count)];
                var source = state.Slots[sourceIndex];
                var transferStartIndex = source.Count - transferCount;
                for (var coinIndex = 0; coinIndex < transferCount; coinIndex++)
                {
                    target.Add(source[transferStartIndex + coinIndex]);
                }

                source.RemoveRange(transferStartIndex, transferCount);
                reverseHistory.Add(new DailyChallengeReverseStep(
                    new DailyChallengeMove(targetIndex, sourceIndex),
                    DailyChallengeReverseOperationType.Transfer));
            }

            return false;
        }

        private static int GetIncompleteSlotIndex(DailyChallengeSimulationState state)
        {
            for (var slotIndex = 0; slotIndex < state.Slots.Count; slotIndex++)
            {
                if (!HasMultipleTiers(state.Slots[slotIndex]))
                {
                    return slotIndex;
                }
            }

            return -1;
        }

        private static bool HasMultipleTiers(IReadOnlyList<CoinState> slot)
        {
            if (slot.Count == 0)
            {
                return false;
            }

            var firstTier = slot[0].Tier;
            for (var coinIndex = 1; coinIndex < slot.Count; coinIndex++)
            {
                if (slot[coinIndex].Tier != firstTier)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetTopRunLength(IReadOnlyList<CoinState> slot)
        {
            var tier = slot[slot.Count - 1].Tier;
            var runLength = 0;
            for (var coinIndex = slot.Count - 1; coinIndex >= 0; coinIndex--)
            {
                if (slot[coinIndex].Tier != tier)
                {
                    break;
                }

                runLength++;
            }

            return runLength;
        }

        private static List<List<int>> CreateHardChunkSizesByDonor(
            DailyChallengeConfiguration configuration,
            System.Random random)
        {
            var reverseMoveCount = GetHardReverseMoveCount(configuration, random);
            var totalChunkCount =
                reverseMoveCount + configuration.CoinTypeCount - 3;
            var chunkCounts = CreateChunkCounts(configuration, totalChunkCount, random);
            var chunkSizesByDonor = new List<List<int>>(configuration.CoinTypeCount);

            for (var donorIndex = 0; donorIndex < configuration.CoinTypeCount; donorIndex++)
            {
                var chunkSizes = CreateChunkSizes(
                    chunkCounts[donorIndex],
                    configuration.MaximumSameTierRun,
                    random);
                if (chunkSizes == null)
                {
                    throw new InvalidOperationException("Hard run chunks could not be created.");
                }

                chunkSizesByDonor.Add(chunkSizes);
            }

            return chunkSizesByDonor;
        }

        private static List<List<int>> CreateNormalChunkSizesByDonor(
            int coinTypeCount,
            int reverseMoveRelaxation,
            System.Random random)
        {
            var maximumAvailableReverseMoveCount = Math.Min(
                MaximumNormalReverseMoveCount,
                coinTypeCount * (DailyChallengePuzzleRules.SlotCapacity / 2 - 1) + 1);
            var relaxedMaximumReverseMoveCount = Math.Max(
                0,
                maximumAvailableReverseMoveCount - reverseMoveRelaxation);
            var relaxedMinimumReverseMoveCount = Math.Min(
                relaxedMaximumReverseMoveCount,
                Math.Max(0, MinimumReverseMoveCount - reverseMoveRelaxation));
            var minimumRequiredReverseMoveCount = random.Next(
                relaxedMinimumReverseMoveCount,
                relaxedMaximumReverseMoveCount + 1);
            var distributions =
                new Dictionary<(int Double, int Triple, int Quadruple, int Quintuple), List<int>>
                {
                    [(0, 0, 0, 0)] = new List<int>()
                };

            for (var tierIndex = 0; tierIndex < coinTypeCount; tierIndex++)
            {
                var nextDistributions =
                    new Dictionary<(int Double, int Triple, int Quadruple, int Quintuple), List<int>>();

                foreach (var distribution in distributions)
                {
                    for (var patternIndex = 0;
                         patternIndex < NormalRunPatterns.Length;
                         patternIndex++)
                    {
                        var patternCounts = CountNormalRunPattern(NormalRunPatterns[patternIndex]);
                        var combinedCounts = (
                            distribution.Key.Double + patternCounts.Double,
                            distribution.Key.Triple + patternCounts.Triple,
                            distribution.Key.Quadruple + patternCounts.Quadruple,
                            distribution.Key.Quintuple + patternCounts.Quintuple);
                        if (nextDistributions.ContainsKey(combinedCounts))
                        {
                            continue;
                        }

                        var selectedPatterns = new List<int>(distribution.Value)
                        {
                            patternIndex
                        };
                        nextDistributions.Add(combinedCounts, selectedPatterns);
                    }
                }

                distributions = nextDistributions;
            }

            var bestScore = double.MaxValue;
            var bestSelectionCount = 0;
            List<int> bestPatternIndexes = null;

            foreach (var distribution in distributions)
            {
                if (distribution.Key.Quadruple + distribution.Key.Quintuple < 2)
                {
                    continue;
                }

                var reverseMoveCount =
                    distribution.Key.Double +
                    distribution.Key.Triple +
                    distribution.Key.Quadruple +
                    distribution.Key.Quintuple -
                    coinTypeCount +
                    3;
                if (reverseMoveCount < minimumRequiredReverseMoveCount ||
                    reverseMoveCount > MaximumNormalReverseMoveCount)
                {
                    continue;
                }

                var score = CalculateNormalRunDistributionScore(distribution.Key);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestSelectionCount = 1;
                    bestPatternIndexes = distribution.Value;
                    continue;
                }

                if (Math.Abs(score - bestScore) > double.Epsilon)
                {
                    continue;
                }

                bestSelectionCount++;
                if (random.Next(bestSelectionCount) == 0)
                {
                    bestPatternIndexes = distribution.Value;
                }
            }

            Shuffle(bestPatternIndexes, random);
            var chunkSizesByDonor = new List<List<int>>(coinTypeCount);
            foreach (var patternIndex in bestPatternIndexes)
            {
                var chunkSizes = new List<int>(NormalRunPatterns[patternIndex]);
                Shuffle(chunkSizes, random);
                chunkSizesByDonor.Add(chunkSizes);
            }

            return chunkSizesByDonor;
        }

        private static (int Double, int Triple, int Quadruple, int Quintuple)
            CountNormalRunPattern(IEnumerable<int> pattern)
        {
            var doubleCount = 0;
            var tripleCount = 0;
            var quadrupleCount = 0;
            var quintupleCount = 0;

            foreach (var runLength in pattern)
            {
                switch (runLength)
                {
                    case 2:
                        doubleCount++;
                        break;
                    case 3:
                        tripleCount++;
                        break;
                    case 4:
                        quadrupleCount++;
                        break;
                    case 5:
                        quintupleCount++;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            return (doubleCount, tripleCount, quadrupleCount, quintupleCount);
        }

        private static double CalculateNormalRunDistributionScore(
            (int Double, int Triple, int Quadruple, int Quintuple) distribution)
        {
            var totalRunCount =
                distribution.Double +
                distribution.Triple +
                distribution.Quadruple +
                distribution.Quintuple;
            return
                Math.Abs(distribution.Double / (double)totalRunCount - NormalDoubleRunRatio) +
                Math.Abs(distribution.Triple / (double)totalRunCount - NormalTripleRunRatio) +
                Math.Abs(distribution.Quadruple / (double)totalRunCount - NormalQuadrupleRunRatio) +
                Math.Abs(distribution.Quintuple / (double)totalRunCount - NormalQuintupleRunRatio);
        }

        private readonly struct ConstructiveReverseMove
        {
            public int DonorIndex { get; }
            public int DestinationIndex { get; }
            public int ChunkSize { get; }

            public ConstructiveReverseMove(
                int donorIndex,
                int destinationIndex,
                int chunkSize)
            {
                DonorIndex = donorIndex;
                DestinationIndex = destinationIndex;
                ChunkSize = chunkSize;
            }
        }

        private static int[] CreateChunkCounts(
            DailyChallengeConfiguration configuration,
            int totalChunkCount,
            System.Random random)
        {
            var minimumChunkCount = (int)Math.Ceiling(
                DailyChallengePuzzleRules.SlotCapacity /
                (double)configuration.MaximumSameTierRun);
            var chunkCounts = new int[configuration.CoinTypeCount];
            for (var index = 0; index < chunkCounts.Length; index++)
            {
                chunkCounts[index] = minimumChunkCount;
            }

            var remainingChunkCount =
                totalChunkCount - minimumChunkCount * configuration.CoinTypeCount;

            while (remainingChunkCount > 0)
            {
                int selectedIndex;
                do
                {
                    selectedIndex = random.Next(chunkCounts.Length);
                } while (chunkCounts[selectedIndex] >=
                         DailyChallengePuzzleRules.SlotCapacity);

                chunkCounts[selectedIndex]++;
                remainingChunkCount--;
            }

            return chunkCounts;
        }

        private static List<int> CreateChunkSizes(
            int chunkCount,
            int maximumSameTierRun,
            System.Random random)
        {
            var chunkSizes = new List<int>(chunkCount);
            for (var index = 0; index < chunkCount; index++)
            {
                chunkSizes.Add(1);
            }

            var remainingCoins = DailyChallengePuzzleRules.SlotCapacity - chunkCount;

            while (remainingCoins > 0)
            {
                var hasAvailableChunk = false;
                for (var index = 0; index < chunkSizes.Count; index++)
                {
                    if (chunkSizes[index] < maximumSameTierRun)
                    {
                        hasAvailableChunk = true;
                        break;
                    }
                }

                if (!hasAvailableChunk)
                {
                    return null;
                }

                int selectedIndex;
                do
                {
                    selectedIndex = random.Next(chunkSizes.Count);
                } while (chunkSizes[selectedIndex] >= maximumSameTierRun);

                chunkSizes[selectedIndex]++;
                remainingCoins--;
            }

            Shuffle(chunkSizes, random);
            return chunkSizes;
        }

        private static bool HasBalancedHardRuns(DailyChallengeSimulationState state)
        {
            var singleRunCount = 0;
            var doubleRunCount = 0;

            foreach (var slot in state.Slots)
            {
                var runLength = 0;
                var previousTier = -1;
                foreach (var coin in slot)
                {
                    if (coin.Tier == previousTier)
                    {
                        runLength++;
                        continue;
                    }

                    RegisterHardRun(runLength, ref singleRunCount, ref doubleRunCount);
                    previousTier = coin.Tier;
                    runLength = 1;
                }

                RegisterHardRun(runLength, ref singleRunCount, ref doubleRunCount);
            }

            var totalRunCount = singleRunCount + doubleRunCount;
            return totalRunCount > 0 &&
                   Math.Abs(singleRunCount - doubleRunCount) <=
                   Math.Ceiling(totalRunCount * 0.1d);
        }

        private static bool HasValidNormalRuns(DailyChallengeSimulationState state)
        {
            var runCounts = new int[6];

            foreach (var slot in state.Slots)
            {
                var runLength = 0;
                var previousTier = -1;
                foreach (var coin in slot)
                {
                    if (coin.Tier == previousTier)
                    {
                        runLength++;
                        continue;
                    }

                    if (!RegisterNormalRun(runLength, runCounts))
                    {
                        return false;
                    }

                    previousTier = coin.Tier;
                    runLength = 1;
                }

                if (!RegisterNormalRun(runLength, runCounts))
                {
                    return false;
                }
            }

            var totalRunCount =
                runCounts[2] +
                runCounts[3] +
                runCounts[4] +
                runCounts[5];
            return totalRunCount > 0;
        }

        private static bool RegisterNormalRun(int runLength, IList<int> runCounts)
        {
            if (runLength == 0)
            {
                return true;
            }

            if (runLength < 2 || runLength > 5)
            {
                return false;
            }

            runCounts[runLength]++;
            return true;
        }

        private static bool HasMultipleTiersInEverySlot(
            DailyChallengeSimulationState state)
        {
            foreach (var slot in state.Slots)
            {
                if (!HasMultipleTiers(slot))
                {
                    return false;
                }
            }

            return true;
        }

        private static float CalculateStructuralDifficultyPenalty(
            DailyChallengeSimulationState state,
            DailyChallengeConfiguration configuration)
        {
            var maximumInitialMergeCount = (int)Math.Ceiling(
                configuration.CoinTypeCount *
                (configuration.Difficulty == DailyChallengeDifficulty.Normal
                    ? NormalMaximumInitialMergeMultiplier
                    : HardMaximumInitialMergeMultiplier));
            var minimumCyclicTierRatio =
                configuration.Difficulty == DailyChallengeDifficulty.Normal
                    ? NormalMinimumCyclicTierRatio
                    : HardMinimumCyclicTierRatio;
            var minimumCyclicTierCount =
                (int)Math.Ceiling(configuration.CoinTypeCount * minimumCyclicTierRatio);
            var excessInitialMergeCount = Math.Max(
                0,
                CountInitialMergeOpportunities(state) - maximumInitialMergeCount);
            var missingCyclicTierCount = Math.Max(
                0,
                minimumCyclicTierCount -
                CountCyclicTiers(state, configuration.CoinTypeCount));
            if (excessInitialMergeCount == 0 && missingCyclicTierCount == 0)
            {
                return 0f;
            }

            return StructuralDifficultyFailurePenalty +
                   missingCyclicTierCount * MissingCyclicTierPenalty +
                   excessInitialMergeCount * ExcessInitialMergePenalty;
        }

        private static int CountInitialMergeOpportunities(DailyChallengeSimulationState state)
        {
            var mergeCount = 0;

            for (var firstSlotIndex = 0;
                 firstSlotIndex < state.Slots.Count;
                 firstSlotIndex++)
            {
                var firstSlot = state.Slots[firstSlotIndex];
                if (firstSlot.Count == 0)
                {
                    continue;
                }

                var firstTier = firstSlot[firstSlot.Count - 1].Tier;
                for (var secondSlotIndex = firstSlotIndex + 1;
                     secondSlotIndex < state.Slots.Count;
                     secondSlotIndex++)
                {
                    var secondSlot = state.Slots[secondSlotIndex];
                    if (secondSlot.Count > 0 &&
                        secondSlot[secondSlot.Count - 1].Tier == firstTier)
                    {
                        mergeCount++;
                    }
                }
            }

            return mergeCount;
        }

        private static int CountCyclicTiers(
            DailyChallengeSimulationState state,
            int coinTypeCount)
        {
            var dependencies = new bool[coinTypeCount, coinTypeCount];

            foreach (var slot in state.Slots)
            {
                for (var coinIndex = 1; coinIndex < slot.Count; coinIndex++)
                {
                    var lowerTier = slot[coinIndex - 1].Tier;
                    var upperTier = slot[coinIndex].Tier;
                    if (lowerTier != upperTier)
                    {
                        dependencies[lowerTier - 1, upperTier - 1] = true;
                    }
                }
            }

            for (var intermediateTier = 0;
                 intermediateTier < coinTypeCount;
                 intermediateTier++)
            {
                for (var sourceTier = 0; sourceTier < coinTypeCount; sourceTier++)
                {
                    if (!dependencies[sourceTier, intermediateTier])
                    {
                        continue;
                    }

                    for (var targetTier = 0; targetTier < coinTypeCount; targetTier++)
                    {
                        dependencies[sourceTier, targetTier] |=
                            dependencies[intermediateTier, targetTier];
                    }
                }
            }

            var cyclicTierCount = 0;
            for (var tier = 0; tier < coinTypeCount; tier++)
            {
                if (dependencies[tier, tier])
                {
                    cyclicTierCount++;
                }
            }

            return cyclicTierCount;
        }

        private static void RegisterHardRun(
            int runLength,
            ref int singleRunCount,
            ref int doubleRunCount)
        {
            if (runLength == 1)
            {
                singleRunCount++;
            }
            else if (runLength == 2)
            {
                doubleRunCount++;
            }
        }

        private static DailyChallengeCandidateResult EvaluateCandidate(
            DailyChallengeConfiguration configuration,
            DailyChallengeCandidate candidate,
            int candidateSeed)
        {
            var structuralDifficultyPenalty = CalculateStructuralDifficultyPenalty(
                candidate.State,
                configuration);
            var simulator = new DailyChallengeBotSimulator(
                candidate.State,
                configuration.CoinTypeCount);
            var successfulPlayCount = 0;
            var shortestSolutionLength = int.MaxValue;

            for (var playIndex = 0; playIndex < BotPlayCount; playIndex++)
            {
                var playSeed = CombineSeed(candidateSeed, playIndex, 0);
                var moveCount = simulator.Run(
                    playSeed,
                    MaximumBotMoveCount,
                    out var successful);
                if (successful)
                {
                    successfulPlayCount++;
                    shortestSolutionLength = Math.Min(shortestSolutionLength, moveCount);
                }
            }

            if (successfulPlayCount == 0)
            {
                return new DailyChallengeCandidateResult(
                    candidateSeed,
                    candidate,
                    0,
                    0,
                    0f,
                    float.MaxValue,
                    structuralDifficultyPenalty);
            }

            var winRate = successfulPlayCount / (float)BotPlayCount;
            var score =
                CalculateScore(
                    configuration.Difficulty,
                    configuration.TargetWinRatePercent,
                    winRate,
                    shortestSolutionLength) +
                structuralDifficultyPenalty;
            return new DailyChallengeCandidateResult(
                candidateSeed,
                candidate,
                successfulPlayCount,
                shortestSolutionLength,
                winRate,
                score,
                structuralDifficultyPenalty);
        }

        private static List<DailyChallengeBotPlayData> CreateBotPlayData(
            DailyChallengeConfiguration configuration,
            DailyChallengeCandidate candidate,
            int candidateSeed)
        {
            var simulator = new DailyChallengeBotSimulator(
                candidate.State,
                configuration.CoinTypeCount);
            var botPlays = new List<DailyChallengeBotPlayData>(BotPlayCount);

            for (var playIndex = 0; playIndex < BotPlayCount; playIndex++)
            {
                var playSeed = CombineSeed(candidateSeed, playIndex, 0);
                var moveCount = simulator.Run(
                    playSeed,
                    MaximumBotMoveCount,
                    out var successful);
                botPlays.Add(new DailyChallengeBotPlayData
                {
                    Seed = playSeed,
                    MoveCount = moveCount,
                    Successful = successful
                });
            }

            return botPlays;
        }

        private static bool ValidateReverseHistory(
            DailyChallengeSimulationState reversedState,
            IReadOnlyList<DailyChallengeReverseStep> reverseHistory,
            int coinTypeCount)
        {
            var replayState = reversedState.Clone();
            for (var index = reverseHistory.Count - 1; index >= 0; index--)
            {
                DailyChallengePuzzleRules.ApplyMove(
                    replayState,
                    reverseHistory[index].ForwardMove,
                    coinTypeCount);
            }

            return DailyChallengePuzzleRules.IsSolved(replayState, coinTypeCount);
        }

        private static void ShuffleSlots(
            DailyChallengeSimulationState state,
            IReadOnlyList<DailyChallengeReverseStep> reverseHistory,
            System.Random random)
        {
            var oldToNew = Enumerable.Range(0, state.Slots.Count).ToArray();
            for (var index = oldToNew.Length - 1; index > 0; index--)
            {
                var swapIndex = random.Next(index + 1);
                (oldToNew[index], oldToNew[swapIndex]) = (oldToNew[swapIndex], oldToNew[index]);
            }

            var shuffledSlots = new List<List<CoinState>>(state.Slots.Count);
            var remap = new int[state.Slots.Count];
            for (var newIndex = 0; newIndex < oldToNew.Length; newIndex++)
            {
                var oldIndex = oldToNew[newIndex];
                shuffledSlots.Add(state.Slots[oldIndex]);
                remap[oldIndex] = newIndex;
            }

            state.Slots.Clear();
            state.Slots.AddRange(shuffledSlots);
            foreach (var reverseStep in reverseHistory)
            {
                reverseStep.RemapSlots(remap);
            }
        }

        private static int AddHiddenCoinGroups(
            DailyChallengeSimulationState state,
            System.Random random)
        {
            if (random.NextDouble() >= 0.2d)
            {
                return 0;
            }

            var requestedGroupCount = random.Next(1, 4);
            var candidates = new List<HiddenGroupCandidate>();
            for (var slotIndex = 0; slotIndex < state.Slots.Count; slotIndex++)
            {
                var slot = state.Slots[slotIndex];
                for (var startIndex = 0; startIndex <= slot.Count - 3; startIndex++)
                {
                    var tier = slot[startIndex].Tier;
                    if (slot[startIndex].Type == CoinType.Standard &&
                        slot[startIndex + 1].Type == CoinType.Standard &&
                        slot[startIndex + 2].Type == CoinType.Standard &&
                        slot[startIndex + 1].Tier == tier &&
                        slot[startIndex + 2].Tier == tier)
                    {
                        candidates.Add(new HiddenGroupCandidate(slotIndex, startIndex));
                    }
                }
            }

            Shuffle(candidates, random);
            var selectedGroups = new List<HiddenGroupCandidate>();
            foreach (var candidate in candidates)
            {
                if (selectedGroups.Any(selected => selected.Overlaps(candidate)))
                {
                    continue;
                }

                selectedGroups.Add(candidate);
                if (selectedGroups.Count == requestedGroupCount)
                {
                    break;
                }
            }

            for (var groupIndex = 0; groupIndex < selectedGroups.Count; groupIndex++)
            {
                var candidate = selectedGroups[groupIndex];
                var slot = state.Slots[candidate.SlotIndex];
                var groupId = groupIndex + 1;
                for (var offset = 0; offset < 3; offset++)
                {
                    var coin = slot[candidate.StartIndex + offset];
                    slot[candidate.StartIndex + offset] = new CoinState(
                        coin.Tier,
                        CoinType.Hidden,
                        offset == 2,
                        groupId);
                }
            }

            return selectedGroups.Count;
        }

        private static bool ValidateCandidateState(
            DailyChallengeSimulationState state,
            DailyChallengeConfiguration configuration,
            int hiddenCoinCount)
        {
            if (state.Slots.Count != configuration.SlotCount || hiddenCoinCount > 3)
            {
                return false;
            }

            foreach (var slot in state.Slots)
            {
                if (slot.Count > DailyChallengePuzzleRules.SlotCapacity)
                {
                    return false;
                }

                foreach (var coin in slot)
                {
                    if (coin.Tier < 1 || coin.Tier > configuration.CoinTypeCount)
                    {
                        return false;
                    }
                }
            }

            return HasRequiredMixedness(state, configuration.MaximumSameTierRun);
        }

        private static bool HasRequiredMixedness(
            DailyChallengeSimulationState state,
            int maximumSameTierRun)
        {
            foreach (var slot in state.Slots)
            {
                var runLength = 0;
                var previousTier = -1;
                foreach (var coin in slot)
                {
                    runLength = coin.Tier == previousTier ? runLength + 1 : 1;
                    if (runLength > maximumSameTierRun)
                    {
                        return false;
                    }

                    previousTier = coin.Tier;
                }
            }

            return true;
        }

        private static DailyChallengeSimulationState CreateSolvedState(
            DailyChallengeConfiguration configuration)
        {
            var slots = new List<List<CoinState>>(configuration.SlotCount);
            for (var tier = 1; tier <= configuration.CoinTypeCount; tier++)
            {
                var slot = new List<CoinState>(DailyChallengePuzzleRules.SlotCapacity);
                for (var coinIndex = 0;
                     coinIndex < DailyChallengePuzzleRules.SlotCapacity;
                     coinIndex++)
                {
                    slot.Add(new CoinState(tier, CoinType.Standard));
                }

                slots.Add(slot);
            }

            while (slots.Count < configuration.SlotCount)
            {
                slots.Add(new List<CoinState>());
            }

            return new DailyChallengeSimulationState(slots);
        }

        private static DailyChallengePuzzleData CreatePuzzleData(
            DailyChallengeConfiguration configuration,
            DailyChallengeCandidateResult bestCandidate,
            int moveLimit,
            int timer)
        {
            var boardData = new List<DailyChallengeSlotData>(bestCandidate.Candidate.State.Slots.Count);
            for (var slotIndex = 0;
                 slotIndex < bestCandidate.Candidate.State.Slots.Count;
                 slotIndex++)
            {
                var slot = bestCandidate.Candidate.State.Slots[slotIndex];
                var coinList = new List<DailyChallengeCoinData>(slot.Count);
                for (var coinIndex = 0; coinIndex < slot.Count; coinIndex++)
                {
                    var coin = slot[coinIndex];
                    coinList.Add(new DailyChallengeCoinData
                    {
                        Tier = coin.Tier,
                        CoinCount = 1,
                        HiddenState = coin.Type == CoinType.Hidden,
                        ObstacleState = coin.Type != CoinType.Standard,
                        StackPosition = coinIndex,
                        IsHiddenGroupCenter = coin.IsHiddenGroupCenter,
                        ObstacleGroupId = coin.ObstacleGroupId
                    });
                }

                boardData.Add(new DailyChallengeSlotData
                {
                    SlotIndex = slotIndex,
                    CoinList = coinList,
                    CoinCount = coinList.Count,
                    IsEmpty = coinList.Count == 0
                });
            }

            return new DailyChallengePuzzleData
            {
                DayIndex = configuration.DayIndex,
                Month = configuration.Month,
                Day = configuration.Day,
                BoardSize = configuration.BoardSize,
                Difficulty = configuration.Difficulty,
                GridWidth = 5,
                GridHeight = configuration.BoardSize == DailyChallengeBoardSize.Small ? 2 : 3,
                SlotCount = configuration.SlotCount,
                CoinTypeCount = configuration.CoinTypeCount,
                MaximumSameTierRun = configuration.MaximumSameTierRun,
                BoardData = boardData,
                HiddenCoinCount = bestCandidate.Candidate.HiddenCoinCount,
                ReverseMoveCount = bestCandidate.Candidate.ReverseMoveCount,
                FailCondition = configuration.FailCondition,
                ShortestSolutionLength = bestCandidate.ShortestSolutionLength,
                WinRate = bestCandidate.WinRate,
                TargetWinRatePercent = configuration.TargetWinRatePercent,
                Score = bestCandidate.Score,
                MoveLimit = moveLimit,
                Timer = timer
            };
        }

        private static float CalculateScore(
            DailyChallengeDifficulty difficulty,
            int targetWinRatePercent,
            float winRate,
            int shortestSolutionLength)
        {
            var winRatePercent = winRate * 100f;
            var minimumLength = difficulty == DailyChallengeDifficulty.Normal ? 30 : 50;
            var maximumLength = difficulty == DailyChallengeDifficulty.Normal ? 49 : 79;
            var winRateGap = Math.Abs(winRatePercent - targetWinRatePercent);
            var lengthGap = GetRangeGap(shortestSolutionLength, minimumLength, maximumLength);
            return winRateGap + lengthGap / 150f;
        }

        private static float GetRangeGap(float value, float minimum, float maximum)
        {
            if (value < minimum)
            {
                return minimum - value;
            }

            return value > maximum ? value - maximum : 0f;
        }

        private static int GetTimer(int moveLimit)
        {
            if (moveLimit < 60)
            {
                return 120;
            }

            if (moveLimit < 80)
            {
                return 150;
            }

            if (moveLimit < 100)
            {
                return 180;
            }

            return 210;
        }

        private static List<DailyChallengeConfiguration> CreateAnnualConfigurations()
        {
            var boardSizes = CreateBalancedSequence(
                new[]
                {
                    (DailyChallengeBoardSize.Small, 139),
                    (DailyChallengeBoardSize.Big, 135),
                    (DailyChallengeBoardSize.Huge, 91)
                },
                2);
            var difficulties = CreateBalancedSequence(
                new[]
                {
                    (DailyChallengeDifficulty.Normal, 310),
                    (DailyChallengeDifficulty.Hard, 55)
                },
                6);
            var failConditions = CreateBalancedSequence(
                new[]
                {
                    (DailyChallengeFailCondition.MoveLimit, 219),
                    (DailyChallengeFailCondition.Timer, 146)
                },
                3);
            var configurations = new List<DailyChallengeConfiguration>(DayCount);
            var date = new DateTime(2025, 1, 1);

            for (var index = 0; index < DayCount; index++)
            {
                var boardSize = boardSizes[index];
                var difficulty = difficulties[index];
                configurations.Add(new DailyChallengeConfiguration
                {
                    DayIndex = index + 1,
                    Month = date.Month,
                    Day = date.Day,
                    BoardSize = boardSize,
                    Difficulty = difficulty,
                    FailCondition = failConditions[index],
                    SlotCount = boardSize == DailyChallengeBoardSize.Small ? 10 : 15,
                    CoinTypeCount = boardSize switch
                    {
                        DailyChallengeBoardSize.Small => 8,
                        DailyChallengeBoardSize.Big => 12,
                        DailyChallengeBoardSize.Huge => 13,
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    MaximumSameTierRun = GetMaximumSameTierRun(difficulty),
                    TargetWinRatePercent = GetTargetWinRatePercent(index + 1, difficulty)
                });
                date = date.AddDays(1);
            }

            return configurations;
        }

        private static List<T> CreateBalancedSequence<T>(
            IReadOnlyList<(T Value, int Count)> targets,
            int maximumConsecutiveCount)
        {
            var remaining = targets.Select(target => target.Count).ToArray();
            var result = new List<T>(remaining.Sum());

            while (result.Count < DayCount)
            {
                var bestIndex = -1;
                var bestDeficit = double.MinValue;
                for (var index = 0; index < targets.Count; index++)
                {
                    if (remaining[index] == 0 || WouldExceedRun(
                            result,
                            targets[index].Value,
                            maximumConsecutiveCount))
                    {
                        continue;
                    }

                    var expected = targets[index].Count * (result.Count + 1d) / DayCount;
                    var actual = targets[index].Count - remaining[index];
                    var deficit = expected - actual;
                    if (deficit > bestDeficit)
                    {
                        bestDeficit = deficit;
                        bestIndex = index;
                    }
                }

                if (bestIndex < 0)
                {
                    bestIndex = Array.FindIndex(remaining, count => count > 0);
                }

                result.Add(targets[bestIndex].Value);
                remaining[bestIndex]--;
            }

            return result;
        }

        private static bool WouldExceedRun<T>(
            IReadOnlyList<T> values,
            T candidate,
            int maximumConsecutiveCount)
        {
            if (values.Count < maximumConsecutiveCount)
            {
                return false;
            }

            var comparer = EqualityComparer<T>.Default;
            for (var offset = 1; offset <= maximumConsecutiveCount; offset++)
            {
                if (!comparer.Equals(values[values.Count - offset], candidate))
                {
                    return false;
                }
            }

            return true;
        }

        private static int GetMaximumSameTierRun(DailyChallengeDifficulty difficulty)
        {
            return difficulty == DailyChallengeDifficulty.Hard ? 2 : 5;
        }

        private static int GetTargetWinRatePercent(
            int dayIndex,
            DailyChallengeDifficulty difficulty)
        {
            var random = new System.Random(
                CombineSeed(dayIndex, (int)difficulty, GeneratorSeed));
            var minimum = difficulty == DailyChallengeDifficulty.Normal
                ? NormalMinimumTargetWinRatePercent
                : HardMinimumTargetWinRatePercent;
            var maximum = difficulty == DailyChallengeDifficulty.Normal
                ? NormalMaximumTargetWinRatePercent
                : HardMaximumTargetWinRatePercent;
            return random.Next(minimum, maximum + 1);
        }

        private static void ValidatePuzzle(
            DailyChallengePuzzleData puzzle,
            DailyChallengeConfiguration configuration,
            ICollection<string> errors)
        {
            if (puzzle == null)
            {
                errors.Add($"Day {configuration.DayIndex}: JSON could not be read.");
                return;
            }

            if (puzzle.DayIndex != configuration.DayIndex ||
                puzzle.BoardSize != configuration.BoardSize ||
                puzzle.Difficulty != configuration.Difficulty ||
                puzzle.FailCondition != configuration.FailCondition ||
                puzzle.BoardData.Count != configuration.SlotCount ||
                puzzle.HiddenCoinCount > 3 ||
                puzzle.ShortestSolutionLength <= 0 ||
                puzzle.MoveLimit <= 0 ||
                puzzle.Timer <= 0)
            {
                errors.Add($"Day {configuration.DayIndex}: puzzle metadata is invalid.");
                return;
            }

            var state = DailyChallengePuzzleRules.CreateSimulationState(puzzle.BoardData);
            if (!ValidateCandidateState(state, configuration, puzzle.HiddenCoinCount))
            {
                errors.Add($"Day {configuration.DayIndex}: board data is invalid.");
            }
        }

        private static void Shuffle<T>(IList<T> values, System.Random random)
        {
            for (var index = values.Count - 1; index > 0; index--)
            {
                var swapIndex = random.Next(index + 1);
                (values[index], values[swapIndex]) = (values[swapIndex], values[index]);
            }
        }

        private static int CombineSeed(int first, int second, int third)
        {
            unchecked
            {
                var hash = GeneratorSeed;
                hash = hash * 397 ^ first;
                hash = hash * 397 ^ second;
                return hash * 397 ^ third;
            }
        }

        private static int CombineSeed(int first, int second, int third, int fourth)
        {
            unchecked
            {
                return CombineSeed(first, second, third) * 397 ^ fourth;
            }
        }

        private static string GetPuzzlePath(int dayIndex)
        {
            return $"{PuzzleDirectory}/day-{dayIndex:000}.json";
        }

        private static string GetDevelopmentPath(int dayIndex)
        {
            return $"{DevelopmentDirectory}/day-{dayIndex:000}-search.json";
        }

        private static List<DailyChallengeReverseMoveData> CreateReverseMoveData(
            DailyChallengeCandidate candidate,
            int coinTypeCount)
        {
            var replayState = candidate.State.Clone();
            foreach (var slot in replayState.Slots)
            {
                for (var coinIndex = 0; coinIndex < slot.Count; coinIndex++)
                {
                    var coin = slot[coinIndex];
                    if (coin.Type == CoinType.Hidden)
                    {
                        slot[coinIndex] = new CoinState(coin.Tier, CoinType.Standard);
                    }
                }
            }

            var reverseMoves = new DailyChallengeReverseMoveData[candidate.ReverseHistory.Count];
            for (var index = candidate.ReverseHistory.Count - 1; index >= 0; index--)
            {
                var step = candidate.ReverseHistory[index];
                DailyChallengePuzzleRules.ApplyMove(
                    replayState,
                    step.ForwardMove,
                    coinTypeCount);
                reverseMoves[index] = new DailyChallengeReverseMoveData
                {
                    SourceSlot = step.ForwardMove.SourceSlotIndex,
                    TargetSlot = step.ForwardMove.TargetSlotIndex,
                    OperationType = step.OperationType,
                    PreviousBoardState = DailyChallengePuzzleRules.CreateStateKey(replayState)
                };
            }

            return new List<DailyChallengeReverseMoveData>(reverseMoves);
        }

        private sealed class DailyChallengeConfiguration
        {
            public int DayIndex { get; set; }
            public int Month { get; set; }
            public int Day { get; set; }
            public DailyChallengeBoardSize BoardSize { get; set; }
            public DailyChallengeDifficulty Difficulty { get; set; }
            public DailyChallengeFailCondition FailCondition { get; set; }
            public int SlotCount { get; set; }
            public int CoinTypeCount { get; set; }
            public int MaximumSameTierRun { get; set; }
            public int TargetWinRatePercent { get; set; }
        }

        private sealed class DailyChallengeCandidate
        {
            public DailyChallengeSimulationState State { get; }
            public int ReverseMoveCount { get; }
            public int HiddenCoinCount { get; }
            public IReadOnlyList<DailyChallengeReverseStep> ReverseHistory { get; }

            public DailyChallengeCandidate(
                DailyChallengeSimulationState state,
                int reverseMoveCount,
                int hiddenCoinCount,
                IReadOnlyList<DailyChallengeReverseStep> reverseHistory)
            {
                State = state;
                ReverseMoveCount = reverseMoveCount;
                HiddenCoinCount = hiddenCoinCount;
                ReverseHistory = reverseHistory;
            }
        }

        private sealed class DailyChallengeCandidateResult
        {
            public int Seed { get; }
            public DailyChallengeCandidate Candidate { get; }
            public int SuccessfulPlayCount { get; }
            public int ShortestSolutionLength { get; }
            public float WinRate { get; }
            public float Score { get; }
            public float StructuralDifficultyPenalty { get; }

            public DailyChallengeCandidateResult(
                int seed,
                DailyChallengeCandidate candidate,
                int successfulPlayCount,
                int shortestSolutionLength,
                float winRate,
                float score,
                float structuralDifficultyPenalty)
            {
                Seed = seed;
                Candidate = candidate;
                SuccessfulPlayCount = successfulPlayCount;
                ShortestSolutionLength = shortestSolutionLength;
                WinRate = winRate;
                Score = score;
                StructuralDifficultyPenalty = structuralDifficultyPenalty;
            }

            public DailyChallengeCandidateSummary CreateSummary(int roundIndex)
            {
                return new DailyChallengeCandidateSummary
                {
                    Round = roundIndex + 1,
                    Seed = Seed,
                    ReverseMoveCount = Candidate.ReverseMoveCount,
                    HiddenCoinCount = Candidate.HiddenCoinCount,
                    SuccessfulPlayCount = SuccessfulPlayCount,
                    FailedPlayCount = BotPlayCount - SuccessfulPlayCount,
                    WinRate = WinRate,
                    ShortestSolutionLength = ShortestSolutionLength,
                    Score = Score,
                    StructuralDifficultyPenalty = StructuralDifficultyPenalty
                };
            }
        }

        private sealed class DailyChallengeGenerationResult
        {
            public DailyChallengePuzzleData Puzzle { get; }
            public DailyChallengeDevelopmentData DevelopmentData { get; }

            public DailyChallengeGenerationResult(
                DailyChallengePuzzleData puzzle,
                DailyChallengeDevelopmentData developmentData)
            {
                Puzzle = puzzle;
                DevelopmentData = developmentData;
            }
        }

        private sealed class HiddenGroupCandidate
        {
            public int SlotIndex { get; }
            public int StartIndex { get; }

            public HiddenGroupCandidate(int slotIndex, int startIndex)
            {
                SlotIndex = slotIndex;
                StartIndex = startIndex;
            }

            public bool Overlaps(HiddenGroupCandidate other)
            {
                return SlotIndex == other.SlotIndex &&
                       StartIndex <= other.StartIndex + 2 &&
                       other.StartIndex <= StartIndex + 2;
            }
        }

        private sealed class DailyChallengeReverseStep
        {
            public DailyChallengeMove ForwardMove { get; private set; }
            public DailyChallengeReverseOperationType OperationType { get; }

            public DailyChallengeReverseStep(
                DailyChallengeMove forwardMove,
                DailyChallengeReverseOperationType operationType)
            {
                ForwardMove = forwardMove;
                OperationType = operationType;
            }

            public void RemapSlots(IReadOnlyList<int> remap)
            {
                ForwardMove = new DailyChallengeMove(
                    remap[ForwardMove.SourceSlotIndex],
                    remap[ForwardMove.TargetSlotIndex]);
            }
        }

        private enum DailyChallengeReverseOperationType
        {
            Transfer
        }

        private sealed class DailyChallengeDevelopmentData
        {
            public int DayIndex { get; set; }
            public int GeneratorSeed { get; set; }
            public int SearchAttempt { get; set; }
            public int RoundCount { get; set; }
            public int CandidateCountPerRound { get; set; }
            public int BotPlayCount { get; set; }
            public int TargetWinRatePercent { get; set; }
            public int SelectedCandidateSeed { get; set; }
            public List<DailyChallengeReverseMoveData> ReverseHistory { get; set; }
            public List<DailyChallengeBotPlayData> SelectedBotPlays { get; set; }
            public List<DailyChallengeCandidateSummary> CandidateSummaries { get; set; }
        }

        private sealed class DailyChallengeReverseMoveData
        {
            public int SourceSlot { get; set; }
            public int TargetSlot { get; set; }
            public DailyChallengeReverseOperationType OperationType { get; set; }
            public string PreviousBoardState { get; set; }
        }

        private sealed class DailyChallengeBotPlayData
        {
            public int Seed { get; set; }
            public int MoveCount { get; set; }
            public bool Successful { get; set; }
        }

        private sealed class DailyChallengeCandidateSummary
        {
            public int Round { get; set; }
            public int Seed { get; set; }
            public int ReverseMoveCount { get; set; }
            public int HiddenCoinCount { get; set; }
            public int SuccessfulPlayCount { get; set; }
            public int FailedPlayCount { get; set; }
            public float WinRate { get; set; }
            public int ShortestSolutionLength { get; set; }
            public float Score { get; set; }
            public float StructuralDifficultyPenalty { get; set; }
        }
    }
}
