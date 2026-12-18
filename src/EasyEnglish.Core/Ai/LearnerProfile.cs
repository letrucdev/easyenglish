namespace EasyEnglish.Core.Ai;

public enum CefrLevel
{
    A1,
    A2,
    B1,
    B2,
    C1,
}

[Flags]
public enum LearningGoals
{
    None = 0,
    Conversation = 1,
    WorkReading = 2,
    Exams = 4,
    Basics = 8,
}

public enum ExplanationDepth
{
    Standard,
    Simpler,
    MoreDetail,
}

public sealed record LearnerProfile(CefrLevel Level, LearningGoals Goals);