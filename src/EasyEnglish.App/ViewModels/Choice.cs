namespace EasyEnglish.App.ViewModels;

// One entry of a ComboBox or RadioButtons list. Lists are typed with this non-generic base because the XAML compiler
// cannot bind a list of a generic type; the list, not the enum's numbering, decides the order.
public abstract record ChoiceItem(string Label)
{
    public sealed override string ToString() => Label;
}

public sealed record Choice<T>(T Value, string Label) : ChoiceItem(Label);

public static class Choices
{
    public static int IndexOf<T>(IReadOnlyList<ChoiceItem> choices, T value)
    {
        ArgumentNullException.ThrowIfNull(choices);
        for (int i = 0; i < choices.Count; i++)
        {
            if (choices[i] is Choice<T> choice && EqualityComparer<T>.Default.Equals(choice.Value, value))
            {
                return i;
            }
        }

        return -1;
    }

    // The value at a list position, or the fallback while nothing is selected.
    public static T ValueAt<T>(IReadOnlyList<ChoiceItem> choices, int index, T fallback)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return index >= 0 && index < choices.Count && choices[index] is Choice<T> choice ? choice.Value : fallback;
    }
}

public static class GoalChoices
{
    // The four goal tick boxes of onboarding and Settings (D2) as one set of flags.
    public static Core.Ai.LearningGoals Combine(bool conversation, bool workReading, bool exams, bool basics) =>
        (conversation ? Core.Ai.LearningGoals.Conversation : Core.Ai.LearningGoals.None)
        | (workReading ? Core.Ai.LearningGoals.WorkReading : Core.Ai.LearningGoals.None)
        | (exams ? Core.Ai.LearningGoals.Exams : Core.Ai.LearningGoals.None)
        | (basics ? Core.Ai.LearningGoals.Basics : Core.Ai.LearningGoals.None);
}