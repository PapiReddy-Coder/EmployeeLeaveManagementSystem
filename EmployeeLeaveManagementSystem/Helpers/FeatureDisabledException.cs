namespace EmployeeLeaveManagementSystem.Helpers;

public sealed class FeatureDisabledException : Exception
{
    public FeatureDisabledException(string featureName) : base($"{featureName} feature is currently disabled.") { }
}
