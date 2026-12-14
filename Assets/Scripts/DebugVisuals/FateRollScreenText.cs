using Burmalda.Core;
using Burmalda.FateRoll;

namespace Burmalda.DebugVisuals
{
    /// <summary>Подписи экрана Броска Судьбы (PRD v10 §16.1, §31): шансы секторов и что на кону. Чистые функции.</summary>
    public static class FateRollScreenText
    {
        public static string Title(int rollIndex) => (GameText.English ? $"Fate Roll {RomanNumeral(rollIndex)}" : $"Бросок Судьбы {RomanNumeral(rollIndex)}");

        public static string Death(FateChances c) => (GameText.English ? $"Death {Percent(c.DeathPercent)}" : $"Смерть {Percent(c.DeathPercent)}");

        public static string Altar(FateChances c) => (GameText.English ? $"Return to altar {Percent(c.AltarPercent)}" : $"К Алтарю {Percent(c.AltarPercent)}");

        public static string InPlace(FateChances c) => (GameText.English ? $"Hold position {Percent(c.InPlacePercent)}" : $"На месте {Percent(c.InPlacePercent)}");

        public static string Stake(int mana, int sarcophagi) =>
            sarcophagi > 0
                ? (GameText.English ? $"At stake: {mana} mana, {sarcophagi} sarcophagi" : $"На кону: Мана {mana}, Саркофагов {sarcophagi}")
                : (GameText.English ? $"At stake: {mana} mana" : $"На кону: Мана {mana}");

        public static string Percent(double value) => $"{(int)System.Math.Round(value)}%";

        private static string RomanNumeral(int index) => index switch { 1 => "I", 2 => "II", 3 => "III", _ => index.ToString() };
    }
}
