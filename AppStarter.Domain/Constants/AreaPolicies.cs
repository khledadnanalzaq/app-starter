namespace AppStarter.Domain.Constants
{
    public static class AreaPolicies
    {
        // The whole Admin area: any signed-in staff member (every role except "User").
        // A new staff role created from the Roles screen is admitted automatically.
        public const string AdminArea = "AdminArea";
    }
}
