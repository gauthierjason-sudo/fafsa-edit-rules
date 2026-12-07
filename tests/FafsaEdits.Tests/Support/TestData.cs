using FafsaEdits.Core.Model;

namespace FafsaEdits.Tests.Support;

public static class TestData
{
    /// <summary>The fixed "today" used by unit tests.</summary>
    public static readonly DateOnly Today = new(2026, 12, 7);

    /// <summary>The sample valid application from the assignment.</summary>
    public static FafsaApplication ValidApplication() => new()
    {
        StudentInfo = new StudentInfo
        {
            FirstName = "Jane",
            LastName = "Smith",
            Ssn = "123456789",
            DateOfBirth = new DateOnly(2003, 5, 15),
        },
        DependencyStatus = "dependent",
        MaritalStatus = "single",
        Household = new Household { NumberInHousehold = 4, NumberInCollege = 1 },
        Income = new Income { StudentIncome = 5000, ParentIncome = 65000 },
        StateOfResidence = "CA",
    };

    /// <summary>The sample invalid application from the assignment (breaks all 7 rules).</summary>
    public static FafsaApplication InvalidApplication() => new()
    {
        StudentInfo = new StudentInfo
        {
            FirstName = "John",
            LastName = "Doe",
            Ssn = "invalid",
            DateOfBirth = new DateOnly(2015, 1, 1),
        },
        DependencyStatus = "dependent",
        MaritalStatus = "married",
        Household = new Household { NumberInHousehold = 2, NumberInCollege = 5 },
        Income = new Income { StudentIncome = -1000 },
        StateOfResidence = "XX",
    };

    public static FafsaApplication WithStudent(this FafsaApplication app, Func<StudentInfo, StudentInfo> change) =>
        app with { StudentInfo = change(app.StudentInfo ?? new StudentInfo()) };
}
