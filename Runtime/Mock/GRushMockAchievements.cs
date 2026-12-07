using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace GRushSdk
{
    // achievements.unlock の引数。
    [Serializable]
    internal class GRushMockAchievementParamsWire
    {
        public string key;
    }

    // GRushMock.Achievements を、Studio で定めた実績に見立てる。解除は GameRush と同じ順（key の形・ゲスト・定義の有無）で
    // 断り、初めて解除した時刻を GRushMock.AchievementUnlocks に持つ。ゲストの一覧はどれも解除していない扱いで、解除して
    // いない隠し実績はタイトルも説明も返さない。トーストは出さない。
    internal static class GRushMockAchievements
    {
        // GameRush と同じ、Studio で定める実績の key の形。\z で終え、末尾の改行を通さない。
        private static readonly Regex KeyPattern = new Regex("^[a-z0-9][a-z0-9_-]{0,31}\\z");

        private const string DefaultIcon = "trophy";
        private const string DefaultRewardKind = "none";

        public static GRushRpcResponse Unlock(string paramsJson)
        {
            var wire = GRushWire.Parse<GRushMockAchievementParamsWire>(paramsJson);
            var key = wire != null ? wire.key : null;
            if (key == null || !KeyPattern.IsMatch(key))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.InvalidParams,
                    "key must be an achievement key defined in the GameRush Studio."
                );
            }
            if (!GRushMock.SignedIn)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.SignInRequired,
                    "Sign-in is required to unlock achievements."
                );
            }
            GRushMockAchievement definition = null;
            foreach (var entry in Definitions())
            {
                if (entry.Key == key)
                {
                    definition = entry;
                    break;
                }
            }
            if (definition == null)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.AchievementNotFound,
                    "No achievement is defined for key \"" + key + "\"."
                );
            }
            var unlocks = Unlocks();
            var newlyUnlocked = !unlocks.ContainsKey(key);
            if (newlyUnlocked)
            {
                unlocks[key] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
            return GRushRpcResponse.Success(
                "{\"newlyUnlocked\":" + (newlyUnlocked ? "true" : "false") + ",\"achievement\":" + Json(definition) + "}"
            );
        }

        public static GRushRpcResponse List()
        {
            var builder = new StringBuilder("{\"achievements\":[");
            var first = true;
            foreach (var definition in Definitions())
            {
                if (!first)
                {
                    builder.Append(',');
                }
                first = false;
                builder.Append(Json(definition));
            }
            return GRushRpcResponse.Success(builder.Append("]}").ToString());
        }

        private static Dictionary<string, long> Unlocks()
        {
            if (GRushMock.AchievementUnlocks == null)
            {
                GRushMock.AchievementUnlocks = new Dictionary<string, long>();
            }
            return GRushMock.AchievementUnlocks;
        }

        // key の形が合わないものと、前のものと同じ key のものは、GameRush では定められないので外す。
        private static List<GRushMockAchievement> Definitions()
        {
            var definitions = new List<GRushMockAchievement>();
            if (GRushMock.Achievements == null)
            {
                return definitions;
            }
            var seen = new HashSet<string>();
            foreach (var entry in GRushMock.Achievements)
            {
                if (entry == null || entry.Key == null || !KeyPattern.IsMatch(entry.Key) || !seen.Add(entry.Key))
                {
                    continue;
                }
                definitions.Add(entry);
            }
            return definitions;
        }

        // Web の層が渡すのと同じ形（GRushAchievementWire）で書く。
        private static string Json(GRushMockAchievement definition)
        {
            long at = 0;
            var unlocked = GRushMock.SignedIn && Unlocks().TryGetValue(definition.Key, out at);
            var concealed = definition.Hidden && !unlocked;
            // GameRush の実績は必ずタイトルを持つ。モックで省いたタイトルは key で埋める。
            var title = string.IsNullOrEmpty(definition.Title) ? definition.Key : definition.Title;
            var hasTitle = !concealed;
            var hasDescription = !concealed && !string.IsNullOrEmpty(definition.Description);
            return "{\"key\":"
                + GRushWire.Escape(definition.Key)
                + ",\"title\":"
                + GRushWire.Escape(hasTitle ? title : string.Empty)
                + ",\"hasTitle\":"
                + (hasTitle ? "true" : "false")
                + ",\"description\":"
                + GRushWire.Escape(hasDescription ? definition.Description : string.Empty)
                + ",\"hasDescription\":"
                + (hasDescription ? "true" : "false")
                + ",\"icon\":"
                + GRushWire.Escape(string.IsNullOrEmpty(definition.Icon) ? DefaultIcon : definition.Icon)
                + ",\"rewardKind\":"
                + GRushWire.Escape(
                    string.IsNullOrEmpty(definition.RewardKind) ? DefaultRewardKind : definition.RewardKind
                )
                + ",\"hidden\":"
                + (definition.Hidden ? "true" : "false")
                + ",\"unlocked\":"
                + (unlocked ? "true" : "false")
                + ",\"unlockedAtMs\":"
                + at
                + "}";
        }
    }
}
