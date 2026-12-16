namespace EasyEnglish.Core.Review;

// The FSRS memory state of one notebook item: one card per item, whatever the question type (phase 2, Q2).
public sealed class ReviewCard
{
    public long ItemId { get; set; }

    public CardState State { get; set; }

    // Position in the learning or relearning steps; null in the Review state.
    public int? Step { get; set; }

    public double? Stability { get; set; }

    public double? Difficulty { get; set; }

    public DateTimeOffset Due { get; set; }

    public DateTimeOffset? LastReview { get; set; }

    public int Reps { get; set; }

    public int Lapses { get; set; }

    public bool IsLeech { get; set; }

    public CardMemory Memory => new(State, Step, Stability, Difficulty, Due, LastReview);

    public CardSnapshot Snapshot() => new(Memory, Reps, Lapses, IsLeech);

    public void Restore(CardSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Apply(snapshot.Memory);
        Reps = snapshot.Reps;
        Lapses = snapshot.Lapses;
        IsLeech = snapshot.IsLeech;
    }

    public void Apply(CardMemory memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        State = memory.State;
        Step = memory.Step;
        Stability = memory.Stability;
        Difficulty = memory.Difficulty;
        Due = memory.Due;
        LastReview = memory.LastReview;
    }
}

public sealed record CardMemory(CardState State, int? Step, double? Stability, double? Difficulty, DateTimeOffset Due, DateTimeOffset? LastReview)
{
    public static CardMemory New(DateTimeOffset now) => new(CardState.New, 0, null, null, now, null);
}

public sealed record CardSnapshot(CardMemory Memory, int Reps, int Lapses, bool IsLeech);