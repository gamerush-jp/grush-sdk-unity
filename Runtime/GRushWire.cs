using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GRushSdk
{
    [Serializable]
    internal class GRushProfileWire
    {
        public string displayName;
        public string avatarUrl;
    }

    [Serializable]
    internal class GRushPlayerWire
    {
        public string pseudoId;
        public bool isGuest;
        public bool profileConsent;
        public bool isCreator;
        public GRushProfileWire profile;
    }

    [Serializable]
    internal class GRushSignInResultWire
    {
        public string status;
    }

    [Serializable]
    internal class GRushPeerWire
    {
        public int index;
        public string pseudoId;
        public string displayName;
        public string avatarUrl;
    }

    [Serializable]
    internal class GRushJoinWire
    {
        public string roomId;
        public string roomCode;
        public int localPeerIndex;
        public GRushPeerWire[] peers;
        public int hostIndex;
        public int epoch;
        public string transport;
        public double serverTimeMs;

        // 古いランタイムは返さず、0 と null になる。
        public int maxPeers;
        public string topology;
    }

    [Serializable]
    internal class GRushErrorWire
    {
        public string code;
        public string message;
    }

    [Serializable]
    internal class GRushPlayerStateWire
    {
        public string pseudoId;
        public int revision;
        public string updatedAt;

        // JsonUtility は null の数値を読めないので、Web の層とモックが hasRating を添える。
        public double rating;
        public bool hasRating;
    }

    [Serializable]
    internal class GRushInboxMessageWire
    {
        public string id;
        public string from;
        public string kind;
        public string payloadJson;
        public string createdAt;
        public string readAt;
    }

    [Serializable]
    internal class GRushInboxPageWire
    {
        public GRushInboxMessageWire[] messages;
        public int unreadCount;
        public string nextCursor;
    }

    [Serializable]
    internal class GRushSentWire
    {
        public bool sent;
    }

    [Serializable]
    internal class GRushUpdatedWire
    {
        public int updated;
    }

    [Serializable]
    internal class GRushAckedWire
    {
        public int acked;
    }

    [Serializable]
    internal class GRushIdsWire
    {
        public string[] ids;
    }

    // 任意の形の offer・want・give は、Web の層とモックが JSON の文字列にして *Json に入れる。
    [Serializable]
    internal class GRushTradeWire
    {
        public string id;
        public string from;
        public string to;
        public string taker;
        public string offerJson;
        public string wantJson;
        public string offerKey;
        public string wantKey;
        public string giveJson;
        public string status;
        public string createdAt;
        public string expiresAt;
        public string settledAt;
        public string role;
        public string action;
    }

    [Serializable]
    internal class GRushTradeEnvelope
    {
        public GRushTradeWire trade;
    }

    [Serializable]
    internal class GRushTradePageWire
    {
        public GRushTradeWire[] trades;
        public string nextCursor;
    }

    [Serializable]
    internal class GRushMyTradesWire
    {
        public GRushTradeWire[] open;
        public GRushTradeWire[] pending;
    }

    [Serializable]
    internal class GRushTradeAcceptWire
    {
        public string outcome;
        public GRushTradeWire trade;
    }

    [Serializable]
    internal class GRushReportResultWire
    {
        public bool reported;
    }

    [Serializable]
    internal class GRushShopOddsWire
    {
        public string sku;
        public string name;
        public double percent;
    }

    [Serializable]
    internal class GRushShopItemRefWire
    {
        public string sku;
        public string name;
    }

    [Serializable]
    internal class GRushShopMultiWire
    {
        public int count;
        public int priceJpy;
    }

    [Serializable]
    internal class GRushShopDrawWire
    {
        public string sku;
        public string drawnSku;
        public bool fallback;
    }

    [Serializable]
    internal class GRushShopPurchaseMultiWire
    {
        public string status;
        public GRushShopDrawWire[] draws;
    }

    [Serializable]
    internal class GRushShopProductWire
    {
        public string sku;
        public string name;
        public int priceJpy;
        public string type;

        // 抽選の商品だけが持つ。JsonUtility は null のオブジェクトも既定値のオブジェクトとして読むので、fallback は sku で見る。
        public GRushShopOddsWire[] odds;
        public string duplicatePolicy;
        public GRushShopItemRefWire fallback;

        // 多連を足した抽選だけが持つ。無い商品では、JsonUtility が null か count が 0 のオブジェクトで読む。
        public GRushShopMultiWire multi;
    }

    [Serializable]
    internal class GRushShopProductsWire
    {
        public bool enabled;
        public GRushShopProductWire[] products;
    }

    [Serializable]
    internal class GRushShopPurchaseWire
    {
        public string status;
        public string sku;
        public string drawnSku;
        public bool fallback;
    }

    [Serializable]
    internal class GRushShopGrantWire
    {
        public string id;
        public string sku;
        public string createdAt;
        public bool acked;

        // 持っている数。返さない GameRush では JsonUtility が 0 で読む。
        public int count;
    }

    [Serializable]
    internal class GRushShopGrantsWire
    {
        public GRushShopGrantWire[] grants;
    }

    // 親から届く合図 grush:shop:pending の本文。
    [Serializable]
    internal class GRushShopPendingWire
    {
        public string sku;
    }

    [Serializable]
    internal class GRushPlayerStateQueryWire
    {
        public string[] pseudoIds;
    }

    [Serializable]
    internal class GRushPlayerStateEnvelope
    {
        public GRushPlayerStateWire state;
    }

    [Serializable]
    internal class GRushPlayerStateListEnvelope
    {
        public GRushPlayerStateWire[] states;
    }

    [Serializable]
    internal class GRushLeaderboardWire
    {
        public string key;
        public string title;
        public string sort;
        public string valueType;
        public string aggregation;
        public string period;
        public double minValue;
        public double maxValue;
    }

    [Serializable]
    internal class GRushLeaderboardListWire
    {
        public GRushLeaderboardWire[] leaderboards;
    }

    [Serializable]
    internal class GRushLeaderboardEntryWire
    {
        public int rank;
        public string pseudoId;
        public string displayName;
        public string avatarUrl;
        public bool isGuest;
        public double value;
        public string submittedAt;
        public bool isSelf;
    }

    [Serializable]
    internal class GRushLeaderboardPageWire
    {
        public string key;
        public string title;
        public string sort;
        public string valueType;
        public string period;
        public string periodKey;
        public bool verified;
        public GRushLeaderboardEntryWire[] entries;
        public int total;
    }

    [Serializable]
    internal class GRushLeaderboardPageEnvelope
    {
        public GRushLeaderboardPageWire leaderboard;
    }

    [Serializable]
    internal class GRushScoreResultWire
    {
        public bool accepted;
        public bool updated;
        public double value;
        public int rank;
        public bool verified;
    }

    [Serializable]
    internal class GRushScoreResultEnvelope
    {
        public GRushScoreResultWire result;
    }

    [Serializable]
    internal class GRushSubmitParamsWire
    {
        public string key;
        public double value;
    }

    [Serializable]
    internal class GRushLeaderboardQueryWire
    {
        public string key;
        public int limit;
        public int offset;
        public int range;
    }

    [Serializable]
    internal class GRushJoinParamsWire
    {
        public string mode;
        public string roomCode;
        public int targetRoomSize;
        public int maxPeers;
        public string topology;
        public string hostSelection;
    }

    internal static class GRushWire
    {
        public static string Escape(string value)
        {
            var builder = new StringBuilder(value.Length + 2);
            builder.Append('"');
            foreach (var c in value)
            {
                if (c == '"' || c == '\\')
                {
                    builder.Append('\\').Append(c);
                }
                else if (c < ' ')
                {
                    builder.Append("\\u").Append(((int)c).ToString("x4"));
                }
                else
                {
                    builder.Append(c);
                }
            }
            return builder.Append('"').ToString();
        }

        public static string JoinParams(string mode, string roomCode, int targetRoomSize)
        {
            return JoinParams(
                new GRushJoinOptions
                {
                    Mode = mode,
                    RoomCode = roomCode,
                    TargetRoomSize = targetRoomSize,
                }
            );
        }

        public static string JoinParams(GRushJoinOptions options)
        {
            var mode = options.Mode;
            var roomCode = options.RoomCode;
            var targetRoomSize = options.TargetRoomSize;
            var builder = new StringBuilder("{");
            builder.Append("\"mode\":").Append(Escape(string.IsNullOrEmpty(mode) ? "default" : mode));
            if (!string.IsNullOrEmpty(roomCode))
            {
                builder.Append(",\"roomCode\":").Append(Escape(roomCode));
            }
            if (targetRoomSize != 0)
            {
                builder.Append(",\"targetRoomSize\":").Append(targetRoomSize);
            }
            if (options.MaxPeers != 0)
            {
                builder.Append(",\"maxPeers\":").Append(options.MaxPeers);
            }
            if (options.Topology.HasValue)
            {
                builder.Append(",\"topology\":").Append(Escape(TopologyName(options.Topology.Value)));
            }
            if (options.HostSelection == GRushHostSelection.Auto)
            {
                builder.Append(",\"hostSelection\":\"auto\"");
            }
            if (options.PreferFriends)
            {
                builder.Append(",\"preferFriends\":true");
            }
            return builder.Append('}').ToString();
        }

        public static string TopologyName(GRushTopology topology)
        {
            return topology == GRushTopology.Hub ? "hub" : "mesh";
        }

        public static GRushPlayer ToPlayer(GRushPlayerWire wire)
        {
            var player = new GRushPlayer
            {
                PseudoId = wire == null ? null : wire.pseudoId,
                IsGuest = wire != null && wire.isGuest,
                ProfileConsent = wire != null && wire.profileConsent,
                IsCreator = wire != null && wire.isCreator,
            };
            if (wire != null && wire.profileConsent && wire.profile != null)
            {
                player.DisplayName = wire.profile.displayName;
                player.AvatarUrl = wire.profile.avatarUrl;
            }
            return player;
        }

        public static GRushPeer ToPeer(GRushPeerWire wire)
        {
            return new GRushPeer
            {
                Index = wire.index,
                PseudoId = wire.pseudoId,
                DisplayName = wire.displayName,
                AvatarUrl = wire.avatarUrl,
            };
        }

        public static string LeaderboardQuery(string key, int limit, int offset, int range)
        {
            var builder = new StringBuilder("{");
            builder.Append("\"key\":").Append(Escape(key ?? string.Empty));
            if (limit > 0)
            {
                builder.Append(",\"limit\":").Append(limit);
            }
            if (offset > 0)
            {
                builder.Append(",\"offset\":").Append(offset);
            }
            if (range > 0)
            {
                builder.Append(",\"range\":").Append(range);
            }
            return builder.Append('}').ToString();
        }

        public static string SubmitParams(
            string key,
            double value,
            string metadataJson,
            string operationId
        )
        {
            var builder = new StringBuilder("{");
            builder.Append("\"key\":").Append(Escape(key ?? string.Empty));
            builder
                .Append(",\"value\":")
                .Append(value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(metadataJson))
            {
                // metadata は呼び出し側が組み立てた生 JSON をそのまま載せる。
                // 壊れた JSON はサーバが 400 で弾く。
                builder.Append(",\"metadata\":").Append(metadataJson);
            }
            if (!string.IsNullOrEmpty(operationId))
            {
                builder.Append(",\"operationId\":").Append(Escape(operationId));
            }
            return builder.Append('}').ToString();
        }

        public static GRushLeaderboard ToLeaderboard(GRushLeaderboardWire wire)
        {
            return new GRushLeaderboard
            {
                Key = wire.key,
                Title = wire.title,
                Sort = wire.sort,
                ValueType = wire.valueType,
                Aggregation = wire.aggregation,
                Period = wire.period,
                MinValue = wire.minValue,
                MaxValue = wire.maxValue,
            };
        }

        public static GRushLeaderboardPage ToLeaderboardPage(
            GRushLeaderboardPageWire wire,
            string rawJson
        )
        {
            var entries = new GRushLeaderboardEntry[wire.entries == null ? 0 : wire.entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                var entry = wire.entries[index];
                entries[index] = new GRushLeaderboardEntry
                {
                    Rank = entry.rank,
                    PseudoId = entry.pseudoId,
                    DisplayName = entry.displayName,
                    AvatarUrl = entry.avatarUrl,
                    IsGuest = entry.isGuest,
                    Value = entry.value,
                    SubmittedAt = entry.submittedAt,
                    IsSelf = entry.isSelf,
                };
            }
            return new GRushLeaderboardPage
            {
                Key = wire.key,
                Title = wire.title,
                Sort = wire.sort,
                ValueType = wire.valueType,
                Period = wire.period,
                PeriodKey = wire.periodKey,
                Verified = wire.verified,
                Entries = entries,
                Total = wire.total,
                RawJson = rawJson,
            };
        }

        public static string PlayerStateParams(string payloadJson, int baseRevision)
        {
            return PlayerStateParams(payloadJson, baseRevision, false, null);
        }

        /// <summary>
        /// <paramref name="sendRating"/> が true のときだけ rating を載せる（null は消す）。
        /// false なら rating の項目を持たず、サーバは今の rating を変えない。
        /// </summary>
        public static string PlayerStateParams(
            string payloadJson,
            int baseRevision,
            bool sendRating,
            double? rating
        )
        {
            var builder = new StringBuilder("{");
            if (baseRevision >= 0)
            {
                builder.Append("\"baseRevision\":").Append(baseRevision).Append(',');
            }
            if (sendRating)
            {
                builder
                    .Append("\"rating\":")
                    .Append(rating.HasValue ? Number(rating.Value) : "null")
                    .Append(',');
            }
            // payload は呼び出し側が組み立てた生 JSON をそのまま載せる。
            // 壊れた JSON と 4KB 超はサーバが 400 で弾く。
            // **必ず最後に置く。** そうすると取り出しが「"payload": から
            // 末尾の } まで」で厳密に決まり、中身に何が入っても壊れない。
            builder
                .Append("\"payload\":")
                .Append(string.IsNullOrEmpty(payloadJson) ? "null" : payloadJson);
            return builder.Append('}').ToString();
        }

        public static string PlayerStateReportParams(string pseudoId)
        {
            return "{\"pseudoId\":" + Escape(pseudoId ?? string.Empty) + "}";
        }

        public static string PlayerStateQuery(string[] pseudoIds)
        {
            var builder = new StringBuilder("{\"pseudoIds\":[");
            if (pseudoIds != null)
            {
                for (var index = 0; index < pseudoIds.Length; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }
                    builder.Append(Escape(pseudoIds[index] ?? string.Empty));
                }
            }
            return builder.Append("]}").ToString();
        }

        public static GRushPlayerState ToPlayerState(GRushPlayerStateWire wire)
        {
            return new GRushPlayerState
            {
                PseudoId = wire.pseudoId,
                Revision = wire.revision,
                UpdatedAt = wire.updatedAt,
                Rating = wire.hasRating ? wire.rating : 0,
                HasRating = wire.hasRating,
            };
        }

        public static string Number(double value)
        {
            return value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        // 呼び出し側が組み立てた JSON をそのまま載せる。空は null として送り、ランタイムが弾く。
        private static string Raw(string json)
        {
            return string.IsNullOrEmpty(json) ? "null" : json;
        }

        public static string SampleParams(int count, bool hasRange, double minRating, double maxRating)
        {
            var fields = new List<string>();
            if (count > 0)
            {
                fields.Add("\"count\":" + count);
            }
            if (hasRange)
            {
                fields.Add("\"minRating\":" + Number(minRating));
                fields.Add("\"maxRating\":" + Number(maxRating));
            }
            return "{" + string.Join(",", fields.ToArray()) + "}";
        }

        public static string StringParams(string name, string value)
        {
            return "{\"" + name + "\":" + Escape(value ?? string.Empty) + "}";
        }

        public static string IdsParams(string[] ids)
        {
            var builder = new StringBuilder("{\"ids\":[");
            if (ids != null)
            {
                for (var index = 0; index < ids.Length; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }
                    builder.Append(Escape(ids[index] ?? string.Empty));
                }
            }
            return builder.Append("]}").ToString();
        }

        public static string InboxSendParams(string to, string kind, string payloadJson)
        {
            return "{\"to\":"
                + Escape(to ?? string.Empty)
                + ",\"kind\":"
                + Escape(kind ?? string.Empty)
                + ",\"payload\":"
                + Raw(payloadJson)
                + "}";
        }

        public static string InboxListParams(bool unreadOnly, int limit, string cursor)
        {
            var fields = new List<string>();
            if (unreadOnly)
            {
                fields.Add("\"unreadOnly\":true");
            }
            if (limit > 0)
            {
                fields.Add("\"limit\":" + limit);
            }
            if (!string.IsNullOrEmpty(cursor))
            {
                fields.Add("\"cursor\":" + Escape(cursor));
            }
            return "{" + string.Join(",", fields.ToArray()) + "}";
        }

        public static string TradeCreateParams(
            string offerJson,
            string wantJson,
            string operationId,
            GRushTradeOptions options
        )
        {
            var fields = new List<string>
            {
                "\"offer\":" + Raw(offerJson),
                "\"want\":" + Raw(wantJson),
                "\"operationId\":" + Escape(operationId ?? string.Empty),
            };
            if (!string.IsNullOrEmpty(options.OfferKey))
            {
                fields.Add("\"offerKey\":" + Escape(options.OfferKey));
            }
            if (!string.IsNullOrEmpty(options.WantKey))
            {
                fields.Add("\"wantKey\":" + Escape(options.WantKey));
            }
            if (!string.IsNullOrEmpty(options.To))
            {
                fields.Add("\"to\":" + Escape(options.To));
            }
            if (options.ExpiresInSec > 0)
            {
                fields.Add("\"expiresInSec\":" + options.ExpiresInSec);
            }
            return "{" + string.Join(",", fields.ToArray()) + "}";
        }

        public static string TradeListParams(string offerKey, string wantKey, int limit, string cursor)
        {
            var fields = new List<string>();
            if (!string.IsNullOrEmpty(offerKey))
            {
                fields.Add("\"offerKey\":" + Escape(offerKey));
            }
            if (!string.IsNullOrEmpty(wantKey))
            {
                fields.Add("\"wantKey\":" + Escape(wantKey));
            }
            if (limit > 0)
            {
                fields.Add("\"limit\":" + limit);
            }
            if (!string.IsNullOrEmpty(cursor))
            {
                fields.Add("\"cursor\":" + Escape(cursor));
            }
            return "{" + string.Join(",", fields.ToArray()) + "}";
        }

        public static string TradeAcceptParams(string tradeId, string giveJson)
        {
            return "{\"tradeId\":" + Escape(tradeId ?? string.Empty) + ",\"give\":" + Raw(giveJson) + "}";
        }

        private static string NullIfEmpty(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        public static GRushInboxMessage ToInboxMessage(GRushInboxMessageWire wire)
        {
            return new GRushInboxMessage
            {
                Id = wire.id,
                From = wire.from,
                Kind = wire.kind,
                PayloadJson = string.IsNullOrEmpty(wire.payloadJson) ? "{}" : wire.payloadJson,
                CreatedAt = wire.createdAt,
                ReadAt = NullIfEmpty(wire.readAt),
                IsRead = !string.IsNullOrEmpty(wire.readAt),
            };
        }

        public static GRushTrade ToTrade(GRushTradeWire wire)
        {
            return new GRushTrade
            {
                Id = wire.id,
                From = NullIfEmpty(wire.from),
                To = NullIfEmpty(wire.to),
                Taker = NullIfEmpty(wire.taker),
                OfferJson = string.IsNullOrEmpty(wire.offerJson) ? "{}" : wire.offerJson,
                WantJson = string.IsNullOrEmpty(wire.wantJson) ? "{}" : wire.wantJson,
                OfferKey = NullIfEmpty(wire.offerKey),
                WantKey = NullIfEmpty(wire.wantKey),
                GiveJson = NullIfEmpty(wire.giveJson),
                Status = TradeStatusOf(wire.status),
                CreatedAt = wire.createdAt,
                ExpiresAt = wire.expiresAt,
                SettledAt = NullIfEmpty(wire.settledAt),
            };
        }

        public static GRushTrade[] ToTrades(GRushTradeWire[] wires)
        {
            var source = wires ?? new GRushTradeWire[0];
            var trades = new List<GRushTrade>(source.Length);
            foreach (var wire in source)
            {
                if (wire != null && !string.IsNullOrEmpty(wire.id))
                {
                    trades.Add(ToTrade(wire));
                }
            }
            return trades.ToArray();
        }

        public static GRushPendingTrade ToPendingTrade(GRushTradeWire wire)
        {
            return new GRushPendingTrade
            {
                Trade = ToTrade(wire),
                Role =
                    wire.role == "offerer" ? GRushTradeRole.Offerer
                    : wire.role == "taker" ? GRushTradeRole.Taker
                    : GRushTradeRole.Unknown,
                Action =
                    wire.action == "receiveGive" ? GRushTradeAction.ReceiveGive
                    : wire.action == "returnOffer" ? GRushTradeAction.ReturnOffer
                    : wire.action == "receiveOffer" ? GRushTradeAction.ReceiveOffer
                    : GRushTradeAction.Unknown,
            };
        }

        public static GRushShopPurchaseStatus ShopPurchaseStatusOf(string status)
        {
            switch (status)
            {
                // GameRush はこの値を返さない。モックの GRushMock.ShopPurchaseStatus に Redirecting を置いたゲームのために読む。
#pragma warning disable CS0618
                case "redirecting":
                    return GRushShopPurchaseStatus.Redirecting;
#pragma warning restore CS0618
                case "cancelled":
                    return GRushShopPurchaseStatus.Cancelled;
                case "alreadyOwned":
                    return GRushShopPurchaseStatus.AlreadyOwned;
                case "purchased":
                    return GRushShopPurchaseStatus.Purchased;
                case "pending":
                    return GRushShopPurchaseStatus.Pending;
                default:
                    return GRushShopPurchaseStatus.Unknown;
            }
        }

        // 種類を返さない古い GameRush の商品は、どれも買い切り。
        public static string ShopRawTypeOf(string type)
        {
            return string.IsNullOrEmpty(type) ? "permanent" : type;
        }

        public static GRushShopItemType ShopItemTypeOf(string rawType)
        {
            switch (rawType)
            {
                case "permanent":
                    return GRushShopItemType.Permanent;
                case "consumable":
                    return GRushShopItemType.Consumable;
                case "lottery":
                    return GRushShopItemType.Lottery;
                default:
                    return GRushShopItemType.Unknown;
            }
        }

        public static string ShopItemTypeWire(GRushShopItemType type)
        {
            switch (type)
            {
                case GRushShopItemType.Permanent:
                    return "permanent";
                case GRushShopItemType.Consumable:
                    return "consumable";
                case GRushShopItemType.Lottery:
                    return "lottery";
                default:
                    return null;
            }
        }

        // lotteries は、抽選を返す版数（GRush.ShopLotteryProtocolVersion）以上のランタイムか。
        public static GRushShopProduct[] ToShopProducts(GRushShopProductWire[] wires, bool lotteries)
        {
            var source = wires ?? new GRushShopProductWire[0];
            var products = new List<GRushShopProduct>(source.Length);
            foreach (var wire in source)
            {
                if (wire != null && !string.IsNullOrEmpty(wire.sku))
                {
                    var rawType = ShopRawTypeOf(wire.type);
                    var product = new GRushShopProduct
                    {
                        Sku = wire.sku,
                        Name = wire.name ?? string.Empty,
                        PriceJpy = wire.priceJpy,
                        Type = ShopItemTypeOf(rawType),
                        RawType = rawType,
                        Odds = new GRushShopLotteryOdds[0],
                        DuplicatePolicy = GRushShopDuplicatePolicy.None,
                    };
                    // 抽選は確率の表を付けずには見せない。版数 15 より古いランタイムは抽選を返さないので、来ても外す。
                    if (product.Type != GRushShopItemType.Lottery || (lotteries && TryReadLottery(wire, ref product)))
                    {
                        products.Add(product);
                    }
                }
            }
            return products.ToArray();
        }

        private static bool TryReadLottery(GRushShopProductWire wire, ref GRushShopProduct product)
        {
            if (wire.odds == null || wire.odds.Length == 0)
            {
                return false;
            }
            var odds = new GRushShopLotteryOdds[wire.odds.Length];
            for (var index = 0; index < odds.Length; index++)
            {
                var entry = wire.odds[index];
                if (entry == null || string.IsNullOrEmpty(entry.sku))
                {
                    return false;
                }
                odds[index] = new GRushShopLotteryOdds
                {
                    Sku = entry.sku,
                    Name = entry.name ?? string.Empty,
                    Percent = entry.percent,
                };
            }
            switch (wire.duplicatePolicy)
            {
                case "stack":
                    product.DuplicatePolicy = GRushShopDuplicatePolicy.Stack;
                    break;
                case "fallback":
                    if (wire.fallback == null || string.IsNullOrEmpty(wire.fallback.sku))
                    {
                        return false;
                    }
                    product.DuplicatePolicy = GRushShopDuplicatePolicy.Fallback;
                    product.FallbackSku = wire.fallback.sku;
                    product.FallbackName = wire.fallback.name ?? string.Empty;
                    break;
                default:
                    return false;
            }
            product.Odds = odds;
            // 多連が読めなくても、抽選は単発で売れるので残す。
            if (wire.multi != null && wire.multi.count >= 2 && wire.multi.priceJpy > 0)
            {
                product.MultiCount = wire.multi.count;
                product.MultiPriceJpy = wire.multi.priceJpy;
            }
            return true;
        }

        // draws は purchased のときだけ読む。読めない 1 件があれば、全件を知らせる結果ではないので空にする。
        public static GRushShopPurchaseMultiResult ToShopPurchaseMultiResult(GRushShopPurchaseMultiWire wire)
        {
            var result = new GRushShopPurchaseMultiResult
            {
                Status = ShopPurchaseStatusOf(wire.status),
                RawStatus = wire.status,
                Draws = new GRushShopDraw[0],
            };
            if (wire.status != "purchased" || wire.draws == null)
            {
                return result;
            }
            var draws = new GRushShopDraw[wire.draws.Length];
            for (var index = 0; index < draws.Length; index++)
            {
                var entry = wire.draws[index];
                if (entry == null || string.IsNullOrEmpty(entry.sku) || string.IsNullOrEmpty(entry.drawnSku))
                {
                    return result;
                }
                draws[index] = new GRushShopDraw
                {
                    Sku = entry.sku,
                    DrawnSku = entry.drawnSku,
                    Fallback = entry.fallback,
                };
            }
            result.Draws = draws;
            return result;
        }

        // sku は purchased のときだけ読む。抽選の結果（drawnSku と fallback）は sku があるときだけ読む。
        public static GRushShopPurchaseResult ToShopPurchaseResult(GRushShopPurchaseWire wire)
        {
            var result = new GRushShopPurchaseResult
            {
                Status = ShopPurchaseStatusOf(wire.status),
                RawStatus = wire.status,
            };
            if (wire.status != "purchased" || string.IsNullOrEmpty(wire.sku))
            {
                return result;
            }
            result.Sku = wire.sku;
            if (!string.IsNullOrEmpty(wire.drawnSku))
            {
                result.DrawnSku = wire.drawnSku;
                result.Fallback = wire.fallback;
            }
            return result;
        }

        public static GRushShopGrant[] ToShopGrants(GRushShopGrantWire[] wires)
        {
            var source = wires ?? new GRushShopGrantWire[0];
            var grants = new List<GRushShopGrant>(source.Length);
            foreach (var wire in source)
            {
                // sku の無い付与はゲームが反映できないので捨てる。
                if (wire != null && !string.IsNullOrEmpty(wire.id) && !string.IsNullOrEmpty(wire.sku))
                {
                    grants.Add(
                        new GRushShopGrant
                        {
                            Id = wire.id,
                            Sku = wire.sku,
                            CreatedAt = wire.createdAt,
                            Acked = wire.acked,
                            Count = wire.count >= 1 ? wire.count : 1,
                        }
                    );
                }
            }
            return grants.ToArray();
        }

        public static GRushTradeStatus TradeStatusOf(string status)
        {
            switch (status)
            {
                case "open":
                    return GRushTradeStatus.Open;
                case "matched":
                    return GRushTradeStatus.Matched;
                case "cancelled":
                    return GRushTradeStatus.Cancelled;
                case "expired":
                    return GRushTradeStatus.Expired;
                default:
                    return GRushTradeStatus.Unknown;
            }
        }

        public static bool TryTradeOutcome(string outcome, out GRushTradeOutcome value)
        {
            switch (outcome)
            {
                case "matched":
                    value = GRushTradeOutcome.Matched;
                    return true;
                case "taken":
                    value = GRushTradeOutcome.Taken;
                    return true;
                case "expired":
                    value = GRushTradeOutcome.Expired;
                    return true;
                case "cancelled":
                    value = GRushTradeOutcome.Cancelled;
                    return true;
                case "notFound":
                    value = GRushTradeOutcome.NotFound;
                    return true;
                default:
                    value = GRushTradeOutcome.NotFound;
                    return false;
            }
        }

        /// <summary>
        /// <see cref="PlayerStateParams"/> が組んだ params から payload を取り出す。
        /// payload は必ず末尾にあるので、手書きの JSON パーサを持たずに済む。
        /// </summary>
        public static string ExtractPayloadJson(string paramsJson)
        {
            if (string.IsNullOrEmpty(paramsJson))
            {
                return null;
            }
            const string marker = "\"payload\":";
            var start = paramsJson.IndexOf(marker, System.StringComparison.Ordinal);
            if (start < 0)
            {
                return null;
            }
            start += marker.Length;
            var end = paramsJson.LastIndexOf('}');
            if (end <= start)
            {
                return null;
            }
            return paramsJson.Substring(start, end - start).Trim();
        }

        public static T Parse<T>(string json)
            where T : class
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
