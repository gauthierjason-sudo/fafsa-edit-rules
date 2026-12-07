using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>E001: the student must be at least the minimum age (14 by default) on the evaluation date.</summary>
public sealed class StudentAgeRule : IEditRule
{
    private const string Field = "studentInfo.dateOfBirth";

    public string Id => "E001";
    public string Name => "Student Age";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Check the student's date of birth (format YYYY-MM-DD). The student must be at least 14 years old.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        var dateOfBirth = application.StudentInfo?.DateOfBirth;
        if (dateOfBirth is null)
        {
            return RuleCheck.Fail("Student date of birth is missing, so age cannot be checked.", Field);
        }

        if (dateOfBirth > context.EvaluationDate)
        {
            return RuleCheck.Fail($"Student date of birth {dateOfBirth:yyyy-MM-dd} is in the future.", Field);
        }

        var age = AgeOn(dateOfBirth.Value, context.EvaluationDate);
        var minimum = context.Options.MinimumStudentAge;
        return age >= minimum
            ? RuleCheck.Pass()
            : RuleCheck.Fail($"Student is {age} years old; the minimum age is {minimum}.", Field);
    }

    /// <summary>Whole years completed on <paramref name="onDate"/>. A Feb 29 birthday counts as Mar 1 in non-leap years.</summary>
    public static int AgeOn(DateOnly dateOfBirth, DateOnly onDate)
    {
        var age = onDate.Year - dateOfBirth.Year;

        // Compare month/day directly. DateOnly.AddYears would move Feb 29 to Feb 28, making the birthday a day early.
        if (onDate.Month < dateOfBirth.Month || (onDate.Month == dateOfBirth.Month && onDate.Day < dateOfBirth.Day))
        {
            age--;
        }

        return age;
    }
}
