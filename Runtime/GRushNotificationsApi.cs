using System;
using System.Threading.Tasks;

namespace GRushSdk
{
    // notifications.schedule・cancel の結果と引数。JsonUtility は欠けた bool を false に読むので、生の JSON に
    // scheduled があるかを別に確かめる。
    [Serializable]
    internal class GRushNotificationScheduleWire
    {
        public string key;
        public bool scheduled;
    }

    /// <summary>
    /// GameRush の Studio で定めた通知（決まった文面と送る時機）を、ゲームの中から予約・取り消す。
    /// </summary>
    public sealed class GRushNotificationsApi
    {
        /// <summary>
        /// Studio で定めた通知（<paramref name="key"/> はその名前。英小文字・数字・<c>_</c>・<c>-</c> の 32 文字まで）を、
        /// このプレイヤーについて予約する。予約すると、その通知の起点が今になり、定めた時機（遊んでから決まった時間の後・
        /// 翌日の決まった時刻）に GameRush が通知を届ける。<see cref="CancelAsync"/> で取り消した通知も、もう一度届くようになる。
        ///
        /// 通知を受け取るのは、サインインしていて、アプリで通知を有効にしているプレイヤーだけで、届くかどうかはゲームには
        /// 分からない。ゲストは SignInRequired、Studio で定めていない key は NotificationNotFound、形の合わない key は
        /// InvalidParams、2 秒に 1 回より多く呼ぶと（続けて 5 回までは通る）RateLimited、
        /// <see cref="GRush.IsNotificationsAvailable"/> が false の古いランタイムと GameRush の外では Unsupported。
        /// エディタのモックは <see cref="GRushMock.Notifications"/> に置いた key だけを受け、通知は送らない。
        /// </summary>
        public Task<GRushResult<GRushNotificationSchedule>> ScheduleAsync(string key)
        {
            return CallAsync("notifications.schedule", key);
        }

        /// <summary>
        /// このプレイヤーについて、Studio で定めた通知（<paramref name="key"/>）を取り消す。取り消した通知は、次に
        /// <see cref="ScheduleAsync"/> を呼ぶまでこのプレイヤーには届かない。失敗の Code は <see cref="ScheduleAsync"/> と同じ。
        /// </summary>
        public Task<GRushResult<GRushNotificationSchedule>> CancelAsync(string key)
        {
            return CallAsync("notifications.cancel", key);
        }

        private static async Task<GRushResult<GRushNotificationSchedule>> CallAsync(string method, string key)
        {
            if (!GRush.IsNotificationsAvailable)
            {
                return GRushResult<GRushNotificationSchedule>.Unsupported();
            }
            var response = await GRush.CallAsync(method, GRushWire.StringParams("key", key));
            if (!response.Ok)
            {
                return GRushResult<GRushNotificationSchedule>.Failure(response.Code, response.Message);
            }
            GRushNotificationSchedule result;
            if (!TryReadSchedule(response.Value, out result))
            {
                return GRushResult<GRushNotificationSchedule>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable notification result."
                );
            }
            return GRushResult<GRushNotificationSchedule>.Success(result);
        }

        internal static bool TryReadSchedule(string json, out GRushNotificationSchedule result)
        {
            result = default(GRushNotificationSchedule);
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"scheduled\"", StringComparison.Ordinal) < 0)
            {
                return false;
            }
            var wire = GRushWire.Parse<GRushNotificationScheduleWire>(json);
            if (wire == null || wire.key == null)
            {
                return false;
            }
            result.Key = wire.key;
            result.Scheduled = wire.scheduled;
            return true;
        }
    }
}
