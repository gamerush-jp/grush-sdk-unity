using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GRushSdk
{
    // achievements.unlock・list の実績。JsonUtility は null の文字列と数を空と 0 に読むので、Web の層とモックが
    // hasTitle・hasDescription を添え、解除していない実績の unlockedAtMs を 0 で渡す。
    [Serializable]
    internal class GRushAchievementWire
    {
        public string key;
        public string title;
        public bool hasTitle;
        public string description;
        public bool hasDescription;
        public string icon;
        public bool hidden;
        public bool unlocked;
        public double unlockedAtMs;
    }

    [Serializable]
    internal class GRushAchievementUnlockWire
    {
        public bool newlyUnlocked;
        public GRushAchievementWire achievement;
    }

    [Serializable]
    internal class GRushAchievementListWire
    {
        public GRushAchievementWire[] achievements;
    }

    /// <summary>
    /// GameRush の Studio で定めた実績を、ゲームの中から解除し、一覧を読む。何をしたら解除かはゲームが決め、
    /// GameRush は誰がどの実績を解除したかを記録する。
    /// </summary>
    public sealed class GRushAchievementsApi
    {
        /// <summary>
        /// Studio で定めた実績（<paramref name="key"/> はその名前。英小文字・数字・<c>_</c>・<c>-</c> の 32 文字まで）を、
        /// このプレイヤーについて解除する。
        ///
        /// 解除を受けるのは、プレイヤーがこのゲームをプレイしている間だけ。フィードでカードを眺めている間（閲覧中の
        /// プレビューの間と、プレイしてから閲覧へ戻った後を含む）は、解除済みの実績でも Unavailable。起動した直後には
        /// 呼ばず、プレイ中に条件を満たしたときに呼ぶ。
        ///
        /// 同じ実績は何度解除しても失敗にならない。初めて解除した呼び出しだけ
        /// <see cref="GRushAchievementUnlockResult.NewlyUnlocked"/> が true で、解除済みの実績では false と初めて解除した
        /// 時刻が返る。解除は 2 秒に 1 回より多く呼ぶと（続けて 5 回までは通る）RateLimited なので、解除済みかどうかを
        /// まとめて知りたいときは <see cref="ListAsync"/> で読み、解除していない実績だけを、条件を満たしたときに送る。
        ///
        /// 初めて解除したとき、GameRush は解除のトースト（Studio で定めたタイトルと絵柄。ゲームからは渡せない）を出す。
        /// 埋め込みでは出ず、GameRush のアプリの一部では見えないことがある。解除の演出は GameRush のトーストだけに頼らず、
        /// NewlyUnlocked を見てゲームの中で出す。
        ///
        /// ゲストは SignInRequired、Studio で定めていないか無効にした key は AchievementNotFound、形の合わない key は
        /// InvalidParams、GameRush が解除を記録できないときは Unavailable、<see cref="GRush.IsAchievementsAvailable"/> が
        /// false の古いランタイムと GameRush の外では Unsupported。エディタのモックは <see cref="GRushMock.Achievements"/> に
        /// 置いた実績だけを受け、トーストは出さない。
        /// </summary>
        public async Task<GRushResult<GRushAchievementUnlockResult>> UnlockAsync(string key)
        {
            if (!GRush.IsAchievementsAvailable)
            {
                return GRushResult<GRushAchievementUnlockResult>.Unsupported();
            }
            var response = await GRush.CallAsync("achievements.unlock", GRushWire.StringParams("key", key));
            if (!response.Ok)
            {
                return GRushResult<GRushAchievementUnlockResult>.Failure(response.Code, response.Message);
            }
            GRushAchievementUnlockResult result;
            if (!TryReadUnlock(response.Value, out result))
            {
                return GRushResult<GRushAchievementUnlockResult>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable achievement result."
                );
            }
            return GRushResult<GRushAchievementUnlockResult>.Success(result);
        }

        /// <summary>
        /// Studio で定めた有効な実績を、Studio の並びの順で返す。それぞれ、このプレイヤーが解除したか
        /// （<see cref="GRushAchievement.Unlocked"/>）と、初めて解除した時刻を持つ。ゲストにも返り、どれも Unlocked が false。
        /// 隠し実績（<see cref="GRushAchievement.Hidden"/>）は、プレイヤーが解除するまで Title も Description も null。
        /// フィードでカードを眺めている間も読める。
        ///
        /// 5 秒に 1 回より多く呼ぶと（続けて 2 回までは通る）RateLimited、<see cref="GRush.IsAchievementsAvailable"/> が
        /// false の古いランタイムと GameRush の外では Unsupported。エディタのモックは <see cref="GRushMock.Achievements"/> に
        /// 置いた実績を返す。
        /// </summary>
        public async Task<GRushResult<GRushAchievement[]>> ListAsync()
        {
            if (!GRush.IsAchievementsAvailable)
            {
                return GRushResult<GRushAchievement[]>.Unsupported();
            }
            var response = await GRush.CallAsync("achievements.list", "{}");
            if (!response.Ok)
            {
                return GRushResult<GRushAchievement[]>.Failure(response.Code, response.Message);
            }
            GRushAchievement[] result;
            if (!TryReadList(response.Value, out result))
            {
                return GRushResult<GRushAchievement[]>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable achievement result."
                );
            }
            return GRushResult<GRushAchievement[]>.Success(result);
        }

        // JsonUtility は欠けた bool を false に読むので、生の JSON に newlyUnlocked があるかを別に確かめる。
        internal static bool TryReadUnlock(string json, out GRushAchievementUnlockResult result)
        {
            result = default(GRushAchievementUnlockResult);
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"newlyUnlocked\"", StringComparison.Ordinal) < 0)
            {
                return false;
            }
            var wire = GRushWire.Parse<GRushAchievementUnlockWire>(json);
            GRushAchievement achievement;
            if (wire == null || !TryReadAchievement(wire.achievement, out achievement))
            {
                return false;
            }
            result.NewlyUnlocked = wire.newlyUnlocked;
            result.Achievement = achievement;
            return true;
        }

        // JsonUtility は欠けた配列を空に読むことがあるので、生の JSON に achievements があるかを別に確かめる。
        // 読めない実績はゲームが出せないので捨てる。
        internal static bool TryReadList(string json, out GRushAchievement[] result)
        {
            result = null;
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"achievements\"", StringComparison.Ordinal) < 0)
            {
                return false;
            }
            var wire = GRushWire.Parse<GRushAchievementListWire>(json);
            if (wire == null || wire.achievements == null)
            {
                return false;
            }
            var list = new List<GRushAchievement>(wire.achievements.Length);
            foreach (var entry in wire.achievements)
            {
                GRushAchievement achievement;
                if (TryReadAchievement(entry, out achievement))
                {
                    list.Add(achievement);
                }
            }
            result = list.ToArray();
            return true;
        }

        // key と icon の無い実績は読めない。知らない icon は、GameRush が返した値のまま渡す。ゲームへ渡すのは下の項目だけで、
        // GameRush がほかに返す項目は読まない。
        internal static bool TryReadAchievement(GRushAchievementWire wire, out GRushAchievement result)
        {
            result = default(GRushAchievement);
            if (wire == null || string.IsNullOrEmpty(wire.key) || string.IsNullOrEmpty(wire.icon))
            {
                return false;
            }
            var at = wire.unlockedAtMs;
            result.Key = wire.key;
            result.Title = wire.hasTitle ? wire.title ?? string.Empty : null;
            result.Description = wire.hasDescription ? wire.description ?? string.Empty : null;
            result.Icon = wire.icon;
            result.Hidden = wire.hidden;
            result.Unlocked = wire.unlocked;
            result.UnlockedAtMs =
                wire.unlocked && !double.IsNaN(at) && !double.IsInfinity(at) && at > 0 ? (long)Math.Round(at) : 0;
            return true;
        }
    }
}
