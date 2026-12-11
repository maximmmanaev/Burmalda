namespace Burmalda.Core
{
    public static class GameText
    {
#if BURMALDA_CRAZYGAMES_BASIC
        public const bool English = true;
#else
        public const bool English = false;
#endif
        public static string Choose(string english, string russian) => English ? english : russian;
    }
}
