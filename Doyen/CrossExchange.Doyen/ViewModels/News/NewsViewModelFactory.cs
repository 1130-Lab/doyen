namespace CrossExchange.Doyen.ViewModels
{
    internal class NewsViewModelFactory
    {
        public static object? CreateNewsFeedViewModel()
        {
#if FREE || DEBUG_FREE
            return null;
#else
            return new DoyenNewsFeedViewModel(); 
#endif
        }
    }

    // Placeholder for when news is disabled
    internal class DisabledNewsFeedViewModel
    {
        public string Message => "News feature is not available in this build or subscription.";
    }
}