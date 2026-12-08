# GameRush SDK for Unity

GameRush の GameAPI を Unity から呼ぶための UPM パッケージ。ビルドの書き出し方は [対応エンジンと書き出しガイド](https://gamerush.jp/engines)。使い方の正（ランキング・公開プレイヤー状態・投稿が弾かれる条件とエラーコード・API トークン）は [SDK ガイド](https://gamerush.jp/sdk)。

> **非推奨**: この SDK は非推奨です。今ある API は引き続き動きますが、新しい機能は [JavaScript の SDK](https://github.com/gamerush-jp/grush-sdk-js) にだけ足します。

## 導入

Package Manager の `Add package from git URL...` に次を入れる。

```text
https://github.com/gamerush-jp/grush-sdk-unity.git#v1.29.1
```

Unity 2021.3 以降。ビルドターゲットは WebGL。

## 使い方

```csharp
using GRushSdk;

var self = await GRush.Player.GetSelfAsync();
if (self.Ok)
{
    Debug.Log(self.Value.PseudoId);
}

var joined = await GRush.Net.JoinAsync("duel");
if (joined.Ok)
{
    var room = joined.Value;
    room.Message += message => Debug.Log(message.From);
    room.Error += error => Debug.LogWarning(error.Code + ": " + error.Message);
    room.Send(payload, GRushChannel.Unreliable, GRushRoom.Everyone);
}
```

部屋が1通を捨てると `GRushRoom.Error` が届く。`Code` は `"messageTooLarge"`・`"rateLimited"`・`"badFrame"`・`"targetNotAllowed"` で、ほかの値が届くこともある。部屋はつながったままで、続けて送れる。部屋が閉じるときは `Closed` だけが届く。

### 作者かどうか

`GRushPlayer.IsCreator` は、遊んでいる人がこのゲームのオーナーか、承諾済みの共同制作者なら `true`。GameRush のサーバが決め、ゲームから変えられない。デバッグメニューのような、作者にだけ見せる表示の出し分けに使う。

```csharp
var self = await GRush.Player.GetSelfAsync();
if (self.Ok && self.Value.IsCreator)
{
    debugMenu.SetActive(true);
}
```

- **権限ではない。** ゲームは遊ぶ人のブラウザで動くので、書き換えれば作者でなくても `true` に見せられる。アイテムの付与やスコアのように守りたいことを、このフラグだけで許さない。課金のテストは、GameRush が作者かどうかを確かめるテスト購入（下記「作者アイテム販売」）を使う
- ゲストは常に `false`
- 共同制作者を承諾したとき・外したときは、反映に最大 30 秒ほどかかる
- エディタのモックは既定で `true`。`GRushMock.IsCreator = false` で作者でない人として試せる（`GRushMock.SignedIn = false` では常に `false`）

### サインインを促す

`GRush.Player.RequestSignInAsync()` は、ゲストに GameRush のサインインのシートを出す。「サインインして続ける」のような、プレイヤーが押したボタンに応えて呼ぶ。

```csharp
var self = await GRush.Player.GetSelfAsync();
if (self.Ok && self.Value.IsGuest)
{
    SaveProgress();
    var asked = await GRush.Player.RequestSignInAsync();
}
```

- シートを出したら `GRushSignInStatus.Opened`、サインイン済みならシートを出さずに `AlreadySignedIn` で、どちらもすぐ返る。シートの答えは待たない
- **サインインできたかは結果では分からない。** プレイヤーがサインインすると GameRush はページを読み込み直し、ゲームは最初から起動し直す。次の起動で `GetSelfAsync` の `IsGuest` を見る。読み込み直す前にセーブしておく
- ゲームのスライドが前面にないとき・プレイヤーが別の画面（閲覧など）を見ているとき・ほかのシートが出ているときは `Unavailable`。プレイヤーがシートをサインインせずに閉じてから 3 分の間と、10 秒に 1 回より多く呼んだときは `RateLimited`
- シートを出せない面（埋め込みなど）・`GRush.IsSignInAvailable` が `false`（`protocolVersion` 16 未満）・GameRush の外では `Unsupported`
- エディタのモックはシートを出さず、`GRushMock.SignedIn` が `false` なら `Opened`、`true` なら `AlreadySignedIn` を返す

### サーバの時刻

`GRush.Time.GetServerTimeAsync()` は、端末の時計を進めても変わらない GameRush のサーバの時刻を読む。ログインボーナスや日替わりの判定に使う。

```csharp
var now = await GRush.Time.GetServerTimeAsync();
if (now.Ok && IsNewDay(lastBonusAt, now.Value.ServerTime))
{
    GiveDailyBonus(now.Value.ServerTimeMs);
}
```

- `GRushServerTime` は `ServerTimeMs`（UNIX 時刻のミリ秒）と、それを UTC にした `ServerTime`（`DateTimeOffset`）を持つ。呼ぶたびにサーバへ問い合わせ、往復の時間の半分を足して返す。誤差は往復の時間の半分まで
- 読めなかったときに端末の時計で答えることはしない。サーバへ届かないときは `Unavailable`、`GRush.IsServerTimeAvailable` が `false`（`protocolVersion` 16 未満）と GameRush の外では `Unsupported`
- 2 秒に 1 回より多く呼ぶと（続けて 3 回までは通る）`RateLimited`。毎フレーム読むなら、読んだ値と `Time.realtimeSinceStartupAsDouble` の差を持って見積もる
- エディタのモックは端末の時計を返す

### 通知の予約

`GRush.Notifications.ScheduleAsync(key)`・`CancelAsync(key)` は、GameRush の Studio で定めた通知（決まった文面と、送る時機）を、ゲームの中から予約・取り消す。送る時機は「遊んでから N 時間後」「翌日の H 時（プレイヤーの地域の時刻）」「ランキングの順位が変わったとき」から選び、文面は言語ごとに 60 文字まで書ける。

```csharp
// スタミナを使い切ったら、回復する頃に知らせる（Studio で key "stamina"・「遊んでから 3 時間後」と定める）
await GRush.Notifications.ScheduleAsync("stamina");
// 回復を待たずに遊び直したら取り消す
await GRush.Notifications.CancelAsync("stamina");
```

- `GRushNotificationSchedule` は `Key` と `Scheduled`（呼んだ後の状態）を持つ
- 時間の契機は、そのゲームを最後に遊んだ時刻と `ScheduleAsync` を呼んだ時刻の遅いほうから数える。`ScheduleAsync` を呼ばなくても、遊んだ人には定めた通知が届く。`ScheduleAsync` は起点を今に進め、`CancelAsync` で取り消した通知を戻す
- `CancelAsync` した通知は、次に `ScheduleAsync` を呼ぶまでそのプレイヤーへ届かない
- 届くのは、サインインしていてアプリで通知を有効にしている、直近 14 日以内に遊んだプレイヤーだけ。同じゲームからは 1 人に 24 時間で 1 通まで。届いたかどうかはゲームには分からない
- ゲストは `SignInRequired`、Studio で定めていない key は `NotificationNotFound`、形の合わない key（英小文字・数字・`_`・`-` の 32 文字まで）は `InvalidParams`、`GRush.IsNotificationsAvailable` が `false`（`protocolVersion` 17 未満）と GameRush の外では `Unsupported`。2 秒に 1 回より多く呼ぶと（続けて 5 回までは通る）`RateLimited`
- エディタのモックは `GRushMock.Notifications`（既定は空）に置いた key だけを受け、通知は送らない

### 実績

`GRush.Achievements.UnlockAsync(key)`・`ListAsync()` は、GameRush の Studio で定めた実績（名前の key・言語ごとのタイトルと説明・絵柄）を、ゲームの中から解除し、一覧を読む。何をしたら解除かはゲームが決め、GameRush は誰がどの実績を解除したかを記録する。

```csharp
// 最初のステージをクリアしたら解除する（Studio で key "first_clear" を定める）
var unlocked = await GRush.Achievements.UnlockAsync("first_clear");
if (unlocked.Ok && unlocked.Value.NewlyUnlocked) PlayFanfare();

// 実績の画面を出す
var list = await GRush.Achievements.ListAsync();
if (list.Ok)
{
    foreach (var item in list.Value) DrawAchievement(item.Title ?? "???", item.Icon, item.Unlocked);
}
```

- `UnlockAsync` を受けるのは、プレイヤーがこのゲームをプレイしている間だけ。フィードでカードを眺めている間（閲覧中のプレビューの間と、プレイしてから閲覧へ戻った後を含む）は、解除済みの実績でも `Unavailable`。起動した直後には呼ばず、プレイ中に条件を満たしたときに呼ぶ。`ListAsync` は、カードを眺めている間も読める
- `GRushAchievementUnlockResult` は `NewlyUnlocked` と `Achievement` を持つ。同じ実績は何度解除しても失敗にならず、初めて解除した呼び出しだけ `NewlyUnlocked` が `true`。解除済みの実績では `NewlyUnlocked` が `false` で、初めて解除した時刻が返る
- 解除済みかどうかをまとめて知りたいときは `ListAsync` で読み、解除していない実績だけを、条件を満たしたときに `UnlockAsync` する。`UnlockAsync` を続けて呼べるのは 5 回までなので、解除済みの実績をまとめて送り直すと `RateLimited` になる
- 初めて解除したとき、GameRush は解除のトースト（Studio で定めたタイトルと絵柄）を出す。トーストの文言と絵柄はゲームから渡せない。埋め込みでは出ず、GameRush のアプリの一部では見えないことがある。解除の演出は GameRush のトーストだけに頼らず、`NewlyUnlocked` を見てゲームの中で出す
- `ListAsync` は、有効な実績を Studio の並びの順で返す。`GRushAchievement` は `Key`・`Title`・`Description`・`Icon`・`Hidden`・`Unlocked`・`UnlockedAtMs`（初めて解除した UNIX 時刻のミリ秒。解除していなければ 0）・`UnlockedAt`（同じ時刻の `DateTimeOffset?`）を持つ。`Title` と `Description` はプレイヤーの表示言語で選んだ文言
- 隠し実績（`Hidden`）は、プレイヤーが解除するまで `Title` も `Description` も `null`。解除する前に題を見せたいゲームは、自分で文言を持つ。`Description` は、作者が説明を書いていないときも `null`
- `Icon` は GameRush が用意した絵柄の名前（`trophy`・`medal`・`star` など）。GameRush が返した文字列のまま入る
- ゲストは `ListAsync` を読めるが、どれも `Unlocked` が `false` で、`UnlockAsync` は `SignInRequired`
- `UnlockAsync` は、Studio で定めていないか無効にした key が `AchievementNotFound`、形の合わない key（英小文字・数字・`_`・`-` の 32 文字まで）が `InvalidParams`、プレイ中でない間と GameRush が解除を記録できないときが `Unavailable`。2 秒に 1 回より多く呼ぶと（続けて 5 回までは通る）`RateLimited`。`ListAsync` は 5 秒に 1 回より多く呼ぶと（続けて 2 回までは通る）`RateLimited`
- `GRush.IsAchievementsAvailable` が `false`（`protocolVersion` 19 未満）と GameRush の外では、どちらも `Unsupported`
- エディタのモックは `GRushMock.Achievements`（既定は空）に置いた実績を返し、その key の解除だけを受ける。トーストは出さない（下の「エディタでの動作確認」）

### 部屋の定員と形

```csharp
var joined = await GRush.Net.JoinAsync(new GRushJoinOptions
{
    Mode = "raid",
    MaxPeers = 32,
    Topology = GRushTopology.Hub,
    HostSelection = GRushHostSelection.Auto,
});
```

`JoinAsync(GRushJoinOptions)` は `Mode`・`RoomCode`・`TargetRoomSize` に加えて、部屋の定員 `MaxPeers`（1〜100 の整数、0 は未指定で 8）と形 `Topology`（`Mesh`・`Hub`、`null` は未指定で `Mesh`）とホストの選び方 `HostSelection` を渡せる。`Mesh` は全員が全員へ送る形で、定員は 16 まで。`Hub` はホストへ集める形。`TargetRoomSize` は 1〜定員。範囲の外は `InvalidParams`。部屋の振り分けは同じ `Mode` で同じ定員と形の部屋の中で行い、`RoomCode` を渡した `JoinAsync` が作った部屋は、`RoomCode` を渡さない `JoinAsync` の候補にならない（部屋の数が上限のときも）。`RoomCode` で指定した部屋が違う定員か形で既にあるときは `InvalidParams`。

`HostSelection = GRushHostSelection.Auto` では、GameRush が端末の性能と部屋までの遅延からホストを選ぶ。入室から2秒ほどの間にホストが替わることがあるので、対戦を始める前に `HostChanged` を受け止める。渡さないと最初に入った人がホストになる。

`Hub` の部屋では、ホスト以外が送れるのはホスト宛てと全員宛て（ホストにだけ届く）だけで、ほかの宛先へは送られず、`Error`（`Code` は `"targetNotAllowed"`）が届く。ホストには、ほかの参加者の送信が 50ms ごとにまとめて渡り、`Message` で1件ずつ届く。送り手ごとの順は保たれる。ホストは結果を全員へ配る。入力を受けている間のホストは、少なくとも 2 秒ごとに送る。ホストが送らない・抜ける・不在になると、GameRush はホストを替える。

1 人が送れるのは、8 人以下の `Mesh` で毎秒 30 通、9 人以上の `Mesh` と `Hub` のホスト以外で毎秒 20 通。`Hub` のホストは人数に応じて増える。超えた分は `Error`（`Code` は `"rateLimited"`）で捨てられる。

`MaxPeers`・`Topology`・`HostSelection` のどれかを渡すと `GRush.RoomConfigProtocolVersion`（11）が要り、`GRush.IsRoomConfigAvailable` が `false` の GameRush では入らずに `Unsupported` を返す。GameRush のアプリ側が古いと、定員と形を無視して 8 人の `Mesh` の部屋へ入る。そのとき `TargetRoomSize` が 9 以上なら `InvalidParams`。入った部屋の実際の定員と形は `GRushRoom.MaxPeers` と `GRushRoom.Topology` で確かめる。`protocolVersion` 11 未満の GameRush と、定員と形を伝えない部屋では `8` と `Mesh`。

### フレンドが居る部屋を優先する

```csharp
var joined = await GRush.Net.JoinAsync(new GRushJoinOptions { Mode = "arena", PreferFriends = true });
```

`PreferFriends = true` では、GameRush が相互フォローの相手が居る部屋を優先して選ぶ。同じ `Mode` と定員と形の部屋の中から選ぶ。相手の居る部屋が無いとき・ゲストのとき・プロフィールをゲームに見せない設定のとき・`RoomCode` か招待で入るときは、通常の振り分けで入り、失敗にはならない。誰が相手かはゲームへ返らない。`JoinAsync` の結果にも `GRushRoom` にも相手の情報は無く、ゲームが見るのは部屋の `Peers` だけ。フレンド優先を知らない古い GameRush のアプリでは、通常の振り分けで入る。

### フレンドを部屋へ招く

```csharp
// 部屋に入った後、「フレンドを招く」ボタンから
var invited = await GRush.Net.InviteAsync();
if (invited.Ok && invited.Value.Status == GRushInviteStatus.Sent)
{
    ShowToast(invited.Value.Count + " 人を招待しました");
}

// 招待から開いたときは、起動パラメータに部屋が入っている
var launched = await GRush.Launch.GetAsync();
if (launched.Ok && launched.Value.Invite != null)
{
    var invite = launched.Value.Invite;
    var joined = await GRush.Net.JoinAsync(invite.Mode, invite.RoomCode);
    // 招いた人が抜けた・満員・招待の期限（15 分）が切れたときは Unavailable
}
```

`GRush.Net.InviteAsync()` は引数を取らない。GameRush が相互フォローの相手を選ぶシートを出し、今入っている部屋へ招く。ゲームは部屋も相手も選べず、受け取るのは `GRushInviteResult` の `Status`（1人以上へ送ったら `Sent`、送らずに閉じたら `Cancelled`）と `Count`（送った人数。`Cancelled` では 0）だけ。選べるのは部屋の空いた席の数と 30 人の小さいほうまで。シートを出している間もゲームは止まらず、部屋の相手との対戦は続く。シートを出せないときは、出さずにすぐ `Cancelled` が返る。ゲームのスライドが前面にないとき・プレイヤーが別の画面（閲覧など）を見ているとき、送らずに閉じたスライドで閉じてから 60 秒の間がそう。

部屋に居なければ `Unavailable`、ゲストなら `SignInRequired`、5 秒に 1 回より多く呼ぶと `RateLimited`。GameRush が招待を送れなかったとき（GameRush のサーバの招待の上限・空いた席の不足・部屋を出たなど）は、シートの中に理由が出る。ゲームへエラーは返らず、閉じると `Cancelled`。シートを出せない面（埋め込みなど）と、`GRush.IsInviteAvailable` が `false`（`protocolVersion` が `GRush.InviteProtocolVersion`（13）未満）の GameRush と GameRush の外では `Unsupported`。

招かれた人が通知から開くと、そのゲームの `GRushLaunch.Invite` に `Mode` と `RoomCode` が入る（ほかは `null`）。そのまま `JoinAsync(Mode, RoomCode)` に渡すと招いた人の部屋へ入る。招待の `Mode` と `RoomCode` の join は招待の部屋にだけ入り、招いた人が部屋を出た・満員・招待の期限（15 分）が切れたときは、新しい部屋を作らずに `Unavailable`。招待の部屋への join は `GRushJoinOptions` の `MaxPeers`・`Topology` を見ず、部屋の定員と形で入る。招待で一度部屋に入った後の join（部屋の寿命や切断の後の入り直し）は招待の join にならず、部屋コードを渡した普通の join になる。別のゲームへスワイプしてから戻った後の join も同じ。

### 部屋の相手をフォローできるようにする

```csharp
// プレイヤー一覧やリザルト画面の「フォロー」ボタンから
await GRush.Net.OpenPeerProfileAsync(peer.PseudoId); // peer は GRush.Net.Room.Peers の1人
```

`GRush.Net.OpenPeerProfileAsync(pseudoId)` に部屋の `Peers` の `PseudoId` を渡すと、GameRush がその相手のプロフィールのシートを出し、プレイヤーはその場でフォローできる。シートは GameRush が描き、相手の名前・ハンドル・フォローの関係はゲームへ渡らない。開けるのは、今の部屋に居る相手と、最近 30 分以内に同じ部屋に居た相手（新しい順に 32 人まで）で、どちらもその相手と同じ部屋に揃ってから 60 分まで。部屋を出た後のリザルト画面からも開ける。結果はプレイヤーがシートを閉じると返り、`GRushPeerProfileResult.Status` はいつも `Closed`。フォロー・ブロック・通報をしたか、相手のプロフィールを出せたか（相手がゲストか、プロフィールをゲームに見せない設定か）は返らない。シートを出している間もゲームは止まらない。シートを出せないときは、出さずにすぐ `Closed` が返る。ゲームのスライドが前面にないとき・プレイヤーが別の画面（閲覧など）を見ているとき、シートを閉じた（時間切れと前面の替わりを含む）スライドで、閉じてから 15 秒の間がそう。

疑似 ID の形でない値は `InvalidParams`、ゲストなら `SignInRequired`、自分と、同じ部屋に居たことの無い相手と、同じ部屋に揃ってから 60 分を過ぎた相手は `Unavailable`、3 秒に 1 回より多く呼ぶと（続けて 2 回までは通る）`RateLimited`。シートを出せない面（埋め込みなど）と、`GRush.IsPeerProfileAvailable` が `false`（`protocolVersion` が `GRush.PeerProfileProtocolVersion`（18）未満）の GameRush と GameRush の外では `Unsupported`。

`GRush` は例外を投げない。GameRush の外で動かした場合も `GRushResult<T>.Ok` が `false`、`Code` が `GRushErrorCode.Unsupported` になるだけで、ゲームは止まらない（アナリティクスは `bool` を返す。下記）。

### 相手探し

```csharp
await GRush.PlayerState.SetMineAsync("{\"deck\":\"fire\",\"level\":12}", -1, 1520);
var found = await GRush.PlayerState.SampleAsync(5, 1400, 1600);
if (found.Ok)
{
    foreach (var rival in found.Value.States) Debug.Log(rival.PseudoId + " " + rival.Rating);
}
```

`SampleAsync` は同じゲームの他プレイヤーの公開状態をランダムに返す（件数は 1〜20、既定 10）。自分と運営が伏せた状態は返らず、名前も返らない。範囲を渡すと、rating の無い状態は返らない。payload は `RawJson`（応答そのもの）から読む。`SetMineAsync` の第3引数の rating は -1e9 より大きく 1e9 より小さい数値で、`null` で消し、2引数の版では今の値のまま。`GRushPlayerState.HasRating` が false なら rating は書かれていない。`GRush.IsMatchmakingAvailable` が `false`（`protocolVersion` 7 未満）では `SampleAsync` が `Unsupported`、`SetMineAsync` は rating を送らずに payload だけを書く。

### 確認用の表示

GameRush の確認用の表示では、公開プレイヤー状態の写しがゲームに渡る。受け取ったら、その状態が他プレイヤーにどう見えるかを、普段と同じ描き方で描く。

```csharp
GRush.PlayerState.PreviewReceived += page =>
{
    var state = page.States[0];
    ShowRival(state.PseudoId, page.RawJson); // payload は RawJson の state.payload から読む
};
```

渡る `GRushPlayerStatePage` は `GetMineAsync` と同じ形で、`States` に1件、`Exists` が `true`、`RawJson` は `{"state":{...}}`。自分の状態とは限らない。`PreviewReceived` は次の `Update` で呼ばれ、同じ写しは1回だけ渡る。購読より前に届いた写しは購読したときに渡るので、起動の早いうちに購読しておけばよい。購読が1つ以上あるあいだだけ GameRush から受け取り、すべて外すと受け取りをやめる。普段のプレイでは呼ばれない。`GRush.IsPlayerStatePreviewAvailable` が `false`（`protocolVersion` 10 未満）と GameRush の外では呼ばれず、例外も投げない。`GRush.UseBackend` でバックエンドを差し替えても、登録済みの `PreviewReceived` は新しいバックエンドの写しを受け続ける。

### 受信箱

```csharp
await GRush.Inbox.SendAsync(rivalPseudoId, "battleResult", "{\"stage\":3,\"win\":true}");
var inbox = await GRush.Inbox.ListAsync(true);
if (inbox.Ok)
{
    foreach (var message in inbox.Value.Messages)
    {
        var result = JsonUtility.FromJson<BattleResult>(message.PayloadJson);
    }
}
```

同じゲームの疑似 ID 宛てに、小さい構造化メッセージ（非同期対戦の結果の通知など）を送る。ゲストも送受信できる。**payload で文章や画像は送れない。** payload は JSON オブジェクトで、文字列の値とキーは識別子（`^[A-Za-z0-9_.:-]{1,32}$`）だけ、ほかは数値・真偽値・null。入れ子は最上位を 1 段目として 4 段まで、値は合計 64 個まで、詰めた JSON で 1KB まで。`kind` は `^[A-Za-z0-9._:-]{1,32}$`。合わなければ `InvalidParams`。利用者どうしの文章や画像のやりとりには使わない。

`ListAsync(unreadOnly, limit, cursor)` は新しい順（`limit` は 1〜50、0 なら 20）。続きは `NextCursor` を渡して読む。`MarkReadAsync` / `RemoveAsync` は 1 回 50 件まで。同じゲームの疑似 ID でない宛先は `InvalidParams`、送りすぎ（毎時・毎日の上限）は `RateLimited` で、時間が経てば回復する。`ReportAsync(messageId)` は GameRush が確認を出し、承諾されたら `true`。通報すると送り手をブロックし、その相手のメッセージと出品は見えなくなる。ゲストは `SignInRequired`。`GRush.IsInboxAvailable` が `false`（`protocolVersion` 7 未満）ではどれも `Unsupported`。

### 交換所

```csharp
// 1. 出すアイテムをセーブで仮置きにし、2. operationId と一緒に保存してから出品する。
var created = await GRush.Trade.CreateAsync(
    "{\"item\":\"sword\",\"count\":1}",
    "{\"item\":\"gem\",\"count\":3}",
    save.EscrowOperationId,
    new GRushTradeOptions { OfferKey = "sword", WantKey = "gem" }
);

// 4. 終わった取引をセーブへ反映し、保存してから Ack する。5. 取引 ID で二度反映しない。
var mine = await GRush.Trade.MineAsync();
```

プレイヤーがアイテムを出品し、同じゲームの別のプレイヤーが `AcceptAsync(tradeId, giveJson)` で受ける。ゲストも出品・受諾できる。GameRush はアイテムの正当性を確かめず、交換が片方だけ成立しないことと、終わった取引を取りこぼさないことだけを保証する。

取りこぼさないために、次の順で使う。

1. 出品の前に、出すアイテムを手元のセーブで仮置き（使えない状態）にする
2. `operationId`（`^[A-Za-z0-9._:-]{1,64}$`）をセーブに保存してから `CreateAsync` する
3. 応答が失われたら、同じ `operationId` で呼び直す。同じ `operationId` の再送は、中身によらず先に作った出品を返す
4. `MineAsync` の `Pending` をセーブに反映し、セーブを永続化してから `AckAsync` する（`AckAsync` に渡せる id は 1 回 50 件まで）
5. 反映済みの取引 ID をセーブに持ち、同じ取引を二度反映しない

`Pending` の `Action` は `ReceiveGive`（出品者が `GiveJson` を受け取る）・`ReturnOffer`（出品者が `OfferJson` を戻す。取り下げ・期限切れ・運営の非表示）・`ReceiveOffer`（受けた側が `OfferJson` を受け取る）。`Unknown` は反映せず、Ack もしない。

受付中の出品が 10 件あるときの `CreateAsync` は `InvalidParams` で、待っても直らない（取り下げるか、成立・期限切れを待つ）。毎日 30 件の出品と毎時 30 件の受諾の上限は `RateLimited` で、時間が経てば回復する。

**offer・want・give で文章や画像は送れない。** 形は受信箱の payload と同じで、大きさは詰めた JSON で offer 2KB・want 1KB・give 2KB まで。`OfferJson` などはそのまま `JsonUtility.FromJson` でゲームの型に読める。利用者どうしの文章や画像のやりとりには使わない。

`AcceptAsync` は先に取られた・期限切れ・取り下げ・見えない出品をエラーにせず、`Outcome`（`Matched` / `Taken` / `Expired` / `Cancelled` / `NotFound`）で返す。`Trade` は `Matched` のときだけ入る（`HasTrade`）。同じ取引への再送は `Matched`。`GRushTradeOptions.To` に疑似 ID を入れると指名の出品になり、`ExpiresInSec` は 600〜604800（0 なら 3 日）。受付中の出品は 1 人 10 件まで。`ListAsync` は他人の公開の出品と自分宛ての指名の出品のうち、受付中のもの（新しい順）。`ReportAsync(tradeId)` は GameRush が確認を出し、承諾されたら `true`。通報すると出品者をブロックする。`GRush.IsTradeAvailable` が `false`（`protocolVersion` 7 未満）ではどれも `Unsupported`。

### 作者アイテム販売

```csharp
// 起動時と、PurchaseAsync が Purchased を返したときに Pending を読む。
ApplyPendingGrants();

async void ApplyPendingGrants()
{
    while (true)
    {
        var pending = await GRush.Shop.PendingAsync(); // 1 回に最大 100 件
        if (!pending.Ok || pending.Value.Length == 0) return;
        foreach (var grant in pending.Value)
        {
            if (save.AppliedGrants.Contains(grant.Id)) continue; // 反映済みの付与は二度反映しない
            save.AddItem(grant.Sku);
            save.AppliedGrants.Add(grant.Id);
        }
        save.Write(); // 反映して保存してから Ack する
        var acked = await GRush.Shop.AckAsync(System.Array.ConvertAll(pending.Value, grant => grant.Id));
        if (!acked.Ok || pending.Value.Length < 100) return; // 100 件あれば残りをもう一度読む
    }
}

var catalog = await GRush.Shop.ProductsAsync();
if (catalog.Ok && catalog.Value.Enabled)
{
    save.Write(); // 買う前に保存する
    var bought = await GRush.Shop.PurchaseAsync(catalog.Value.Products[0].Sku);
    // bought.Value.Status は Purchased・Pending・Cancelled・AlreadyOwned・Unknown（RawStatus に生の値）
    if (bought.Ok && bought.Value.Status == GRushShopPurchaseStatus.Purchased) ApplyPendingGrants();
}

// 多連（作者が多連を足した抽選だけ）。商品の MultiCount が回数、MultiPriceJpy が価格。
var multi = await GRush.Shop.PurchaseMultiAsync("box");
if (multi.Ok && multi.Value.Status == GRushShopPurchaseStatus.Purchased)
{
    ShowDraws(multi.Value.Draws); // GRushShopDraw の Sku・DrawnSku・Fallback。演出に使う
    ApplyPendingGrants(); // 引いた回数ぶんの付与が Pending に入る
}
```

作者が登録した商品をプレイヤーが買い、届いた付与をゲームがセーブへ反映する。商品名・価格（`PriceJpy`、円）・種類（`Type`）は作者が Studio か API キーで登録し、ゲームは `ProductsAsync` で読む。

商品の種類（`GRushShopItemType`）は 3 つ。種類を返さない古い GameRush の商品は `Permanent`。知らない値は `Unknown` で、`GRushShopProduct.RawType` に生の文字列が入る。

| `Type` | 買える回数 | `OwnedAsync` |
|---|---|---|
| `Permanent`（買い切り） | 同じプレイヤーは、返金されない限り 1 回だけ | 入る |
| `Consumable`（消費） | 同じプレイヤーが何度でも | 入らない |
| `Lottery`（抽選） | 同じプレイヤーが何度でも。買うたびに、同じゲームの買い切りか消費のアイテムを 1 つ確率で引いて渡す | 抽選そのものは入らない。当たった買い切りのアイテムは入る |

**消費のアイテムを、ゲーム内通貨（ほかのアイテムや機能と交換する対価）として使うことと、抽選（ガチャなど、偶然で中身が決まる仕組み）に使わせることはできない。** 販売に関する取り決めで禁じている。抽選の商品（`Lottery`）を作れるかも、販売に関する取り決めに従う。

抽選の商品は、中身と確率の `Odds`（`GRushShopLotteryOdds` の `Sku`・`Name`・`Percent`。`Percent` は小数第 2 位までで合計 100）と、持っている買い切りのアイテムが当たったときの扱いの `DuplicatePolicy` を持つ。`GRushShopDuplicatePolicy.Fallback` は代わりに `FallbackSku`（名前は `FallbackName`。消費のアイテム）を渡し、`Stack` は当たったアイテムをもう 1 つ渡して `OwnedAsync` の `Count` を増やす。抽選でない商品では `Odds` は空、`DuplicatePolicy` は `None`、`FallbackSku` は `null`。抽選を返すのは `protocolVersion` が `GRush.ShopLotteryProtocolVersion`（15）以上の GameRush だけ。

- 購入できるのは iOS のアプリ。Web の GameRush では `ProductsAsync`・`PendingAsync`・`AckAsync`・`OwnedAsync` が使え、アプリで買ったアイテムも同じアカウントなら受け取れる。Web で `PurchaseAsync` を呼ぶと、GameRush はアイテムを iPhone・iPad のアプリで買えることと App Store へのリンクを出し、`Cancelled` を返す（サインインしていないプレイヤーにも出す）。Android のアプリと LINE では `PurchaseAsync` が `Unsupported`、`ProductsAsync` は `Enabled` が `false` で `Products` は空で、`PendingAsync`・`AckAsync`・`OwnedAsync` も `Unsupported`。iOS のアプリでは App Store のアプリ内課金で買い、価格が `GRushShopPrice` のどれかの商品だけが `ProductsAsync` に出る
- **ゲームは `PurchaseAsync` を呼ぶ前にセーブしておく。** iOS のアプリでは `Purchased`（買い終え、付与が `PendingAsync` に入った。続けて `PendingAsync` を読む）か `Pending`（支払いの確認や保護者の承認の待ち。済むと `PendingAsync` に入る）が返る。作者のテスト購入も `Purchased`。ほかに `Cancelled`（やめた。Web で呼んだとき）と `AlreadyOwned`（同じ買い切りの商品をもう持っている。消費と抽選のアイテムでは返らない）が返る。`Purchased` のときは、渡したアイテムが `GRushShopPurchaseResult.Sku` に入る（GameRush が付与を知らせたとき。`protocolVersion` 15 以上）。抽選では、当たったアイテムが `DrawnSku` に入り、持っている買い切りが当たって代わりを渡したときは `Fallback` が `true` で `Sku` が代わりのアイテム。どれも届いたアイテムを見せる演出に使い、セーブへの反映は `PendingAsync` の付与で行う。知らない値は失敗にせず `Unknown` で返り、`GRushShopPurchaseResult.RawStatus` に生の文字列が入る。`GRushShopPurchaseStatus.Redirecting` は非推奨で、GameRush は返さない。`sku` が `^[a-z0-9][a-z0-9_.-]{0,63}$` でなければ送らずに `InvalidParams`。GameRush は決済の確認を最大 10 分待つ
- **多連（1 回の購入でまとめて引く買い方）は、作者が多連を足した抽選だけが持つ。** その抽選は `ProductsAsync` で `MultiCount`（1 回の購入で引く回数。2〜11）と `MultiPriceJpy`（多連の 1 回の購入の税込みの価格）を持ち（多連の無い商品ではどちらも 0）、`PurchaseMultiAsync(sku)` で買う。結果（`GRushShopPurchaseMultiResult`）の `Status` は `Purchased`・`Pending`・`Cancelled`（意味は `PurchaseAsync` と同じ。`AlreadyOwned` は返らない）。`Purchased` のときは、引いた結果が `Draws`（`GRushShopDraw` の配列。引いた順で、`Sku` は渡したアイテム、`DrawnSku` は当たったアイテム、`Fallback` は持っている買い切りが当たって代わりを渡したか）に入る（GameRush が全件を知らせたとき。ほかは空の配列）。入らないこともあるので、当たったアイテムを見せる演出に使い、セーブへの反映は `PendingAsync` の付与で行う。1 回の多連の購入は、引いた回数ぶんの付与を `PendingAsync` に入れる（付与の ID は 1 回ごとに別）。多連の無い抽選と、抽選でない商品に呼ぶと `Unavailable`。買える面と、sku の形・ゲストの扱いは `PurchaseAsync` と同じ。`protocolVersion` が `GRush.ShopMultiProtocolVersion`（20）以上の GameRush で使え（`GRush.IsShopMultiAvailable`）、それより古い GameRush では `Unsupported`
- 付与は `AckAsync` するまで `PendingAsync` に残る。`AckAsync` は「ゲームへ届けた」ことを表す。アイテムをセーブに反映して保存してから `AckAsync` する（渡せる id は 1〜100 件の付与 ID で、合わなければ送らずに `InvalidParams`）。起動時にも `PendingAsync` を読む
- 反映した付与の ID をセーブに持ち、同じ付与を二度反映しない。消費のアイテムは `OwnedAsync` で組み直せないので、買い切りのアイテムよりも大事。保存の前に Ack すると、保存に失敗したときに買ったアイテムが失われる
- `PendingAsync` は1回に最大 100 件。Ack したら、残りがあればもう一度読む
- `PendingReceived` は非推奨。GameRush はこの合図を送らず、購読しても呼ばれない（失敗にはならない）。届いたアイテムは、起動時と `PurchaseAsync` が `Purchased` を返したときに `PendingAsync` で読む
- `OwnedAsync` は Ack 済みを含む買い切りのアイテムを、アイテムごとに 1 件（`GRushShopGrant.Acked`・`Count`）返す。`Count` は持っている数で、抽選の `Stack` で同じアイテムがまた当たると増え、`Id`・`CreatedAt`・`Acked` はそのアイテムの最初の付与のもの。数を返さない古い GameRush では 1。返金された付与と、消費のアイテムの付与は入らない。機種を替えたときなど、セーブを組み直すときに読む
- ゲームの中での使用は改ざんを防げない。GameRush が保証するのは、払った人に付与が届くことまで
- 呼び出しの間隔には上限があり、超えると `RateLimited`。`GRush.IsShopAvailable` が `false`（`protocolVersion` 12 未満）ではどれも `Unsupported`

### 共有

```csharp
if (await GRush.Share.IsAvailableAsync())
{
    var shared = await GRush.Share.ShareScreenAsync("ステージ3をクリア");
}
```

GameRush の確認シートが出て、プレイヤーが送り先を押したときに共有が開く。返るのは `GRushShareStatus.Opened` / `Cancelled` だけ。`ShareScreenAsync` はゲームの canvas のスクショを送る（画面に DOM で重ねた文字は写らない）。自前の画像を送るなら `ShareAsync(text, texture.EncodeToPNG())`。共有は 5 秒に 1 回までなので、1 回のボタン操作で呼ぶのはどちらか一方にする。共有したことを条件に報酬を出さない。本文は 100 文字までで、URL と @メンションを含むと `InvalidParams`。古い GameRush（`protocolVersion` 3 未満）では `Unsupported`。

#### 起動パラメータを添える

```csharp
var launchParams = new Dictionary<string, string> { { "stage", "3" } };
var shared = await GRush.Share.ShareScreenAsync("ステージ3に挑戦", launchParams);
if (!shared.Ok && shared.Code == GRushErrorCode.Unsupported)
{
    shared = await GRush.Share.ShareScreenAsync("ステージ3に挑戦");
}
```

`ShareAsync(text, image, launchParams)` と `ShareScreenAsync(text, launchParams)` は、共有リンクに `?gp.stage=3` のように起動パラメータを載せる。リンクを開いた人のゲームでは `GRush.Launch` に渡る（下の「起動パラメータ」）。キーと値の制限は「起動パラメータ」と同じで、1つでも合わなければ共有を開かずに `InvalidParams`。`null` と空の辞書は渡さないときと同じ。古い GameRush（`GRush.ProtocolVersion` が `GRush.ShareLaunchProtocolVersion`（9）未満）では、共有を開かずに `Unsupported` を返すので、起動パラメータを外して呼び直せば共有できる。**リンクは誰にでも見え、そのまま転送される。** プレイヤーを識別できる値（招待コードなど）を入れない。受け取る側のゲームは値を信用せず、確かめてから使う。

### 表示言語

```csharp
GRush.Locale.Changed += locale => Debug.Log(locale.Locale);
var result = await GRush.Locale.GetAsync();
if (result.Ok)
{
    var tag = result.Value.Locale;
}
```

`GRushLocale` は `Locale`（BCP 47 のタグ。`ja` や `zh-Hans`）、`Source`（`user` / `system` / `device`。今後増えても動くように書く）、`Languages`（優先順）を持つ。`GRush.Locale.Current` は取得済みなら同期で読め、無ければ `null`。`Changed` は次の `Update` で配られるので、取得の途中の変更を取りこぼさないよう `GetAsync` より先に購読する。`GRush.IsLocaleAvailable` が `false`（`protocolVersion` 4 未満）では `GetAsync` が `Unsupported` を返す。`Source` は必ず入り、GameRush が渡さなければ `"device"`。`Languages` は null と空文字を除いた一覧で、空なら `[Locale]`。`GRush.UseBackend` でバックエンドを差し替えても、登録済みの `Changed` は新しいバックエンドの通知を受け続ける。

### 起動パラメータ

GameRush の URL に `gp.` を付けて載せたキーと値を読む。ゲームのページの URL が `/g/<コード>?gp.item=sword&gp.stage=3` なら `item` が `sword`、`stage` が `3`。シェアしたリンクから特定のアイテムやステージへ飛ばすのに使う。

```csharp
var result = await GRush.Launch.GetAsync();
if (result.Ok && result.Value.TryGet("item", out var item) && OwnsItem(item))
{
    OpenItem(item);
}
```

**値を信用しない。** リンクは誰でも作れる。アイテムが存在するか・プレイヤーが持っているか・ステージが解放済みかをゲームの側で確かめ、確かめられなければ無視する。

`GRushLaunch` は `Params`（`IReadOnlyDictionary<string, string>`）と `TryGet(key, out value)` と、招待から開いたときの部屋 `Invite`（上の「フレンドを部屋へ招く」。ほかは `null`）を持つ。キーは英数字と `_-` で 32 文字まで（`__proto__` は使えない）、値は英数字と `._~:,-` で 128 文字まで（空も可）、8 個まで。形の合わない項目と、2回書かれたキーは GameRush が落とし、8 個を超えたら全部落とす。渡るのは、プレイヤーが最初に開いたスライドのゲームだけで、別のゲームへスワイプして戻ったときは `Params` が空。フィードではページを読み直すと空になるが、単体表示や埋め込みでは読み直すと同じ値がまた渡ることがあるので、何度渡っても困らないように書く。`GetAsync` は GameRush から届くまで待ち、`GRush.Launch.Current` は届く前なら `null`。`GRush.IsLaunchAvailable` が `false`（`protocolVersion` 8 未満）と GameRush の外では `GetAsync` が `Unsupported`、`Current` が `null`。GameRush のアプリ側が古くて答えられないときは、`Unsupported` ではなく空の `Params` が返る。

### アナリティクス

```csharp
using System.Collections.Generic;
using GRushSdk;

GRush.Analytics.LogOnboardingStep(1, "tutorial_start");
GRush.Analytics.LogFunnelStep("shop", "visit-1", 2, "item_selected");
GRush.Analytics.LogCustomEvent(
    "boss_defeated",
    1,
    new Dictionary<string, string> { { "stage", "3" } }
);
GRush.Analytics.LogEconomyEvent(
    GRushEconomyFlowType.Sink,
    "coin",
    50,
    120,
    GRushEconomyTransactionType.Shop,
    itemSku: "sword"
);
```

作者のアナリティクスへ、オンボーディングとファネルのステップ・カスタムイベント・通貨の入手と消費を送る。

- **ほかの API と違い、どれも同期で `bool` を返し、例外を投げない。** `await` せずにどこからでも呼べる。`true` は GameRush へ渡したことで、保存されたことではない
- 形が不正なとき（下の制限）は `false`。古い GameRush（`protocolVersion` 6 未満。`GRush.IsAnalyticsAvailable` が `false`）と GameRush の外では `false`。`GRush.Analytics.IsAvailable` は GameRush の中で送れるかを返す
- `step` は 1〜100。`value` は省略で 1、絶対値 1e9 まで。`amount` は正の値で 1e12 まで、`endingBalance`（その後の残高）は絶対値 1e15 まで
- `transactionType` の標準の値は `GRushEconomyTransactionType` の定数で、ほかの文字列も受ける
- イベント名・ファネル名・`funnelSessionId` は英数字と `._:-` で 64 文字まで、通貨と `transactionType` は 32 文字まで
- `stepName`・`itemSku`・`fields` の値は1行のテキストに直してから受ける。改行・制御文字・双方向の上書きと isolate は空白に直し、前後の空白を落としてから 40 文字（コードポイント）まで数える。直した結果が空（空白や見えない文字だけ）の `stepName` と `itemSku` は省略と同じに扱い、`fields` の値は拒む。`fields` は3つまで、キーは英数字と `_` で 32 文字まで
- オンボーディングとファネルの同じステップは、1セッションで最初の1回だけが残る。セッションはページを読み直しても続く。同じファネルを何度も通るなら、通るたびに別の `funnelSessionId` を渡す
- 名前・値・`fields` に、プレイヤーを識別できる情報を入れない
- GameRush の中でも、ゲームが前面に出るまでの分は溜めてから送る。溜められるのは 30 件までで、超えた分は `false`
- `true` を返しても、次の分は保存されない
  - 前面に出た後に GameRush 本体が掛ける上限を超えた分。本体は 500ms に1件、まとめて最大 30 件まで受け、送る前の列は合計 200 件まで
  - セッションあたりの保存の上限を超えた分。オンボーディングを含むファネルのステップ 200 件・カスタムイベント 500 件・エコノミー 500 件
  - 送れなかった分（送り直さない）

## エディタでの動作確認

WebGL 以外（エディタ・スタンドアロン）では自動的に `GRushMockBackend` が使われる。`GRushMock` で挙動を切り替える。

```csharp
GRushMock.SignedIn = true;
GRushMock.DisplayName = "Editor Player";
GRushMock.GrantProfileConsent = false;
GRushMock.IsCreator = false;
GRushMock.UnreliableDropRate = 0.1;
GRushMock.ShareStatus = GRushShareStatus.Cancelled;

var opponent = GRushMock.AddPeer("Sparring Partner");
opponent.Received += message => opponent.Send(reply, GRushChannel.Unreliable, GRushRoom.Everyone);
```

`GRushMock.AddPeer` で作った相手は同じプロセス内の2人目の peer として部屋に入り、送受信が実際に往復する。部屋が定員で埋まっていれば `null` を返す。定員は、ゲームが入る前は 8、入った後はその部屋の定員なので、9 人以上の部屋を試すときは先に `JoinAsync` で入ってから `AddPeer` する。

モックの `GRush.Net.JoinAsync` は GameRush と同じく、`mode`（英数字と `._:-` の1〜32文字）か `roomCode`（英数字の4〜12文字）の形が違うか、`maxPeers` が 0（未指定）でも 1〜100 でもないか、`Mesh` で 17 以上か、`targetRoomSize` が 0（未指定）でも 1〜定員でもなければ `InvalidParams` で失敗する。部屋が埋まっていれば `Unavailable` で失敗する。

モックの部屋は1つなので、`roomCode` を渡さない `JoinAsync` は次のように働く。今の部屋が `roomCode` を渡した `JoinAsync` で作った部屋のとき（GameRush の自動の振り分けは、部屋コードで作った部屋を空きがあっても選ばない）と、今の部屋の人数が `targetRoomSize`（定員のほうが小さければ定員）以上のときは、`GRushMock.AddPeer` で作った相手を外して `MOCKROOM2`、`MOCKROOM3` … の新しい部屋で始める。それ以外は今の部屋へ入る。定員と形が同じなら、違う `roomCode` の `JoinAsync` も今の部屋へ入り、`GRushMock.AddPeer` の相手も残る（GameRush では、違う部屋コードの部屋は相手の居ない別の部屋）。今の部屋と違う `roomCode` で入った部屋は、`roomCode` で作った部屋として扱う。外された相手の `Send` はどこへも届かない。部屋数の上限は無いので、GameRush で新しい部屋を作れないときの振り分けは再現しない。

モックの部屋の定員と形は、ゲームが部屋に入ったときの `JoinAsync` で決まり、部屋が無人になるまで変わらない（`AddPeer` の相手だけが残っている部屋も無人ではない）。今の部屋と違う定員か形の `JoinAsync` は、`roomCode` が今の部屋の部屋コードなら `InvalidParams` で失敗し、ほかの部屋コードか `roomCode` を渡していなければ `AddPeer` で作った相手を外して新しい部屋で始める。`Hub` の部屋のホストは index の最も小さい peer で、ホスト以外の送信は GameRush と同じく宛先を確かめ、全員宛てはホストにだけ届く。ゲームが許されない宛先へ送ると `Error`（`Code` は `"targetNotAllowed"`）が届き、`AddPeer` の相手の `Send` は `InvalidParams` を返す。`HostSelection`・`PreferFriends`・入力の束ね・送信の上限・ホストの交代は再現しない。

`GRushMock.RaiseRoomError(code, message)` は、自分がいる部屋に `GRushRoom.Error` を届ける（次のフレーム以降に届き、部屋は閉じない）。部屋にいなければ `false` を返す。

表示言語のモックは `GRushMock.SetLocale("en")`（`Source` は `user`）で切り替わり、`Changed` が飛ぶ。値が変わらない `SetLocale` では飛ばない。`SetLocale(locale, source, languages)` の `languages` の null と空文字は捨て、残りが無ければ端末の言語から決める。未設定なら `Application.systemLanguage` から写した値を `Source = "device"` で返す。

起動パラメータのモックは `GRushMock.LaunchParams`（既定は空。例 `GRushMock.LaunchParams["item"] = "sword";`）をそのまま返す。GameRush の制限では確かめない。`GRushMock.Reset()` で空になる。

招待のモックはシートを出さず、偽のフレンドへ送ったことにする。`GRush.Net.InviteAsync` は、部屋に居なければ `Unavailable`、`GRushMock.SignedIn = false` なら `SignInRequired` を返し、ほかは `GRushMock.InviteCount`（既定 1）人へ送ったことにして `Sent` を返す。人数は部屋の空いた席の数と 30 の小さいほうまでに絞り、0 になれば `Cancelled`。`GRushMock.InviteStatus = GRushInviteStatus.Cancelled` で送らずに閉じたことにする。招待から開いたときを試すには、`GRushMock.LaunchInviteMode` と `GRushMock.LaunchInviteRoomCode` の両方を入れる。`GRushLaunch.Invite` に載り、形が join の規則に合わなければ `null` になる。どれも `GRushMock.Reset()` で既定に戻る。モックは招待の join を再現しない。`LaunchInviteMode`・`LaunchInviteRoomCode` の部屋へ join すると、GameRush と違い、招いた人の居ない新しい部屋になる。

部屋の相手のプロフィールのモックはシートを出さない。`GRush.Net.OpenPeerProfileAsync` は、空の疑似 ID なら `InvalidParams`、`GRushMock.SignedIn = false` なら `SignInRequired`、ゲームと同じ部屋に居たことの無い相手（`GRushMock.AddPeer` の相手のうち、ゲームが部屋に居る間に居なかった相手）と自分なら `Unavailable` を返し、ほかは `Closed` を返す。モックは同じ部屋に居た相手を `GRushMock.Reset()` まで覚え、GameRush のような時間（30 分と 60 分）と 32 人の区切りを持たない。モックの相手の疑似 ID（`mock-peer-…`）は GameRush の疑似 ID の形ではないので、GameRush ではそのまま通らない。

```csharp
GRushMock.LaunchInviteMode = "duel";
GRushMock.LaunchInviteRoomCode = "ABCD23"; // GRush.Launch.Current.Invite に載る
GRushMock.InviteCount = 2;                  // InviteAsync が Sent・Count 2 を返す
```

共有のモックは確認シートを出さず、`GRushMock.ShareStatus`（既定 `Opened`）を返す。`GRushMock.ShareAvailable = false` で共有できない環境を試せる。起動パラメータは GameRush と同じ制限で確かめ、合わなければ `InvalidParams`。本文と画像の検査はしない。

アナリティクスのモックは、GameRush と同じ検査をして、通ったイベントを1件ずつ Console に出し、直近の 200 件を `GRushMock.AnalyticsEvents`（GameRush へ渡すのと同じ形の JSON の配列）で返す（`GRushMock.Reset()` で空になる）。弾いたイベントは、GameRush と同じく理由ごとに1回だけ警告する（`GRushMock.Reset()` でまた出る）。どこへも送らない。前面に出るまでの 30 件の溜め・本体の上限・同じステップを最初の1回だけ残す扱い・セッションあたりの上限は再現しないので、モックでは `true` の分がすべて記録に残る。モックが名乗る `protocolVersion` は 13。

相手探し・受信箱・交換所のモックは、`GRushMock.Rivals` の 3 人の相手を持つ。相手はそれぞれ rating 付きの公開プレイヤー状態を持ち、届いたメッセージを同じ kind と payload で送り返す。はじめと `GRushMock.Reset()` の後は、最初の相手からのメッセージ1通と、相手の受付中の出品を2件持つ。payload・offer・want・give の形、`operationId` での冪等、受付中の出品の上限、受諾の `Outcome`、`Pending` と Ack は GameRush と同じ規則で動く。通報を承諾すると（`GRushMock.ConfirmInboxReport` / `ConfirmTradeReport`、既定 `true`）相手をブロックし、その相手のメッセージと出品は見えなくなる。プレイヤー状態の通報は伏せていない状態にだけ届き、確認の答えを `GRushMock.ConfirmPlayerStateReport`（既定 `true`）で決める。

```csharp
GRushMockInbox.Receive(GRushMock.Rivals[0], "battleResult", "{\"stage\":3,\"win\":false}");
var listingId = GRushMockTrades.OfferToSelf(GRushMock.Rivals[1], "{\"item\":\"bow\"}", "{\"item\":\"gem\"}");
GRushMockTrades.Accept(myTradeId, "{\"item\":\"gem\"}"); // 相手が受けて、自分の Pending に ReceiveGive が載る
GRushMockTrades.Expire(listingId);
GRushMockPlayerStates.Define("custom-rival", "{\"level\":3}", false, 1300);
GRushMockPlayerStates.Preview(GRushMock.Rivals[0], "{\"level\":3}"); // 確認用の表示の写しを渡す
```

作者アイテム販売のモックは、`GRushMockShop.Define(sku, name, price, type)` で置いた商品を `ProductsAsync` で返す。`price` は `GRushShopPrice`（`Yen100`・`Yen120`・`Yen300`・`Yen500`・`Yen1000`・`Yen2000`・`Yen3000`・`Yen5000`）で、GameRush で作者が付けられる価格だけを選べる。int で価格を渡す版は非推奨で、この価格のどれでもなければ置かずに `false` を返す。`type` は `GRushShopItemType.Permanent` か `Consumable` で、省くと `Permanent`（抽選は `DefineLottery` で置く。下記）。`PurchaseAsync` は iOS のアプリと同じく、すぐに付与を `Pending` に積んで `Purchased` と渡した `Sku` を返す。置いていない sku は `InvalidParams`、`GRushMock.SignedIn = false` では `SignInRequired`、付与済み（Ack 済みを含む）の買い切りの sku は `AlreadyOwned`。消費の sku は何度でも買え、そのたびに付与を積み、`OwnedAsync` には入らない。`GRushMock.ShopPurchaseStatus`（既定 `Purchased`）を `Cancelled`・`AlreadyOwned`・`Pending`・`Unknown` にすると、付与を積まずにその結果を返す。非推奨の `Redirecting` にすると、付与を積んで `Redirecting` を返し、次の `Update` で `PendingReceived` を呼ぶ（GameRush はどちらもしない）。`PendingAsync` は GameRush と同じく1回に 100 件まで返す。`GRushMock.ShopEnabled = false` で Android のアプリと LINE と同じ（`Enabled` が `false` の空、`PurchaseAsync` は `Unsupported`）になる。`GRushMockShop.Grant(sku)` は購入を経ずに付与を積み、`PendingReceived` は呼ばない（抽選の sku では、購入と同じく引いた当たりを積む）。sku と Ack の id は GameRush と同じ形で確かめる。呼び出しの間隔の上限は再現しない。`GRushMock.Reset()` で付与は消え、置いた商品は残る（`GRushMockShop.Clear()` で消す）。

抽選は `GRushMockShop.DefineLottery(sku, name, price, odds, policy, fallbackSku)` で置く。GameRush の Studio で登録するときと同じく、中身と確率を `GRushMockShopOdds(sku, weightBp)` の配列（`weightBp` はベーシスポイントで 1 = 0.01%、合計 10000、2〜30 件の別々の sku）で、かぶりの扱いを `GRushShopDuplicatePolicy.Fallback` か `Stack` で、`Fallback` のときの代わりを `fallbackSku` で渡す（`Stack` では省く）。形が合わなければ置かずに `false`。中身は `Define` で置いた買い切りか消費の商品、`fallbackSku` は消費の商品で、そうでない抽選は `ProductsAsync` に出ず、買えない。`ProductsAsync` は GameRush と同じく `Odds` を名前と `Percent` で返す。`PurchaseAsync` は確率どおりに 1 つを引いて付与し、`Purchased` では `Sku`・`DrawnSku`・`Fallback` を返す。`GRushMock.ShopLotteryDraw` に中身の sku を入れると、確率によらずそれを当てる（かぶりの扱いを試すとき。`null` で確率どおり）。

多連は、置いた抽選に `GRushMockShop.DefineLotteryMulti(sku, count, price)` で足す。`count` は 2〜11、`price` は多連の 1 回の購入の価格（`GRushShopPrice`）で、単発の価格 × `count` を超えない。その sku の抽選が置かれていないか、回数か価格が合わなければ足さずに `false`。抽選を `DefineLottery` で置き直すと多連は外れる。`ProductsAsync` はその抽選を `MultiCount`・`MultiPriceJpy` つきで返し、`PurchaseMultiAsync` は `count` 回を確率どおりに引いて、1 回ごとに付与を `Pending` に積み、`Draws` を返す。1 回引くたびに付与するので、同じ多連の中で同じ買い切りが 2 度当たると、2 度目はかぶりの扱いになる。`GRushMock.ShopLotteryDraws`（sku の配列）を置くと、1 回目・2 回目…に当てるアイテムを順に決められる（単発の購入は先頭を使い、配列に無い回は `ShopLotteryDraw` に従う）。多連の無い抽選と抽選でない商品は `Unavailable`。`GRushMock.ShopPurchaseStatus` の `Cancelled`・`Pending`・`Unknown` は `PurchaseMultiAsync` にも効く（`AlreadyOwned` と `Redirecting` は効かず、`Purchased` を返す）。

```csharp
GRushMockShop.Define("stage.extra", "追加ステージ", GRushShopPrice.Yen300); // 買い切り
GRushMockShop.Define("potion.heal", "回復薬", GRushShopPrice.Yen120, GRushShopItemType.Consumable);
GRushMockShop.DefineLottery(
    "box",
    "ふくびき",
    GRushShopPrice.Yen120,
    new[] { new GRushMockShopOdds("stage.extra", 1000), new GRushMockShopOdds("potion.heal", 9000) }, // 10% と 90%
    GRushShopDuplicatePolicy.Fallback,
    "potion.heal"
);
GRushMockShop.Grant("potion.heal"); // 購入を経ずに付与を積む

GRushMock.ShopPurchaseStatus = GRushShopPurchaseStatus.Purchased;
GRushMock.ShopLotteryDraw = "stage.extra";
await GRush.Shop.PurchaseAsync("box"); // Sku・DrawnSku は "stage.extra"、Fallback は false
await GRush.Shop.PurchaseAsync("box"); // 持っているので Sku は "potion.heal"、DrawnSku は "stage.extra"、Fallback は true

GRushMockShop.DefineLotteryMulti("box", 10, GRushShopPrice.Yen1000); // 10 連を 1000 円で
GRushMock.ShopLotteryDraw = null;
GRushMock.ShopLotteryDraws = new[] { "potion.heal", "stage.extra" }; // 1 回目と 2 回目。残りは確率どおり
var multi = await GRush.Shop.PurchaseMultiAsync("box"); // 10 回引いて、付与を 10 件 Pending に積む
// multi.Value.Draws[1] は Sku が "potion.heal"、DrawnSku が "stage.extra"、Fallback が true
```

実績のモックは、`GRushMock.Achievements`（既定は空）に置いた `GRushMockAchievement` を、Studio で定めた実績に見立てる。`Key` のほかは省け、`Title` は省くと `Key`、`Icon` は `trophy`。`Key` の形が合わないものと、前のものと同じ `Key` のものは外す。`ListAsync` は置いた順に返し、`UnlockAsync` は GameRush と同じ順で、形の合わない key を `InvalidParams`、`GRushMock.SignedIn = false` を `SignInRequired`、置いていない key を `AchievementNotFound` で断る。初めての解除だけ `NewlyUnlocked` が `true` で、解除した時刻は `GRushMock.AchievementUnlocks`（key → UNIX 時刻のミリ秒）に持つ。`GRushMock.SignedIn = false` の `ListAsync` は、どれも `Unlocked` が `false`。解除していない隠し実績は `Title` と `Description` が `null`。トーストは出さず、呼び出しの間隔の上限と、プレイ中でない間の `Unavailable` は再現しない。`GRushMock.Reset()` で、置いた実績も解除も消える。

```csharp
GRushMock.Achievements.Add(new GRushMockAchievement { Key = "first_clear", Title = "はじめてのクリア", Icon = "flag" });
GRushMock.Achievements.Add(new GRushMockAchievement { Key = "secret_room", Title = "隠し部屋", Hidden = true });
await GRush.Achievements.UnlockAsync("first_clear"); // NewlyUnlocked は true
await GRush.Achievements.UnlockAsync("first_clear"); // 解除済みなので NewlyUnlocked は false
await GRush.Achievements.ListAsync();                // secret_room は解除するまで Title と Description が null
```

確認用の表示のモックは `GRushMockPlayerStates.Preview(pseudoId, payloadJson)` で写しを1つ渡し、次の `Update` で `PreviewReceived` が呼ばれる。`Preview(pseudoId, payloadJson, revision, rating)` で revision と rating を決められる（既定は revision 1、rating は無し。`null` なら rating は無し）。updatedAt は呼んだ時刻（UTC）。購読が無いうちに渡した写しは、次に購読したときに1回だけ届く。疑似 ID が空・payload が JSON オブジェクトでない・revision が負・rating が NaN か無限大のときは何もしない。`GRushMockPlayerStates.Reset()` で、まだ届いていない写しを捨てる。

**`UnreliableDropRate` は既定 0 だが、出荷前に必ず 0 より大きくして試すこと。** WebSocket 中継では `unreliable` も落ちずに届くため、パケットが落ちる前提で書けているかを確認できる場所はエディタのモックだけになる。

### grush.json をモックで使う

ランキングの定義は、プロジェクトの直下（`Assets/` の隣）の `grush.json` に書ける。書式は [SDK ガイドのランキング](https://gamerush.jp/sdk#leaderboards)。

- エディタのモックは、最初のランキングの呼び出しの前にこのファイルを読み、その枠を宣言する。ファイルが無ければ何もしない。書式の誤りはアップロードと同じ文言で Console に警告し、その中身は使わない
- WebGL でビルドすると、このファイルがビルドの最上位（`Build/` の隣）へ写る。ファイルが無いのに出力先に `grush.json` が残っていれば、消さずに警告を出す（残ったままアップロードすると、その中身で定義を書き換える）。GameRush はアップロードされたビルドの最上位の `grush.json` だけを読むので、`Assets/` や `StreamingAssets/` に置いても定義にならない
- ファイルを自動で読むときは、`GRushMockLeaderboards.Define` で同じ key を宣言してあればそちらを使う。`GRushMockLeaderboards.LoadManifest(json)` に渡した定義は、`Define` の宣言を置き換える。`LoadManifest` を呼ぶと、ファイルは自動では読まない。`LoadManifest` は誤りを `InvalidParams` で返す
- `enabled: false` の枠は一覧に出ず、投稿と取得は宣言していない key と同じく `InvalidParams` になる。grush.json で `minValue` / `maxValue` を書かなかった枠は、GameRush と同じく投稿を受けない
- `period` が `daily` / `weekly` / `monthly` の枠は、GameRush と同じ期間キー（UTC）を返し、期間が変わると空からやり直す
- `GRushMockLeaderboards.Reset()` の後は、次のランキングの呼び出しでファイルを読み直す

## 推奨設定でビルド

メニューの `GameRush/GameRush ウィンドウ` を開くと、先頭に「推奨設定でビルド」が出る。ログインしなくても使える。WebGL の設定ごとに、いまの値・推奨値・合っているか（✓ / ✗）を一覧にする。

- **推奨設定を適用**: ✗ の項目だけを推奨値へ変える。変えた設定は元に戻さない（`GameRush/推奨設定を適用` からも同じ）。
- **推奨設定でビルド**: 設定を適用してから、Build Settings で有効なシーンを WebGL でビルドする（`GameRush/推奨設定でビルド` からも同じ）。出力先は既定で `<プロジェクト>/Build/GameRush`。**出力先のフォルダはビルドのたびに消して作り直す**ので、プロジェクトのフォルダそのものや `Assets/` `Packages/` `ProjectSettings/` `Library/` の中は選べない。既にあるフォルダは、中身が `Build/` `TemplateData/` `StreamingAssets/` `index.html` `ServiceWorker.js` `manifest.webmanifest` `grush.json` だけか空のときに限って消す。
- プロジェクトの直下に `grush.json` があれば、WebGL のビルドのたびに出力先の最上位へ写す（このウィンドウ以外からの WebGL ビルドでも写す）。
- ビルドが通ると、その出力先が「ビルドをアップロード」に入った状態になる。ログインしていればそのまま上げられる。
- 合計サイズの目安は 15 MB 以下。30 MB 以上は読み込みが遅く、スマホで落ちることもあるので危険。100 MB を超えるとアップロードできない。

主な推奨値は Brotli 圧縮・Decompression Fallback オフ・Threads Support オフ（GameRush の配信は COOP/COEP を付けない）・Data Caching オフ（GameRush が自前で先読みする）・WebGL 2 のみ・Development Build オフ。

CI などからはコマンドラインで同じことができる。

```text
Unity -batchmode -quit -projectPath <プロジェクト> -buildTarget WebGL -executeMethod GRushSdk.Editor.GRushBuild.BuildRecommended -grushOutput Build/GameRush
```

`-grushOutput` の相対パスはプロジェクトのフォルダから数える。ログの行は `[grush-build] ` で始まり、変えた設定は `set <項目>: <前> -> <後>` の形で出る。

| 終了コード | 意味 |
|---|---|
| 0 | ビルドでき、GameRush へ上げられる出力になった |
| 1 | ビルドに失敗した |
| 2 | 引数が無い・出力先が危ない・GameRush のビルド以外のファイルがある出力先・WebGL モジュールが無い・有効なシーンが無い |
| 3 | 想定外の例外 |
| 4 | ビルドはできたが、GameRush のアップロード規則に合わない出力になった |

## AI エージェント向けの文書

`Documentation~/agents/` に、AI エージェント（Claude Code・Codex など）が読むための GameRush の文書を同梱している。中身は [開発者向けページ](https://gamerush.jp/developers) と同じで、守ることと文書の地図を `AGENTS.md` にまとめてある。

メニューの `GameRush/AI エージェント向けの文書を入れる` を実行すると、プロジェクトのフォルダ（`Assets/` の親）に入れる。

- `.gamerush/` へ文書を写す。`.gamerush/AGENTS.md` には SDK の版が入る。前の版の `.gamerush/docs/` は消して入れ直す
- プロジェクトの `AGENTS.md`（無ければ作る）と、あれば `CLAUDE.md` に、`.gamerush/AGENTS.md` を指す段を `<!-- gamerush-agents:begin -->` と `<!-- gamerush-agents:end -->` で囲んで足す。もう一度実行すると、その段だけを書き換える
- SDK を上げたら、もう一度実行する

## サンプル

Package Manager の Samples から取り込む。どちらもシーンを含まないので、空のシーンに GameObject を1つ作ってスクリプトを付ける。

| サンプル | 内容 |
|---|---|
| Score Attack | 疑似IDの取得と表示名の同意要求 |
| Duel | 2人対戦。エディタではモックの対戦相手が動く |
