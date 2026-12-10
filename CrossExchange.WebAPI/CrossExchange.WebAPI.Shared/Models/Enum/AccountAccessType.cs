namespace CrossExchange.WebAPI.Shared.Models.Enum
{
    /// <summary>
    /// Represents the status of a user account
    /// </summary>
    public enum AccountStatusType
    {
        None = 0,
        Banned = 1,
        PendingVerification = 2,
        Inactive = 3,
        Suspended = 4,
        Active = 20,
        Moderator = 50,
        Administrator = 100,
        SuperAdministrator = 200,
    };

    public static class AccountStatusTypeExtensions
    {
        /// <summary>
        /// Returns true if the account status is not Active, Moderator, Administrator, or SuperAdministrator.
        /// </summary>
        public static bool IsActiveStatus(this AccountStatusType status)
        {
            return status >= AccountStatusType.Active;
        }

        public static bool IsModeratorStatus(this AccountStatusType status)
        {
            return status >= AccountStatusType.Moderator;
        }

        public static bool IsAdministratorStatus(this AccountStatusType status)
        {
            return status >= AccountStatusType.Administrator;
        }
    }
}
