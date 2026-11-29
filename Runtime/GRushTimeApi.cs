using System;
using System.Threading.Tasks;

namespace GRushSdk
{
    // serverTimeMs は double で受ける。JsonUtility は数でない値や欠けた値を 0 に読むので、生の JSON に数があるかを
    // 別に確かめる。
    [Serializable]
    internal class GRushServerTimeWire
    {
        public double serverTimeMs;
    }

    /// <summary>
    /// GameRush のサーバの時刻。端末の時計を進めても変わらないので、ログインボーナスや日替わりの判定に使う。
    /// </summary>
    public sealed class GRushTimeApi
    {
        /// <summary>
        /// サーバの今の時刻を読む。呼ぶたびにサーバへ問い合わせ、往復の時間の半分を足した値を返す。誤差は往復の時間の半分まで。
        ///
        /// 読めなかったときに端末の時計で答えることはしない。サーバへ届かないときは Unavailable、2 秒に 1 回より多く
        /// 呼ぶと（続けて 3 回までは通る）RateLimited、<see cref="GRush.IsServerTimeAvailable"/> が false の古いランタイムと
        /// GameRush の外では Unsupported。毎フレーム読むなら、読んだ値と <c>Time.realtimeSinceStartupAsDouble</c> の差を
        /// 持って見積もる。エディタのモックは端末の時計を返す。
        /// </summary>
        public async Task<GRushResult<GRushServerTime>> GetServerTimeAsync()
        {
            if (!GRush.IsServerTimeAvailable)
            {
                return GRushResult<GRushServerTime>.Unsupported();
            }
            var response = await GRush.CallAsync("app.getServerTime", null);
            if (!response.Ok)
            {
                return GRushResult<GRushServerTime>.Failure(response.Code, response.Message);
            }
            GRushServerTime result;
            if (!TryReadServerTime(response.Value, out result))
            {
                return GRushResult<GRushServerTime>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable server time."
                );
            }
            return GRushResult<GRushServerTime>.Success(result);
        }

        internal static bool TryReadServerTime(string json, out GRushServerTime result)
        {
            result = default(GRushServerTime);
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"serverTimeMs\"", StringComparison.Ordinal) < 0)
            {
                return false;
            }
            var wire = GRushWire.Parse<GRushServerTimeWire>(json);
            if (wire == null || double.IsNaN(wire.serverTimeMs) || double.IsInfinity(wire.serverTimeMs) || wire.serverTimeMs <= 0)
            {
                return false;
            }
            result.ServerTimeMs = (long)Math.Round(wire.serverTimeMs);
            return true;
        }
    }
}
