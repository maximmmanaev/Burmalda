namespace Burmalda.Platform
{
    /// <summary>Выбирает реализацию: WebGL-плеер — Яндекс Игры, всё остальное (редактор, тесты, другие платформы) — пустая.</summary>
    public static class PlatformServicesFactory
    {
        public static IPlatformServices Create()
        {
#if BURMALDA_CRAZYGAMES_BASIC && UNITY_WEBGL && !UNITY_EDITOR
            return Select(true, crazyGamesBasic: true);
#elif UNITY_WEBGL && !UNITY_EDITOR
            return Select(true);
#else
            return Select(false);
#endif
        }

        /// <summary>Сам выбор вынесен отдельно, чтобы его можно было проверить в EditMode.</summary>
        public static IPlatformServices Select(bool isWebGlPlayer, bool crazyGamesBasic = false)
        {
            if (isWebGlPlayer && !crazyGamesBasic) return new YandexPlatformServices(new YandexJsBridge());
            return new NullPlatformServices();
        }
    }
}
