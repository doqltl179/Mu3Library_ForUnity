# 変更履歴 (Changelog)

<div align="center">

[![English](https://img.shields.io/badge/EN-English-2D7FF9?style=flat-square)](../../CHANGELOG.md) [![Korean](https://img.shields.io/badge/KO-한국어-00A86B?style=flat-square)](CHANGELOG.ko.md) [![Japanese](https://img.shields.io/badge/JA-日本語-EA4AAA?style=flat-square)](CHANGELOG.ja.md)

</div>

Mu3Library For Unityのすべての注目すべき変更はこのファイルに記録されます。

このフォーマットは[Keep a Changelog](https://keepachangelog.com/en/1.0.0/)に基づいており、
このプロジェクトは[Semantic Versioning](https://semver.org/spec/v2.0.0.html)に準拠しています。

この changelog はパッケージリリース変更のみを追跡します。リポジトリ開発 workflow と tooling の変更は [`docs/repository/CHANGELOG.md`](../../docs/repository/CHANGELOG.md) で管理します。

## [Unreleased]

## [base/0.34.0] - 2026-12-25

### 追加
- Scene Loader: `ISceneLoader.ReloadSingleScene()` と `ReloadSingleSceneAsync()` は、レベルをやり直すときなどに、現在のシーンをもう一度ロードします（#642）。現在のシーンの名前で呼んだ `LoadSingleScene` は、これまでどおり何もロードせず、イベントも発生させないため、`OnSingleSceneLoaded` を待つローディング画面は開いたままになります。ドキュメントにもそう記載しました。再びロードするときは、ロードしたときと同じ方法、つまり名前か Addressables キーでシーンをロードし、single シーンのロードのイベントを発生させます。拒否された場合は、新しい `SceneCommandType.ReloadSingle` を通知します。`ISceneLoader` を自前で実装しているクラスもそのままコンパイルできます。これらのメソッドは、定義するまでは `NotSupportedException` をスローします。

### 修正
- README の 4 つのサンプルが、よくある流れの中で正しく動くようになりました（#640）。WebRequest のサンプルは匿名型を送信していましたが、`JsonUtility` はこれを `{}` と書き出します。現在は `[Serializable]` クラスを送信します。ボイスのサンプルは、各プレイヤーの `VoicePlayer` を次のゲームまで持ち続けていたため、そのゲームの新しいキャラクターでは音が出ませんでした。現在は、キャラクターがなくなると新しく作り、ゲームやセッションが終わるとすべて片付け、話者のキャラクターがない間に届いたボイスは読み飛ばします。状態同期のサンプルは、ゲームの開始時に前のゲームの状態を片付けるようになりました。次のゲームで自分の枠に戻ったプレイヤーは、`OnGameStarted` を受け取っても `OnReturnedToLobby` は受け取らないため、同じ ID の登録に失敗していました。デバッグコンソールのサンプルは、コンソールと一緒にビューを破棄するようになりました。ビューはシーンをロードしても残り、破棄されたオブジェクトのコマンドを実行していました。これらのサンプルをコピーして使っているゲームにも、同じ変更が必要です。コードは変わっていません。
- エディター: `Mu3Library/Update Package` メニューが、README の手順どおりにリリースタグでインストールしたパッケージを更新するようになりました（#639）。以前は同じタグをもう一度インストールして更新の完了をログに出していたため、最新ではないプロジェクトが最新のように見えていました。現在は Git で最新のリリースタグを探し、パッケージがすでにそのバージョンであれば、そのことを知らせます。パッケージごとにメニュー項目があります。以前は Base、URP、Watermelon Game だけでした。`All` はすべてのパッケージを一度に更新します。以前は、ブランチでインストールしたパッケージがあると、最初のいくつかがエディターをリロードさせた後、メッセージなしに止まっていました。このメニューは Base に含まれるため、Base 0.33.0 以前のプロジェクトは、README の URL を使って一度だけ手動でこのリリースに更新する必要があります。

## [urp/0.6.0] - 2026-12-25

### 変更
- パッケージが Base に依存しなくなりました（#646）。`package.json` に `com.github.doqltl179.mu3library.base` の記載はなくなり、`Mu3Library.URP` アセンブリも、パッケージのどのコードも使っていなかった `Mu3Library` を参照しなくなりました。スクリーンエフェクトやカメラスタックのヘルパーだけが必要なプロジェクトは、URP パッケージだけをインストールします。Base をインストールしたプロジェクトには、Base がそのまま残ります。プロジェクト自身の `Packages/manifest.json` に記載されているためです。ほかに使うものがなければ Base を削除でき、その場合は `Mu3Library/Update Package` メニューも一緒になくなります。このパッケージを使うコードを変更する必要はありません。

### 修正
- `AfterRenderingPostProcessing` で描画するパッケージのスクリーンエフェクトが、スタックのすべてのカメラで表示されるようになりました（#635）。ベースカメラなど、スタックの最後ではないカメラでは、エフェクトが描画された後、メッセージもなく失われていました。現在は、そのようなカメラで画像のコピーが 1 回増えます。`AfterRendering` では、単独のカメラとスタックの最後のカメラがすでに画像を画面に出しているため、エフェクトは何も描画しません。使うべきイベントの名前を示す警告を、一度だけログに出すようになりました。ポストプロセスの後に `cameraColor` を差し替える独自のパスも、スタックでは同じように画像を失います。`ScreenPassBase` を継承し、新しい `BlitCameraColor(...)` で描画してください。`IScreenEffect` のドキュメントコメントは、実際にあるメソッドの名前を挙げ、`AfterRendering` を使わないよう勧めています。README は、エフェクトを表示するにはカメラで Post Processing を有効にする必要があることを説明しています。

## [game/watermelon/0.8.3] - 2026-12-25

### 修正
- ボードの画像が、壁とタッチ領域からずれなくなりました（#633）。`BoardArea.Pivot` が中央以外の場合、壁だけが動き、画像は中央に残っていました。`BoardArea.Fit(...)` は画像もピボットに合わせて置くようになりました。画面を回転したりサイズを変えたりした後、`Prepare()` と、再び有効になった `BoardArea` は、壁とタッチ領域だけを新しい画面に合わせて配置し、画像は `Fit()` か `SetBoardConfig` が呼ばれるまで以前のサイズのままでした。現在はどちらも画像を合わせ、手で配置して一度も合わせていない画像も合わせます。ピボットが既定値で画面が変わらなければ、合わせてあるボードはこれまでと変わりません。

## [notifications/0.1.1] - 2026-12-25

### 修正
- `GetLastRespondedNotification` と `GetLastRespondedNotificationAsync` が、起動直後の最初の数フレームに呼び出しても応答するようになりました（#620）。iOS と、ビルドターゲットが Android 以外のエディターのプレイモードでは、コールバックが実行されず、await も終わりませんでした。そのため、通知から開かれたかどうかを起動時に確認するゲームは、いつまでも待ち続けていました。そのようなビルドターゲットのエディターでは、`RequestPermission` と `RequestPermissionAsync` も応答しませんでした。現在は、Android ターゲットの場合と同じく、すぐに `Denied` で応答します。

## [localization/0.1.2] - 2026-12-25

### 修正
- パッケージの README とドキュメントコメントは、初期化が失敗した場合も、`OnInitialized` と `Initialize` のコールバックが呼ばれ、await した `InitializeAsync` が完了することを説明するようになりました（#641）。README は、パッケージが初期化されるとコールバックが実行されると説明していたため、コールバックで文字列を読むコードが失敗を見落とすことがありました。コールバックで `IsInitialized` を確認するか、`InitializeWithResult` を呼び出してください。コードは変わっていません。

## [addressables/0.3.1] - 2026-12-25

### 修正
- パッケージの README とドキュメントコメントは、初期化が失敗した場合も、`OnInitialized` と `Initialize` のコールバックが呼ばれ、await した `InitializeAsync` が完了することを説明するようになりました（#641）。README は、パッケージが初期化されるとコールバックが実行されると説明していたため、コールバックでアセットをロードするコードが失敗を見落とすことがありました。コールバックで `IsInitialized` を確認するか、`InitializeWithResult` を呼び出してください。コードは変わっていません。

## [base/0.33.0] - 2026-12-24

### 追加
- Audio: `IAudioManager.StopBgmPlaylist(clips)` は、同じ配列で開始したプレイリストが再生されている間だけ BGM を停止します（#632）。マネージャーを共有するシステムは、その後にほかのシステムが流した音楽を止めずに、自分のプレイリストだけを停止できます。`StopBgmPlaylist()` はその音楽も停止します。`IAudioManager` を自前で実装しているクラスもそのままコンパイルできます。このメソッドを定義するまでは、`StopBgmPlaylist()` と同じく、再生中のものを何でも停止します。

### 修正
- Audio: フェードアウトした BGM と、一時停止中に終了させた音が、ゲームの一時停止を解除したときに復活しなくなりました（#625）。`UnPause` と `UnPauseBgm` は、`FadeOutBgm` がフェードアウトした BGM を音量 0 のまま再開し、その後に同じクリップで呼んだ `PlayBgm` は再生中とみなして無音のままにしていました。現在はどちらもその BGM を一時停止のままにし、`PlayBgm` は最大音量で開始し、`FadeInBgm` は続きから再開します。プレイリストの 2 つのトラックの間で呼んだ `FadeOutBgm` や、フェード中にトラックが終わった `FadeOutBgm` は、`FadeInBgm` を呼ぶまで次のトラックを待たせるようになりました。これまでは、それでも次のトラックが最大音量で始まっていました。2 つのトラックの間で呼んだ `FadeInBgm` は、終わったトラックを再び再生しなくなりました。`StopFirstSfx`、`FadeOutFirstSfx`、およびその環境音版と `WithKey` 版は、これまで見過ごしていた一時停止中の音も見つけます。
- Scene Loader: プリロードした additive シーンを待つコマンドが、何の知らせもなく待ち続けることがなくなりました（#623）。Unity は、プリロードしたシーンがアクティブ化されるまで、そのプリロードより後に開始したシーン操作を、別のプリロードを除いて完了させません。そのため、`PreloadAdditiveScene("B")` の後の `await UnloadAdditiveSceneAsync("A")` は戻ってきませんでした。別の additive シーンのロードやアンロード、または後からプリロードしたシーンのアクティブ化を await すると、新しい `SceneCommandRejectReason.ActivationPending` とともにすぐに `false` を返すようになりました。先にプリロードしたシーンをアクティブ化してから、コマンドを出してください。await しない形式はこれまでどおりアクティブ化の後に完了し、両方のシーンの名前を示す警告をログに出すようになりました。Addressables では、プリロードがまだバンドルをロードしている間に await したロードやアンロードも拒否されます。以前は、バンドルのロードのほうが長くかかれば完了することもあったコマンドです。
- Scene Loader: どのシーンイベントのハンドラーからも、次のコマンドを出せるようになりました（#624）。`OnSingleSceneLifecycle` や `OnAdditiveSceneLifecycle` の `Loaded` や `Unloaded` で出したコマンドは `Busy` として拒否され、`OnSingleScenePreloaded` や `OnAdditiveScenePreloaded` でアクティブ化したシーンは `Activating` を何度も通知し、`Preloaded` を通知しませんでした。ハンドラーが出したコマンドのイベントは、すべての購読者が現在のイベントを受け取った後に続くようになりました。そのため、すべての購読者が起きた順にイベントを受け取り、await したコマンドは、ハンドラーがすでに次のコマンドを始めていても、自分のシーンについて `true` を返します。
- Multiplayer: 接続が切れたことにホストが気づく前に再接続したプレイヤーが、同期されるすべての状態をもう一度まるごと受け取るようになりました（#621）。ホストの `StateSyncManager` は、そのようなプレイヤーを一度も離れていないものとして扱っていました。そのため、切れた接続に送られた変更は、信頼性ありの状態ではその状態が再び変わるまで、信頼性なしの状態では次の変更か、最長で `FullStateIntervalSeconds` 後の次の全体送信まで、そのプレイヤーに届きませんでした。
- MVP: ポップアップの `OutPanel` が、ポップアップと同じ sorting order のメニューより手前に表示されるようになりました（#622）。`MVPManager` は同じ型のウィンドウどうしの順序しか離していなかったため、両方のプレハブが既定の order 0 の場合、`OutPanel` はメニューの後ろにあり、ポップアップもそうなることがありました。そのときはメニューが暗くならず、ポップアップの横のクリックをメニューが受け取り、`InteractAsClose` は何もしませんでした。ポップアップが order 1 の場合は、`OutPanel` がメニューと同じ order になっていました。`OutPanel` を使うウィンドウは、order が同じか低いウィンドウとの間に `OutPanel` が収まるまで引き上げられ、それらのウィンドウがなくなると元に戻るようになりました。そのウィンドウより手前にあるべきウィンドウは手前のままです。すでにその余地がある order は、プレハブが決めたものでも `LoadFunc()` などのコードが決めたものでも変わりません。`OutPanel` を使わないウィンドウも、引き上げられたウィンドウより手前にとどまる必要がある場合を除いて変わりません。`overrideSorting` を有効にした入れ子の `Canvas` やパーティクルシステムのように、引き上げられた view の中で独自に描画順を持つ要素は、自身の order を保ちます。そのようなポップアップのプレハブには、メニューより 2 以上大きい order を設定してください。
- Debug Console: 満杯のコンソールも新しい行を追い続けるようになりました（#627）。行数が `MaxLines`（既定値は 1000）に達すると、`DebugConsoleView` は新しい行に気づかなくなっていました。そのため、スタックトレース付きのエラーのように、押し出された行より高さのある行は末尾が表示範囲の下に隠れ、上にスクロールした状態で実行したコマンドは結果が表示されませんでした。末尾を表示しているビューはすべての新しい行を追い、入力行から実行したコマンドは結果を表示するようになりました。これまでどおり、満杯のコンソールに新しい行が来ても、上にスクロールしたビューは末尾に移動しません。
- Particle: `Stop(clear: false)` の後に `ParticleHandler.OnCompleted` が発生しなくなりました（#628）。この停止で残ったシステム自身のパーティクルは `ParticleSystem.isPlaying` を true のまま保ちますが、ハンドラーはこれを新しい再生とみなし、最後のパーティクルが消えたときにイベントを発生させていました。停止の後に、ハンドラーまたは `ParticleSystem.Play()` で再び再生したエフェクトは、これまでどおり終了時にイベントを 1 回発生させます。
- エディター: Resources Path Exporter は、名前が衝突してもコンパイルできるスクリプトを書き出すようになりました（#631）。自分と同じ名前のフォルダーの隣にあるアセット、同じ名前の親の下にある複数の `Resources` フォルダー、同じ名前のフォルダーの中にあるフォルダー、`icon_1` と `icon1` のようなアセットは、すでに使われている名前を宣言していました。そのため、保存したスクリプトがそのアセンブリの、たいていはプロジェクト全体のコンパイルを壊していました。スクリプトがその場所に加えるメンバーと同じ名前のアセットやフォルダーも同様でした。`Resources` の直下にあるアセット `All`、アセットを含むかアセットの隣にあるフォルダー `All`、フォルダー `FolderPath` がこれにあたります。後に来るアセットやフォルダーには `Player_2` のように番号が付き、加えられるメンバーは名前を保つようになりました。衝突しない名前は変わりません。
- MVP: 2 つのプレイセッションの間に追加した sorting layer が、次のセッションで認識されるようになりました。Unity 6.6 以降の新規プロジェクトのように、ドメインリロードなしでプレイモードに入るプロジェクトでも同じです（#643）。`MVPManager` は最初のセッションの layer を持ち続けていたため、`SortingLayers` に新しい layer が含まれず、その layer のウィンドウは、フォーカスと `CloseFocused` でほかのすべてのウィンドウより後ろにあるものとして扱われていました。
- Utility: `ScreenChangeNotifier.ScreenSize` と `SafeArea` は、edit mode についてのドキュメントの説明どおり、ゲームが終了すると再び空になるようになりました（#643）。プレイモードが終わった後も最後のプレイセッションの画面がエディターに残り、edit mode の `SafeRect` がその safe area の分だけ内側に寄ったままになることがありました。
- Scene Loader: `autoReleaseHandle: false` で呼んだ `UnloadAdditiveSceneWithAddressables` と `UnloadAdditiveSceneWithAddressablesAsync` も、アンロードのハンドルを解放するようになりました（#644）。ローダーはこのハンドルを誰にも渡さないため、ハンドルはセッションが終わるまで残っていました。ドキュメントの説明どおり、この引数は動作に影響しなくなりました。

## [urp/0.5.1] - 2026-12-24

### 修正
- `CameraStackSetter` は、スタックの最後のカメラのすぐ次のインデックスに対して `Stack index is out of range` と警告しなくなりました（#636）。`SetCameraStackAsFirst` と `SetCameraStackToMainAsFirst` は、空のスタックに最初のカメラを正しく追加しながら、この警告を出していました。それより後ろのインデックスでは、これまでどおり警告し、カメラを最後に追加します。

## [game/watermelon/0.8.2] - 2026-12-24

### 修正
- ボードは自分の BGM だけを停止するようになりました（#632）。プロジェクトと共有する `AudioManager` では、`GameEnd()`、`Prepare()`、ボードのあるシーンのアンロードが、再生中の BGM を、どれであっても停止していました。フィーバーのテーマのようにゲーム中にプロジェクトが流した音楽や、同じマネージャーを使う別のボードの BGM も停止していました。このパッケージには、ボードが使う `StopBgmPlaylist(clips)` を持つ Base 0.33.0 以降が必要になったため、2 つを一緒に更新します。
- プレイヤーがすでにボードを押しているときに出てきたアイテムが、guide line とともにポインターの下に現れるようになりました（#634）。ドロップ間隔の間に押してそのまま動かさないと、次のアイテムと guide line は、ポインターが動くまで、前のアイテムを落とした位置にありました。それでもアイテムは、離した位置に落ちていました。押していなければ、次のアイテムはこれまでどおり前のアイテムを落とした位置で待ちます。

## [inputsystem/0.1.1] - 2026-12-24

### 修正
- `cancellingThroughControls` に渡したすべてのコントロールが、対話的リバインドをキャンセルするようになりました（#630）。`StartInteractiveRebind` と `StartInteractiveRebindWithName` はコントロールを 1 つずつ順に Input System に渡していましたが、Input System は最後の 1 つしか保持しません。そのため、Escape とゲームパッドの Start ボタンをこの順に渡すと、Escape はリバインドをキャンセルせず、バインドされてしまうこともありました。
- InputSystem Data Exporter は、名前が衝突してもコンパイルできるスクリプトを書き出すようになりました（#631）。ルートクラス（既定ではアセットの名前）と同じ名前のアクションマップ、自分のマップと同じ名前のアクション、隣にある定数と同じ `Name` や `Id` という名前のマップやアクション、そして `Tab Left` と `Tab-Left` のように同じ識別子になる名前には、`Player_2` のように番号が付くようになりました。衝突しない名前は変わりません。
- InputSystem Data Exporter は、アクションマップ、アクション、クラスの名前が `lock` や `throw` のような C# のキーワードでも、コンパイルできるスクリプトを書き出すようになりました（#658）。そのような名前には `_lock` のように先頭にアンダースコアが付き、ほかの名前は変わりません。

## [localization/0.1.1] - 2026-12-24

### 修正
- Localization Character Collector は、絵文字とまれな漢字を壊さずに保つようになりました（#637）。テキストを `char` 単位で調べていましたが、これらの文字は `char` 2 つ分を使い、そのうちすでに出てきた半分は省かれていました。そのため、U+1F600 の後の U+1F603 は置換文字 U+FFFD として保存され、そのファイルから作ったフォントアトラスにはその文字がありませんでした。テーブルから集めた文字も自分で入力した文字も、それぞれ完全な形で 1 回だけ保存され、ドロワーが表示する数でも 1 文字と数えられるようになりました。このような文字を含まないファイルは変わりません。
- Localization Data Exporter は、テーブルがルートクラスと同じ名前でも、エントリーが自分のテーブルのクラスと同じ名前でも、コンパイルできるスクリプトを書き出すようになりました（#658）。クラス名が `GameText` の場合、テーブル `GameText` は自分が属するクラスと同じ名前のフィールドになり、保存したスクリプトがそのアセンブリの、たいていはプロジェクト全体のコンパイルを壊していました。クラス名が `Game` のときの、テーブル `Over` のエントリー `GameOver` も同様でした。そのような名前には `GameText2` のように番号が付くようになりました。衝突しない名前は変わりません。

## [addressables/0.3.0] - 2026-12-24

### 修正
- await したロードやダウンロードが失敗すると、Addressables が報告した例外を投げるようになりました（#612、#629）。これまで `LoadAssetAsync`、`LoadAssetsAsync`、`LoadAssetsWithKeysAsync` は null を返し、`LoadAssetHandleAsync` は例外を投げるというドキュメントに反して有効でないハンドルを返し、`DownloadDependenciesAsync` はダウンロードが成功したかのように終わっていました。同じロードを待つ呼び出し元はすべて例外を受け取り、ダウンロードは `autoReleaseHandle` の設定にかかわらず例外を投げます。await した結果が null かどうかでロードの失敗を調べていたコードは、代わりに例外を捕捉する必要があります。キーが解放された後に成功したロードは、これまでどおり null を、`LoadAssetHandleAsync` では有効でないハンドルを返します。存在しないキーに対する `InvalidKeyException` などの原因は、内部例外に入っていることがあります。失敗した `LoadAssetsWithKeys` のロードも、原因をそこに残すようになりました。コールバック形式はこれまでどおり null を渡し、`LoadAssetsWithKeysAsync` は、一致するアセットがないキーに対してこれまでどおり空のディクショナリを返します。
- Addressable Group Data Exporter は、自身が加える名前と衝突する名前があっても、コンパイルできるスクリプトを書き出すようになりました（#631）。`All` という名前のラベル、ルートクラス（既定では `AddressableGroups`）と同じ名前のグループ、そしてスクリプトがラベルのスクリプトを上書きしていた `Labels` という名前のグループには、`All2` のように番号が付くようになりました。衝突しない名前は変わりません。

## [di/0.2.1] - 2026-12-24

### 修正
- UniTask の経路で準備している間に破棄されたコアが、`CoreRoot` から外れ、自身のスコープを破棄するようになりました（#619）。`PrepareCoreAsync` が、`cancelImmediately: true` や `AttachExternalCancellation(token)` を使う場合のように `Cancel` の呼び出しの中で終わる形で待っていると、`CoreBase.OnDestroy` はその前に `NullReferenceException` を投げていました。そのため、コアのサービスは破棄されず、コアのシーンを再びロードすると "Core is already exist" がログに出て、新しいコアは初期化されないままになっていました。

## [steam/0.4.0] - 2026-11-25

### 追加
- マルチプレイセッションなしで実績、統計、Steam Cloud を使うゲームのために、Steam を開始し、Steam のコールバックを実行し、Steam を終了する `SteamManager` を、新しい `Mu3Library.Steam` アセンブリに追加しました（#607）。このアセンブリは `Mu3Library.Foundation` を参照し、パッケージのほかのアセンブリはこのアセンブリを参照するようになりました。ゲートはそれらと同じです。`SteamManager.TryStart(appId, out manager)` は、Steam がまだ動いていなければ Steam を開始し、`SteamStartResult` を返します。Steam クライアントが動いていないとき、Steam がアプリ ID を見つけられないとき、Steam のネイティブライブラリがないか関数が欠けているときは `SteamNotRunning`、Steam クライアントがネイティブライブラリより古いときは `VersionMismatch` で、Steam が返した内容は `Message` に入ります。マネージャーが実装する `IUpdatable` の `Update` は Steam のコールバックを実行し、`IDisposable` は、`SteamBackend` がすでにそうしているように、マネージャーが開始した Steam だけを終了します（`OwnsSteam`）。ネイティブライブラリで失敗した Steam の呼び出しは、例外を投げる代わりに警告をログに残し、マネージャーを使えない状態にします。`SteamBackend`、`SteamStatsManager`、`SteamCloudSaveStorage` の動作と公開 API はそのままで、`SteamBackend.TryCreate` は `SteamManager` が開始した Steam を使います。

## [base/0.32.0] - 2026-11-22

### 追加
- ゲームのフロー、UI のフロー、AI のためのステートマシンを `Mu3Library.States` に追加しました（#592）。`StateMachine<TKey>`（`IStateMachine<TKey>`、`IUpdatable`、`IDisposable`）は、ゲームが `Add` でキー（通常は enum）に登録したステートのあいだを遷移します。ステートは `IState` で、通常は `State` のサブクラスです。その `Enter` と `Exit` はルーチンを返すことができ、`Update` はそのステートが現在のステートであるあいだ、マシンの `Update` のたびに実行されます。`ChangeState` は現在のステートから出てそのルーチンが終わるまで待ち、次に新しいステートを現在のステートにしてそこに入り、同じように待ってから、`StateTransition<TKey>` とともに `OnStateChanged` を発生させます。何も待たない遷移は呼び出しの中で終わります。遷移が待っているあいだに、ステート、ハンドラー、その他の場所から出されたリクエストは、来た順に 1 つずつ実行されます。マシンは Unity がコルーチンを進めるのと同じようにルーチンを自身の `Update` から進めるため、`MonoBehaviour` を必要としません。`yield return null` は 1 フレーム待ち、入れ子の `IEnumerator` や、`WaitUntil` や `WaitForSecondsRealtime` のような `CustomYieldInstruction` は終わるまで実行され、`AsyncOperation` は完了するまで待ちます。`WaitForSeconds` やそのほかの `YieldInstruction` は、マシンがその時間を読み取れないため、警告とともに 1 フレームだけ待ちます。UniTask では、`IAsyncState` を実装するステート（通常は `AsyncState` のサブクラス）は代わりに `EnterAsync` と `ExitAsync` で await され、`Dispose` がキャンセルするトークンを受け取ります。`AddGuard` は、現在のステートから出る前に遷移を止められる条件を追加し、止められた遷移は `OnTransitionBlocked` が知らせます。`Back` は現在のステートの 1 つ前のステートに戻ります。例外を投げたステート、ガード、ハンドラーはログに記録され、フローはそのまま続きます。マシンはどのシーンローダーや UI システムにも結び付いていません。README では、`SceneLoader` でシーンをロードするゲームのフローを示しています。
- プレイヤーとティックごとのバイト予算の範囲で行う、マルチプレイのゲームの状態同期を、公開の `IMultiplayerMessenger` の上に `Mu3Library.Multiplayer.Sync` として追加しました（#591）。ゲームは同期する各状態を `ISyncState` として記述します。通常は、値が変わったときに `SetDirty` を呼ぶ `SyncState` のサブクラスです。状態は、全プレイヤーが共有する ID、`MessageWriter` と `MessageReader` による状態全体の書き込みと読み取り、そしてオーバーライドすれば、変わった部分の書き込みと読み取りを持ちます。`StateSyncManager` は状態を登録し、それぞれに所有者（既定ではホスト、またはその状態を送るクライアント）、送信モード（既定は `Unreliable`）、優先度、ホストがプレイヤーごとに問い合わせる関心フィルターを持たせ、ゲームが選んだ 1 つのメッセージの種類で送ります。この種類は `MessagePolicy.NoClientRelay` で登録します。`StateSyncConfig.TickIntervalSeconds`（既定 0.05 秒）ごとに、変わった状態を、状態ごとではなく、プレイヤーと送信モードごとに 1 つのメッセージにまとめ、1 ティックで各プレイヤーに最大 `MaxBytesPerTick`（既定 512 バイト）を送ります。収まらない状態は後のティックまで待ち、累積値の大きいものから送られます。状態が 1 ティック待つごとに、その優先度が累積値に加わります。どのティックにも収まらない大きさの状態はログに記録され、送られることはありません。変更を受け取れなかったプレイヤー、ゲーム中に参加したプレイヤー、自分の枠に戻ったプレイヤー、状態の関心範囲に入ったプレイヤーは状態全体を受け取ります。信頼性なしの状態は `FullStateIntervalSeconds`（既定 1 秒）ごとにも状態全体が送られるため、更新を失ったコピーも追いつきます。クライアントが所有する状態は、同じ予算の範囲でそのクライアントからホストへ送られ、ほかのプレイヤーに転送されますが、所有者に戻ることはありません。ホストは、状態を所有していないプレイヤーから届いたその状態の更新を破棄します。同期はセッションが `InGame` のあいだに行われ、各ゲームの最初にはすべての状態を全体で送ります。`CheckRateLimits` は、クライアントが送る最大の量がセッションの `MaxMessagesPerSecond` と `MaxBytesPerSecond` に収まるかを示し、収まらない場合、マネージャーはゲームの開始時に警告をログに出します。`GetPlayerStats` は、マネージャーが各プレイヤーに直近のティックで送った内容とその合計を割り当てなしで報告し、Multiplayer Debugger ウィンドウがそれを表示します。`TransformSync` は Transform の位置を `PositionPrecision`（既定 1 mm）刻みの可変長の数値として、回転を最も小さい 3 つの成分として 4 バイト（約 0.16 度刻み）で同期し、変わった部分だけを送ります。各コピーは受け取った更新のあいだを、更新より `InterpolationDelaySeconds`（既定 0.1 秒）遅れて動きます。`MessageCounts` に、数えたメッセージのペイロードのバイト数である `SentBytes` と `ReceivedBytes` が追加され、Multiplayer Debugger はメッセージの種類ごとにその 1 秒あたりの値を表示します。3 引数のコンストラクターで作った `MessageCounts` はバイト数を持たないため、`GetMessageCounts` が報告するものと比べると、メッセージがバイトを運んだ時点で一致しなくなります。ライブラリのパケットの形式は変わらないため、このバージョンは引き続き 0.31.0 のプレイヤーと一緒にプレイできます。同期はゲームメッセージとして送られるため、同期を使うゲームでは全プレイヤーがそれを含むバージョンを使います。
- ホストが保持し、ほかのプレイヤーと共有できるマルチプレイセッションのセーブを、新しいアセンブリ `Mu3Library.SessionSave` に追加しました（#589）。このアセンブリは `Mu3Library.Multiplayer`、`Mu3Library.Save`、`Mu3Library.Foundation` を参照するため、マルチプレイとセーブのアセンブリは引き続き互いを参照しません。`SessionSaveManager` は、ホストでのみ `SaveManager` を通してセッションをセーブします。そのマネージャーに登録したセクションはセッション全体で共有するものを持ち、各 `PlayerSaveSection<TData>`、または `PlayerSaveSection.Create` で作ったものは、セッションのプレイヤーごとに 1 回ずつ、その `PlayerId` の下に `player.<PlayerId>.<key>` としてセーブされるため、誰がホストしてもプレイヤーのデータはそのプレイヤーのものです。`Save` は、離れているあいだホストが枠を保持しているプレイヤーも含めてセッションの全プレイヤーを書き込み、スロットに含まれていてもセッションにいないプレイヤーのセクションを残し、スロットのメタデータにホストと、指定されていればセッション名を記録します。`Load` は各プレイヤーにそのセクションを渡し、スロットに含まれないプレイヤーを `RestoreDefault` から始めます。`LoadPlayer` は後から参加した 1 人のプレイヤーをロードし、`TryGetSessionInfo` はスロットのホスト、セッション名、プレイヤーを読み取ります。`Share` はセーブ済みのスロットをセッションのほかのプレイヤーに提供し、相手のゲームは `OnShareOffered` に対して、セーブで置き換えるスロットを指定した `AcceptShare` か、`DeclineShare` で応答します。その後ホストはセーブを、最大 `ShareChunkSize` バイト（既定 16 KiB）の信頼性ありのゲームメッセージとして、`ShareBytesPerSecond`（既定は毎秒 128 KiB）の速さで送ります。受け取るプレイヤーは、自分の `MaxSlotSize` より大きいセーブを拒否し、保存する前にスロットの CRC-32 でセーブ全体を検証して、指定したスロットとして保存します。このスロットは元のホストとセッション名を保つため、そのプレイヤーは後でそこからセッションをホストできます。`OnShareProgress` は送受信したバイト数を知らせます。どの共有も、ホストと、ゲームが提供を受け取った受信側のプレイヤーで、`OnShareCompleted` で終わるか、`Declined`、`Corrupted`、`Timeout`（`ShareTimeoutSeconds`、既定 60 秒）、`PlayerLeft`、`SessionEnded` などの `SaveShareFailureReason` とともに `OnShareFailed` で終わります。一方、受け取るプレイヤーが自分で断った提供（`TooLarge`、`Busy`）は、ホストにだけ届きます。共有は、各プレイヤーがマネージャーに渡す種類から始まる 2 つのゲームメッセージの種類を使います。マルチプレイのマネージャーとそのパケットは変わりません。
- ゲーム内のデバッグコンソールを、ほかの Mu3Library アセンブリを参照しない新しいアセンブリ `Mu3Library.DebugConsole` に追加しました（#588）。`DebugConsoleManager` は、ゲームが型付きのパラメーター 4 つまで（`string`、`int`、`long`、`float`、`double`、`bool`、enum、`Vector2`、`Vector3`。メソッドの既定値により末尾のパラメーターを省略できます）で、または入力されたとおりの語を受け取る `Action<ConsoleCall>` で登録したコマンドを持ち、入力された行を `Execute` で実行し、実行した行、コマンドが出力した内容、Unity のログを `MaxLines` まで保持します。既定の `Developer` コマンドは、エディターと Development Build でのみ実行されます。ゲームが意図してプレイヤーに提供する `Player` コマンドは、ゲームが `PlayerConsoleEnabled` を有効にすればリリースビルドでも実行され、それまでリリースビルドはコンソールを閉じたままにします。リリースビルドは `Developer` コマンドに不明なコマンドとして応答します。`AffectsProgress` を付けたコマンドは、実行されると、その後に例外を投げても `HasModifiedProgress` を設定して `OnProgressModified` を発生させるため、ゲームはセーブに印を付けたり、実績の解除を控えたりできます。`help` と `clear` は組み込みで用意されています。`DebugConsoleView` は、どちらの入力バックエンドでもキーボードを読み取る IMGUI でコンソールを描画します。`` ` `` キーで開き、履歴、コマンド補完、ログレベルのフィルターを備えます。
- ゲームをセクション単位でセーブ・ロードするセーブシステムを、ほかの Mu3Library アセンブリを参照しない新しいアセンブリ `Mu3Library.Save` に追加しました（#587）。セクションは、通常 `SaveSection<TData>` のサブクラスか `SaveSection.Create` で作ったもので、1 つのシステムが受け持つゲームの一部です。キー、データバージョン、そしてセクションが取得して復元するシリアライズ可能なクラスまたは構造体を持ちます。`SaveManager` は、登録されたすべてのセクション、またはそのうちの 1 つを名前付きのスロットにセーブし、再びロードします。1 つのセクションをセーブしてもスロットのほかのセクションは残り、スロットにあってもどこにも登録されていないセクションもそのまま残ります。スロット全体のロードは、どのセクションを復元するよりも前にすべてのセクションを読み取り、検証し、移行してから、スロットにない登録済みの各セクションに対して `RestoreDefault` を呼びます。スロット全体のセーブは破損したスロットを新しく書き込みますが、そこに 1 つのセクションをセーブすると失敗します。古いデータバージョンでセーブされたスロットはセクションの `Migrate` を通り、新しいバージョンまたは新しいスロット形式でセーブされたスロットは `VersionTooNew` で失敗します。その上に古いバージョンを書き込もうとするセーブも同じく失敗します。既定の `JsonSaveSerializer` は `JsonUtility` で書き込むため、`Vector3` や `Color` のような Unity の型はそのまま保存されます。既定の `FileSaveStorage` は各スロットを `Application.persistentDataPath/Saves` の下の `<slot ID>.sav` に保存し、一時ファイルを通して書き込むため、途中で止まった書き込みがあっても前のセーブは残ります。CRC-32 の検証により、破損したファイルは `Corrupted` として報告されます。`MemorySaveStorage` はスロットをメモリに保持し、`ISaveStorage` と `ISaveSerializer` でほかの保存先と形式を使えます。`GetSlots`、`TryGetSlotInfo`、`Peek` はスロットを復元せずに読み取り、`SetMetadata` はスロット一覧のためにスロットの短い値を 32 個まで保持します。`ExportSlot` と `ImportSlot` は、すべての長さを読み取る前に確認したうえで、検証済みのスロットのバイト列をコピーします。`MaxSlotSize` は既定でスロットを 8 MiB までに制限します。セーブ、ロード、ストレージの失敗は `SaveResult` として返り、`ISaveManagerEventBus` は `OnSaved`、`OnLoaded`、`OnSlotDeleted`、`OnSlotImported` を発生させます。

## [addressables/0.2.0] - 2026-11-22

### 追加
- 呼び出し元がそれぞれ自分で解放するロードを追加しました（#593）。`IAddressablesManager.LoadAssetHandle` と、UniTask では `LoadAssetHandleAsync` は、`LoadAsset` や `LoadAssetAsync` と同じように 1 つのアセットをロードし、呼び出し元ごとに `Asset` を持つ `AssetHandle<T>`（`IDisposable`）を渡します。マネージャーはキーと型ごとにハンドルを数え、`AddressablesManager.GetHandleCount` でその数を読み取れます。最後のハンドルが破棄されるとキャッシュされたアセットが解放され、ほかの呼び出し元のハンドルが残っているあいだはアセットも残ります。同じハンドルをもう一度破棄しても何も数えられず、進行中のロードに加わった呼び出しは、ロードが完了したときにハンドルを受け取ります。`ReleaseCachedAsset` と `ClearCache` はこれまでどおり、すべての呼び出し元についてキーを解放するため、その後に残っているハンドルは `IsValid` が false になり、アセットを持ちません。ロードが失敗すると、`LoadAssetHandle` のコールバックには有効でないハンドルが渡され、`LoadAssetHandleAsync` は `LoadAssetAsync` と同じく例外を投げます。`LoadAsset`、リストのロード、`ReleaseCachedAsset` の動作は変わりません。`IAddressablesManager` を実装するゲーム独自のクラスには、新しいメンバーを追加する必要があります。

## [steam/0.3.0] - 2026-11-22

### 追加
- 実績、統計、Steam Cloud へのセーブを、Steam パッケージの 2 つの新しいアセンブリに追加しました（#590）。どちらも `Mu3Library.Steam.Multiplayer` と同じゲート（Steamworks.NET 2025.164.1 以降、エディターと 64 ビットのスタンドアロンプレイヤー）の下にあり、ゲームが開始した Steam を使い、自分では Steam を開始しません。`SteamStatsManager`（`Mu3Library.Steam.Stats`、`ISteamStatsManager` 経由）は、実績を解除するとすぐに保存して Steam にその通知を表示させ、実績の状態、解除時刻、名前を読み取り、すべての実績を一覧にし、実績の進捗を表示し（`IndicateAchievementProgress`）、テストのために実績を未解除に戻します（`ClearAchievement`）。また、整数と浮動小数点数の統計を読み取って設定し、`StoreStats` で送信します。どの呼び出しも `SteamStatsResult` を返します。プロセス内で Steam が動いていないあいだは `SteamNotRunning`、アプリが定義していない名前や、Steam がこのプレイヤーの統計を渡す前のように、Steam が拒否したときは `Refused`、空の名前や、最大値以上の進捗には `InvalidArgument` です。`SteamCloudSaveStorage`（`Mu3Library.Steam.Cloud`）は、Steam Remote Storage を使う、Base のセーブシステムの `ISaveStorage` です。そのため `SaveManager` は、スロットを Steam Cloud に `<folder>/<slot ID>.sav`（既定は `Saves/`）というファイルとして保存します。Steam が拒否した書き込みと、Steam が動いていないあいだの読み取り、書き込み、削除は `StorageFailed` を返します。Steam はファイルを小文字で一覧にするため、このストレージは小文字のスロット ID を一覧にします。`IsCloudEnabled` は、アカウントとアプリで Steam Cloud が有効かどうかを示します。`SteamStatsCommands.Register` は、それを呼ぶゲームに限り、デバッグコンソールのコマンド `steam.achievements`、`steam.unlock <id>`、`steam.clear <id>` を `DebugConsoleManager` に追加します。一覧表示と解除を、既定の開発者コマンドにするかプレイヤーコマンドにするかはゲームが選び、`steam.clear` は開発者コマンドのままです。`steam.unlock` と `steam.clear` はどちらも、進行に影響するコマンドとして印が付きます。`SteamBackend` は変わりません。パッケージの `package.json` は、`Mu3Library.Save` と `Mu3Library.DebugConsole` を含む最初の Base である Base 0.32.0 を記載するようになりました。

## [base/0.31.0] - 2026-11-22

### 追加
- マルチプレイのゲームのホストは、ロビーに戻らずにレベルを切り替える場合のように、ゲームの中で全プレイヤーのロードを再び待てるようになりました（#577）。ホスト専用でゲーム中に呼ぶ `IMultiplayerManager.BeginLoadPhase(phaseData)` は、次のレベルの名前のようにゲームが選んだ、`MultiplayerLimits.MaxStartDataSize` までのデータとともに、新しいロードフェーズを始めます。すべての `Participant.IsLoaded` がクリアされ、全プレイヤーがそのデータとともに新しい `IMultiplayerManagerEventBus.OnLoadPhaseBegan` を受け取り、ホストはフェーズの開始時にセッションにいるすべてのプレイヤーを `StartGame` の後と同じルール（`SessionRules.LoadTimeoutSeconds`、抜けたプレイヤーはもう待たれず、離れているプレイヤーは待たれ、フェーズの開始後に参加したプレイヤーは待たれません）で待ち、再び `OnAllPlayersLoaded` または `OnLoadTimedOut` を受け取ります。報告は送られたフェーズでだけ数えられるため、まだ届く途中の前のフェーズの報告が新しいフェーズを満たすことはありません。フェーズの開始後に自分の枠に戻ったプレイヤーや、フェーズの進行中にゲームに参加したプレイヤーは、そのフェーズのデータとともに `OnLoadPhaseBegan` を受け取ります。`StartGame` の後の待機は変わりません。`IMultiplayerManager` または `IMultiplayerManagerEventBus` を実装するゲーム独自のクラスには、新しいメンバーを追加する必要があります。パケットが変わったため、ライブラリのパケットの形式のバージョンは 7 になりました。このバージョンのビルドは以前のバージョンのビルドのロビーを見つけることも、参加することもできないため、ゲームの全プレイヤーが一緒に更新します。
- マルチプレイセッションのボイスを追加しました（#576）。バックエンドのオプションのインターフェースである `IVoiceBackend`（`Mu3Library.Multiplayer.Backend`）は、このプレイヤーのボイスの録音を開始・停止し、前回の呼び出し以降に録音した分を渡し（`TryReadVoice`）、ほかのプレイヤーのボイスを `VoiceSampleRate` のモノラルのサンプルにデコードします（`TryDecodeVoice`）。ゲームはボイスをゲームメッセージとして、自分が選んだ相手に送ります。`LocalBackend` は既定のマイク（`Microphone`）を使い、16 kHz モノラル、1 サンプルあたり mu-law 1 バイト（毎秒 16,000 バイト）でこれを実装するため、同じゲームのコードがエディターでも動作します。1 つのプロセスのバックエンドはマイクを共有し、WebGL のプレイヤーではバックエンドは録音しません。`VoicePlayer`（`Mu3Library.Multiplayer`）は、デコードした 1 人の話者のボイスを、ゲームが渡す `AudioSource` で再生し、その設定がボイスの聞こえ方を決めます。既定では再生の前に 0.1 秒バッファし、書き込まれた分をすべて再生すると止まり、ボイスがたまると先へ飛ばします。`IMultiplayerMessenger.SetRelayFilter(messageType, filter)` により、ホストはある種類の各メッセージについて、それが届く各プレイヤーが受け取るかどうかを選べます。たとえば話者の近くにいるプレイヤーだけに届けられます。フィルターに問い合わせるのはホストだけで、例外を投げたフィルターはそのプレイヤーにメッセージを届けず、種類の登録を解除するとそのフィルターも外れます。`IMultiplayerMessenger` を実装するゲーム独自のクラスには、新しいメンバーを追加する必要があります。パケットの形式は変わりません。

## [game/watermelon/0.8.1] - 2026-11-22

### 変更
- パッケージは URP パッケージに依存しなくなりました（#572）。`package.json` は `com.github.doqltl179.mu3library.urp` を記載しなくなり、`Mu3Library.Game.WatermelonGame` アセンブリは、パッケージのどのコードも使っていなかった `Mu3Library.URP` を参照しなくなりました。プロジェクトは Base と Watermelon Game だけをインストールすればよくなり、Built-in レンダーパイプラインのプロジェクトは、URP パッケージと、それを通じて Unity の Universal RP（`com.unity.render-pipelines.universal`）をインストールする必要がなくなりました。URP パッケージをインストールしたプロジェクトでは、プロジェクト自身の `Packages/manifest.json` に記載されているため、そのパッケージは残ります。ほかに使うものがなければプロジェクトはそのパッケージを削除でき、その場合、マニフェストに Universal RP も記載されていない限り、Universal RP も一緒に削除されます。公開 API は変わりません。パッケージは引き続き URP プロジェクトで開発・テストされており、その README は URP を推奨します。

## [addressables/0.1.1] - 2026-11-22

### 修正
- `LoadAssets` と `LoadAssetsAsync` は、キャッシュの内容にかかわらず、各アセットをアセットごとのコールバックに渡すようになりました（#570）。すでにキャッシュされたキーと型、または前の呼び出しのためにまだロード中のキーと型に対する呼び出しは、リストのコールバックだけを呼ぶか、リストだけを返していたため、同じラベルの 2 回目のロードでは、アセットを 1 つずつ受け取ることがありませんでした。現在はリストの前に各アセットをアセットごとのコールバックに渡し、ロードがまだ進行中だった場合は、ロードが完了したときにまとめて渡します。パッケージの README には、マネージャーは参照を数えないため、`ReleaseCachedAsset` はキーをロードしたすべての呼び出し元についてそのキーを解放することも記載しました。

## [di/0.2.0] - 2026-11-22

### 追加
- コアは、引数なしのコンストラクターを持つクラス以外も登録できるようになりました（#579）。`CoreBase` に、コアが選んだ実装を 1 つのサービス型に対応付けてそのコンストラクターで生成する `RegisterClass<TService, TImpl>(lifetime, key)`、使う前に初期化しなければならないマネージャーのように、コンテナの外で作成・設定したオブジェクトのための `RegisterInstance(instance, registerInterfaces, key)`、そして `RegisterFactory<TService>(factory, lifetime, key)` が追加されました。これまでコアが呼べたのは、引数なしのコンストラクターを必要とし、シングルトンを登録する `RegisterClass<T>()` だけで、コアの `ContainerScope` は private のままでした。この方法で登録したシングルトンやスコープドのサービスは、`RegisterClass<T>()` がクラスを作成するのと同じように登録時に作成されるため、そのライフサイクルコールバックはコアの初期化から実行されます。トランジェントのサービスは resolve のたびに作成されます。そのため、生成できないシングルトンやスコープドのクラスは `RegisterClass<T>()` と同じく `ConfigureContainer` から例外を投げ、トランジェントのものは DI Validator が報告します。DI Validator はこれまでどおり、インスタンスとファクトリを対象にしません。`RegisterClass<T>()` は変わりません。

## [steam/0.2.0] - 2026-11-22

### 追加
- `SteamBackend` が Steam のボイス機能で `IVoiceBackend` を実装しました（#576）。`StartVoiceRecording` と `StopVoiceRecording` は Steam の録音を開始・停止し、プレイヤーがゲーム内で話していることを Steam に伝えます。`TryReadVoice` は Steam が圧縮したボイスを渡し、`TryDecodeVoice` はどのプレイヤーの Steam のボイスも、`VoiceSampleRate` が示す Steam の最適なサンプルレートでデコードします。バックエンドは、破棄されたときや Steam の呼び出しが失敗したときに、自分が始めた録音を止めます。`package.json` は、`IVoiceBackend` を含む最初の Base である Base 0.31.0 を記載するようになりました。

## [base/0.30.0] - 2026-11-20

### 削除
- **Multiplayer** サンプルと、`package.json` の `samples` にあった項目を削除しました（#556）。これで Base が提供するサンプルはなくなりました。パッケージマネージャーはインポートしたサンプルをプロジェクト内にコピーするため、すでにインポートしたコピーはプロジェクトの `Assets/Samples` フォルダーにそのまま残ります。

## [steam/0.1.1] - 2026-11-20

### 変更
- パッケージの README と `SteamBackend` のドキュメントコメントは、Base の **Multiplayer** サンプルを案内しなくなりました。このサンプルは Base 0.30.0 で削除されました（#556）。コードは変更していません。

## [base/0.29.0] - 2026-11-20

### 変更
- パッケージフォルダーが `Mu3Library_Base` から `packages/base` に移動しました（#525）。そのため、このリリースから Git URL は `?path=packages/base` を使います。以前のタグの URL は引き続き `?path=Mu3Library_Base` を使います。`Scripts/` の階層がなくなり、`Runtime/Scripts/` と `Editor/Scripts/` の下にあったフォルダーとファイルは `Runtime/` と `Editor/` の直下に移りました。パッケージ ID、アセンブリ名、名前空間、`.meta` ファイルの GUID は変わりません。そのため、Git URL でインストールしたプロジェクトは更新時に新しいパスを使うだけで済み、ディスクから追加したプロジェクトは新しいフォルダーの `package.json` を選び直します。
- DI の契約 `IInitializable`、`IUpdatable`、`ILateUpdatable`、`IObjectInjector`、`InjectAttribute` が `Mu3Library.DI` アセンブリから `Mu3Library.Foundation` に移動しました（#527）。そのため、これらを実装する Base のマネージャーに DI コンテナは不要になり、`Mu3Library` と `Mu3Library.Multiplayer` のアセンブリは `Mu3Library.DI` を参照しなくなりました。名前空間は引き続き `Mu3Library.DI` で、`.meta` ファイルの GUID も変わらないため、変更する `using` ディレクティブはありません。アセンブリ定義が `Mu3Library.DI` を参照し、これらの型を使うプロジェクトは、`AudioManager` を `IAudioManager` に代入する場合のように、これらを実装する Base のマネージャーを通して使う場合も含めて、`Mu3Library.Foundation` への参照を追加する必要があります。アセンブリ定義なしで使うコード（Assembly-CSharp）は変更不要です。Watermelon Game 0.7.0 のアセンブリもこのように `Mu3Library.DI` を参照していて、この Base とはコンパイルできないため、これをインストールしているプロジェクトは Watermelon Game も 0.8.0 に更新します。Managed Stripping Level を Medium または High にしてビルドするプレイヤーのために Base のエディターコードがリンカーへ渡す link.xml は、`Mu3Library.Foundation` を参照するアセンブリのコンストラクターも残し、それらのアセンブリからも `[Inject]` メンバーを読み取るようになりました。そのため、ストリッピングしたプレイヤーは以前と同じものを残します。
- **Multiplayer Debugger** ウィンドウは、`CoreRoot` の下のコアがシングルトンとして持つマネージャーだけを表示していましたが、どのコンテナやコードが作ったかにかかわらず、すべての `MultiplayerManager` を作成されてから破棄されるまで表示するようになりました（#527）。各マネージャーには、それを持つコアの型名の代わりに、`MultiplayerManager 1` のようにマネージャーの型と何番目のマネージャーかを付けます。

### 削除
- **Template**、**Attribute**、**UtilWindow** サンプルと、`package.json` の `samples` にあったそれぞれの項目を削除しました（#521）。**Multiplayer** サンプルは当面残ります。パッケージマネージャーはインポートしたサンプルをプロジェクト内にコピーするため、すでにインポートしたサンプルはプロジェクトの `Assets/Samples` フォルダーにそのまま残ります。README にすでにあるコード例が使い方の案内として残ります。
- `Runtime/Materials` のデフォルトカラーマテリアル（`Black`、`Blue`、`Green`、`Magenta`、`Red`、`White`）と `Runtime/Textures` のテクスチャ（`Circle_32px`、`Circle_64px` とそれぞれの `InnerShadow`、`OutShadow` バリエーション、`square_1px`）を削除しました（#521）。これらのアセットを参照するシーン、プレハブ、マテリアルは、更新後にその参照を失います。すでにインポートした Template サンプルも同様です。引き続き必要な場合は、更新前にアセットをプロジェクトへコピーしてください。
- `Mu3Library.Notifications` アセンブリが新しい Notifications パッケージに移動しました（#533）。`NotificationManager` を使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.notifications` を Git URL でインストールします。アセンブリ名、名前空間、`.meta` ファイルの GUID は変わらないため、コードを変更する必要はなく、`Mu3Library.Notifications` を名前または GUID で参照するアセンブリ定義もそのまま動作します。新しいパッケージが Mobile Notifications を一緒にインストールするため、`MU3LIBRARY_NOTIFICATIONS_SUPPORT` シンボルがこのアセンブリを有効・無効にすることはなくなりました。独自のアセンブリ定義が `versionDefines` でこのシンボルを宣言している場合、そのシンボルは引き続き定義されます。
- `InputSystemManager`、そのインターフェース `IInputSystemManager` と `IInputSystemManagerEventBus`、**InputSystem Data Exporter** ドロワーが新しい Input System パッケージに移動しました（#535）。これらを使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.inputsystem` を Git URL でインストールします。名前空間（`Mu3Library.IS`、ドロワーは `Mu3Library.Editor.Window.Drawer`）と `.meta` ファイルの GUID は変わらないため、独自のアセンブリ定義を持たないコードは変更する必要がなく、エクスポーターから作ったドロワーアセットもそのままスクリプトを指します。コードは新しいアセンブリにコンパイルされるため、マネージャーのために `Mu3Library` を参照していたアセンブリ定義は `Mu3Library.InputSystem` を、ドロワーのために `Mu3Library.Editor` を参照していたアセンブリ定義は `Mu3Library.InputSystem.Editor` を参照に加えます。新しいパッケージが Input System を一緒にインストールするため、`MU3LIBRARY_INPUTSYSTEM_SUPPORT` がこのマネージャーを有効・無効にすることはなくなりました。Base は `MVPManager` が作成する `EventSystem` の入力モジュールのためにこのシンボルを残します。
- `LocalizationManager`、そのインターフェース `ILocalizationManager` と `ILocalizationManagerEventBus`、データ型 `EntryData`、`LocaleData`、`TableData`、**Localization Data Exporter** と **Localization Character Collector** ドロワーが新しい Localization パッケージに移動しました（#537）。これらを使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.localization` を Git URL でインストールします。名前空間（`Mu3Library.Localization` と `Mu3Library.Localization.Data`、ドロワーは `Mu3Library.Editor.Window.Drawer`）と `.meta` ファイルの GUID は変わらないため、独自のアセンブリ定義を持たないコードは変更する必要がなく、2 つのドロワーから作ったドロワーアセットもそのままスクリプトを指します。コードは新しいアセンブリにコンパイルされるため、マネージャーやエクスポーターが生成したスクリプトのために `Mu3Library` を参照していたアセンブリ定義は `Mu3Library.Localization` を、ドロワーのために `Mu3Library.Editor` を参照していたアセンブリ定義は `Mu3Library.Localization.Editor` を参照に加えます。新しいパッケージが Unity Localization を一緒にインストールするため、`MU3LIBRARY_LOCALIZATION_SUPPORT` がこのマネージャーを有効・無効にすることはなくなり、Base はこのシンボルを宣言せず、Unity Localization も参照しません。独自のアセンブリ定義が `versionDefines` でこのシンボルを宣言している場合、そのシンボルは引き続き定義されます。
- `AddressablesManager`、そのインターフェース `IAddressablesManager` と `IAddressablesManagerEventBus`、データ型 `EntryData` と `GroupData`、**Addressable Group Data Exporter** ドロワーが新しい Addressables パッケージに移動しました（#539）。これらを使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.addressables` を Git URL でインストールします。名前空間（`Mu3Library.Addressable` と `Mu3Library.Addressable.Data`、ドロワーは `Mu3Library.Editor.Window.Drawer`）と `.meta` ファイルの GUID は変わらないため、独自のアセンブリ定義を持たないコードは変更する必要がなく、エクスポーターから作ったドロワーアセットもそのままスクリプトを指します。コードは新しいアセンブリにコンパイルされるため、マネージャーやエクスポーターが生成したスクリプトのために `Mu3Library` を参照していたアセンブリ定義は `Mu3Library.Addressables` を、ドロワーのために `Mu3Library.Editor` を参照していたアセンブリ定義は `Mu3Library.Addressables.Editor` を参照に加えます。新しいパッケージが Unity Addressables を一緒にインストールするため、`MU3LIBRARY_ADDRESSABLES_SUPPORT` がこのマネージャーを有効・無効にすることはなくなります。Base は `SceneLoader` の Addressables シーンロードのためにこのシンボルを残し、Base のエディターアセンブリは Unity Addressables を参照しなくなります。**Runtime Diagnostics** ドロワーは、Unity Addressables がインストールされているときではなく、新しいパッケージがインストールされているときに `AddressablesManager` のキャッシュを表示します。
- DI コンテナと `CoreBase`、`CoreRoot` を含む `Mu3Library.DI` アセンブリが、link.xml プロセッサー `DILinkerProcessor`、**DI Validator** と **Runtime Diagnostics** ドロワーとともに新しい DI パッケージに移動しました（#541）。これらを使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.di` を Git URL でインストールします。アセンブリ名、名前空間（`Mu3Library.DI`、エディターツールは `Mu3Library.Editor.DI` と `Mu3Library.Editor.Window.Drawer`）、`.meta` ファイルの GUID は変わらないため、コードは変更する必要がなく、`Mu3Library.DI` を名前または GUID で参照するアセンブリ定義もそのまま動作し、どちらのドロワーから作ったドロワーアセットもそのままスクリプトを指します。ドロワーは新しいエディターアセンブリにコンパイルされるため、ドロワーのために `Mu3Library.Editor` を参照していたアセンブリ定義は `Mu3Library.DI.Editor` を参照に加えます。DI パッケージがなければ、Base はプレイヤービルドのときにリンカーへ link.xml を渡さず、`Mu3Library.Foundation` の契約を実装する Base のマネージャーはほかのコンテナとも動作します。**Multiplayer** サンプルは、コアが `CoreBase` を継承するため DI パッケージが必要です。
- `SteamBackend`、`SteamBackendOptions`、`SteamLaunchArguments` を含む Steam マルチプレイバックエンドの `Mu3Library.Multiplayer.Steam` アセンブリが、新しい Steam パッケージに移動しました（#543）。このバックエンドを使うプロジェクトは、Base を更新するときに `com.github.doqltl179.mu3library.steam` を Git URL でインストールします。アセンブリと名前空間の名前は `Mu3Library.Steam.Multiplayer` に変わったため、`using Mu3Library.Multiplayer.Steam;` を `using Mu3Library.Steam.Multiplayer;` に変え、`Mu3Library.Multiplayer.Steam` を名前で参照していたアセンブリ定義は `Mu3Library.Steam.Multiplayer` を参照するように変えます。型の名前と `.meta` ファイルの GUID は変わらないため、このアセンブリを GUID で参照するアセンブリ定義は変更する必要がありません。セッション、バックエンド API、ローカルバックエンドは Base の `Mu3Library.Multiplayer` に残るため、Steam を使わないプロジェクトは新たにインストールするものがありません。**Multiplayer** サンプルは、Steam パッケージと Steamworks.NET が両方インストールされているときだけ Steam でプレイし、それ以外はローカルバックエンドでプレイします。

### 追加
- マルチプレイのバックエンドが実装または使用する API が public になりました（#531）。そのため、Steam バックエンドのように別のアセンブリにあるバックエンドは public API だけでビルドできます。`Mu3Library.Multiplayer.Backend` には、公開でないロビーに招待でしか入れないバックエンドのオプションのインターフェースで、保持される枠に戻ったプレイヤーをホストが招待し直すための `ILobbyInviteBackend`、Steam バックエンドが `SteamNotRunning` を伝えるように、バックエンドが利用できない理由を伝えるオプションのインターフェース `IUnavailableReasonBackend`、マネージャーが `mu3.` プレフィックスで予約し、自身が作成するすべてのロビーに書き込むロビーデータのキー `LobbyDataKeys` があります。`LobbySearchQuery.Clone()` は、`SearchLobbies` が戻った後に検索を始めるバックエンドのためにクエリをコピーします。
- ほかのアセンブリのドロワーも `Mu3WindowDrawer.GetNamespaceWarning` を呼べるようになりました（#535）。このメソッドは、`DrawNamespaceField` に入力した名前空間でコンパイルできない理由を返します。`internal` だったこのメソッドが `protected internal` になり、Input System パッケージのエクスポーターのように Base の外にあるドロワーも、Base のドロワーと同じ方法でその名前空間を検査します。
- ほかのアセンブリのドロワーも `FileCreator.WrapInDefineSymbol` を呼べるようになりました（#537）。このメソッドは、生成したスクリプトを define シンボルの `#if` の中に入れ、自動生成の表示のような先頭のコメント行は条件の外に残します。`internal` だったこのメソッドが `public` になり、Localization パッケージのデータエクスポーターのように Base の外にあるドロワーも、Base のドロワーと同じ方法で生成したスクリプトを囲みます。

## [urp/0.5.0] - 2026-11-20

### 変更
- パッケージフォルダーが `Mu3Library_URP` から `packages/urp` に移動しました（#525）。そのため、このリリースから Git URL は `?path=packages/urp` を使います。以前のタグの URL は引き続き `?path=Mu3Library_URP` を使います。`Runtime/Scripts/` の下にあったフォルダーとファイルは `Runtime/` の直下に移り、スクリーンエフェクトのシェーダーと `ScreenEffectShaders` アセットを含む Resources フォルダーは `Runtime/ScreenEffect/` の下に移動しました。Resources フォルダー内でのアセットのパス `Mu3Library.URP/ScreenEffectShaders` は変わりません。パッケージ ID、アセンブリ名、名前空間、`.meta` ファイルの GUID は変わりません。そのため、Git URL でインストールしたプロジェクトは更新時に新しいパスを使うだけで済み、ディスクから追加したプロジェクトは新しいフォルダーの `package.json` を選び直します。
- `Mu3Library.URP` アセンブリは、URP のどのコードも使っていなかった `Mu3Library.DI` を参照しなくなりました（#541）。そのため、URP は DI パッケージなしでコンパイルできます。

### 削除
- **ScreenEffect** サンプルと、`package.json` の `samples` にあった項目を削除しました（#521）。すでにインポートしたサンプルはプロジェクトの `Assets/Samples` フォルダーにそのまま残ります。

## [game/watermelon/0.8.0] - 2026-11-20

### 変更
- パッケージフォルダーが `Mu3Library_Game_WatermelonGame` から `packages/game/watermelon` に移動しました（#525）。そのため、このリリースから Git URL は `?path=packages/game/watermelon` を使います。以前のタグの URL は引き続き `?path=Mu3Library_Game_WatermelonGame` を使います。`Runtime/Scripts/` の下にあったフォルダーとファイルは `Runtime/` の直下に移り、`package.json` の `documentationUrl` は新しいフォルダーの README を指します。パッケージ ID、アセンブリ名、名前空間、`.meta` ファイルの GUID は変わりません。そのため、Git URL でインストールしたプロジェクトは更新時に新しいパスを使うだけで済み、ディスクから追加したプロジェクトは新しいフォルダーの `package.json` を選び直します。
- `Mu3Library.Game.WatermelonGame` アセンブリは `Mu3Library.DI` の代わりに `Mu3Library.Foundation` を参照するようになりました（#527）。Base の `AudioManager` が実装する `IUpdatable` がそのアセンブリに移ったためです。そのため、DI の契約を `Mu3Library.Foundation` に置く Base 0.29.0 以降とだけコンパイルでき、`package.json` も Base を 0.25.0 ではなく 0.29.0 と記載します。Watermelon Game 0.7.0 は Base 0.29.0 とコンパイルできないため（`IUpdatable` に対するエラー CS0012）、Watermelon Game は Base と一緒に更新します。

### 削除
- **Watermelon Game** サンプルと、`package.json` の `samples` にあった項目を削除しました（#521）。すでにインポートしたサンプルはプロジェクトの `Assets/Samples` フォルダーにそのまま残ります。

## [notifications/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.notifications`（"Mu3 Library Notifications"）が、Base にあった `Mu3Library.Notifications` アセンブリを持つようになりました（#533）。`NotificationManager` は Android、iOS、エディターで Mobile Notifications パッケージの統合 `NotificationCenter` を包みます。このパッケージは Unity 6000.3 に同梱されるバージョンである `com.unity.mobile.notifications` 2.4.3 を依存パッケージとして宣言するため、パッケージマネージャーがそのパッケージを一緒にインストールし、ほかの Mu3Library パッケージは必要ありません。UniTask がインストールされていれば、これまでどおり `RequestPermissionAsync` と `GetLastRespondedNotificationAsync` を使えます。

## [inputsystem/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.inputsystem`（"Mu3 Library Input System"）が、Base にあった `InputSystemManager` と **InputSystem Data Exporter** ドロワーを持つようになりました（#535）。マネージャーは新しいアセンブリ `Mu3Library.InputSystem` に、ドロワーは新しいエディターアセンブリ `Mu3Library.InputSystem.Editor` にあります。このパッケージは Unity 6000.3 に同梱されるバージョンである `com.unity.inputsystem` 1.18.0 を依存パッケージとして宣言するため、パッケージマネージャーがそのパッケージを一緒にインストールします。このコードを除いた最初の Base である Base 0.29.0 も依存パッケージとして宣言しますが、Git URL でのインストールはこの依存を解決しないため、先に Base をインストールします。

## [localization/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.localization`（"Mu3 Library Localization"）が、Base にあった `LocalizationManager`、`Mu3Library.Localization.Data` の型、**Localization Data Exporter** と **Localization Character Collector** ドロワーを持つようになりました（#537）。マネージャーとデータ型は新しいアセンブリ `Mu3Library.Localization` に、ドロワーは新しいエディターアセンブリ `Mu3Library.Localization.Editor` にあります。このパッケージは `com.unity.localization` 1.5.8 と、マネージャーがその操作ハンドルを待つ `com.unity.addressables` 2.9.0（どちらも Unity 6000.3 に同梱されるバージョン）を依存パッケージとして宣言するため、パッケージマネージャーがそれらのパッケージを一緒にインストールします。このコードを除いた最初の Base である Base 0.29.0 も依存パッケージとして宣言しますが、Git URL でのインストールはこの依存を解決しないため、先に Base をインストールします。UniTask がインストールされていれば、これまでどおりマネージャーの非同期メソッドを使えます。

## [addressables/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.addressables`（"Mu3 Library Addressables"）が、Base にあった `AddressablesManager`、`Mu3Library.Addressable.Data` の型、**Addressable Group Data Exporter** ドロワーを持つようになりました（#539）。マネージャーとデータ型は新しいアセンブリ `Mu3Library.Addressables` に、ドロワーは新しいエディターアセンブリ `Mu3Library.Addressables.Editor` にあります。このパッケージは Unity 6000.3 に同梱されるバージョンである `com.unity.addressables` 2.9.0 を依存パッケージとして宣言するため、パッケージマネージャーがそのパッケージを一緒にインストールします。このコードを除いた最初の Base である Base 0.29.0 も依存パッケージとして宣言しますが、Git URL でのインストールはこの依存を解決しないため、先に Base をインストールします。UniTask がインストールされていれば、これまでどおりマネージャーの非同期メソッドを使えます。

## [di/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.di`（"Mu3 Library DI"）が、Base にあった `Mu3Library.DI` アセンブリ、つまり DI コンテナと `CoreBase`、`CoreRoot` を持ち、Base のエディターにあった link.xml プロセッサーと **DI Validator**、**Runtime Diagnostics** ドロワーも持つようになりました（#541）。プロセッサーとドロワーは新しいエディターアセンブリ `Mu3Library.DI.Editor` にあります。このコードを除いた最初の Base である Base 0.29.0 を依存パッケージとして宣言しますが、Git URL でのインストールはこの依存を解決しないため、先に Base をインストールします。UniTask がインストールされていれば、これまでどおりコアは UniTask で準備します。

## [steam/0.1.0] - 2026-11-20

### 追加
- 新しいパッケージ `com.github.doqltl179.mu3library.steam`（"Mu3 Library Steam"）が、Base の `Mu3Library.Multiplayer.Steam` にあった Steam マルチプレイバックエンド、つまり `SteamBackend`、`SteamBackendOptions`、`SteamLaunchArguments` を持つようになりました（#543）。アセンブリと名前空間は `Mu3Library.Steam.Multiplayer` になりました。Steamworks.NET は Git で配布されるため、このパッケージは依存パッケージとして宣言できず、これまでどおり先に Steamworks.NET 2025.164.1 以降をインストールします。Steamworks.NET がないとき、またはビルドターゲットがスタンドアロンプラットフォームでないとき、Unity はこのアセンブリをスキップし、アセンブリはこれまでどおりエディターと 64 ビットのスタンドアロンプレイヤーでのみコンパイルされます。このコードを除いた最初の Base である Base 0.29.0 を依存パッケージとして宣言しますが、Git URL でのインストールはこの依存を解決しないため、先に Base をインストールします。

## [base/0.28.0] - 2026-11-15

### 追加
- 新しいアセンブリ `Mu3Library.Multiplayer` を追加しました。プレイヤー 1 人の PC がホストになり、ほかのプレイヤーがロビーから参加するマルチプレイセッションを、自前のサーバーなしで作れます。`MultiplayerManager`（`IMultiplayerManager`、`IMultiplayerManagerEventBus`）はロビーの作成、検索、参加、退出を扱い、参加者一覧と準備状態を管理します。セッションルール（`SessionRules`: ホストを含む定員 1～16 人、最少開始人数、準備確認、ゲーム中の参加を許可するか）を守らせ、開始データとともにゲームを開始・終了します。キックしたプレイヤーはそのセッションが終わるまで再参加できず、ホストが抜けると全員のセッションが終わります。抜けるホストはロビーを抜ける前に接続を閉じます。ホストの接続がまだ開いているのにロビーが先にホストの退出を知らせた場合、クライアントはその接続が閉じるのを最大 1 秒待ちます。そのため、ホストが抜ける前に送った信頼性ありのメッセージが先にハンドラーに届き、セッションは接続が閉じたとき、閉じなければその 1 秒後に `MultiplayerReason.HostLeft` で終わります。Steam のロビーの知らせが接続の最後のデータより 1 秒を超えて先に届くことがあるかは確認していません。セッション中は、ロビーでもゲーム中でも、ホストがロビー検索の返すロビーデータ（絞り込みにも使われます）を変更でき（`SetLobbyData`、クライアントが試みると `MultiplayerReason.NotHost` で拒否されます）、全プレイヤーが `IMultiplayerManager.LobbyData` から読み取ります。各プレイヤーは選んだキャラクターなど自分の参加者データを設定し、全プレイヤーが `Participant.Data` から読み取ります（`SetParticipantData`、他のプレイヤーのデータは設定できません）。クライアントでの成功は、リクエストがホストに送られたことを意味し、自分の値はホストが結果を返してから変わります。クライアントは各リクエストを、ホストが適用するはずの形で自分の先のリクエストに照らして検査するため、成功したリクエストはすべてホストが受け入れます。ホストが両方の種類のデータを自分の接続で運ぶため、どちらのバックエンドでも全プレイヤーが変更を受け取り（`OnLobbyDataChanged`、`OnParticipantDataChanged`）、後から参加したプレイヤーはすでに設定されたデータを受け取ります。ホストは `DeleteLobbyData` でロビーデータのキーを削除でき、そのキーは Steam と両方のローカルバックエンドで、ロビー検索が返し絞り込みに使うデータからも消えます（クライアントが試みると `MultiplayerReason.NotHost` で拒否されます）。各プレイヤーは `DeleteParticipantData` で自分の参加者データのキーを削除し、クライアントはこれをデータのリクエストと同じようにホストへ送ります。Steam の検索は削除を少し遅れて反映し、フィルターは検索が返すデータよりさらに遅れて追いつきます。AppID 480 では、削除した値で絞り込むフィルターは約 1.4 秒以内にそのロビーを見つけなくなりました。全プレイヤーは同じイベントで削除を受け取り、`OnLobbyDataChanged` には null の値が、`OnParticipantDataChanged` には `Data` にそのキーがないプレイヤーが渡されます。削除したキーと値はサイズの上限に数えられなくなるため、キーを変えながら長く続くセッションは古いキーを削除して空きを作ります。ライブラリの `mu3.` キーは削除できず、存在しないキーを削除しても何も変わりません。`DeleteLobbyData` は大文字小文字を問わずキーを見つけ、ロビーデータでの綴りで通知します。ロビーデータのキーの大文字小文字を変えるには、先に削除します。`mu3.` で始まるキーは、Steam がロビーデータのキーを大文字小文字で区別しないため、大文字小文字を問わずライブラリ用に予約されています。同じ理由で、ロビーデータにすでにあるキーと大文字小文字だけが異なるキー（`Map` があるときの `map` など）は、ロビーの作成時も含めすべてのバックエンドで、もう一方のキーにまとめられることなく `MultiplayerReason.InvalidArgument` で拒否されます。検索が読む Steam のロビーは両方のキーに値を 1 つしか残さないため、2 つ目のキーを拒否することで、そのロビー、全プレイヤーの `LobbyData`、ローカルバックエンドが同じキーを持ちます。読み取りでは、すべてのバックエンドで Steam と同じく大文字小文字を問わずキーを見つけます。`LobbyData`、検索結果の `LobbyInfo.Data`、ロビー検索のフィルター、バックエンド自身の `IMultiplayerBackend.GetLobbyData` のいずれもそうです。キーは設定したときの綴りを保ちますが、Steam の検索は `Map` を `MAP` として返すように、別の大文字小文字で返すことがあります。文字列フィルターは、すべてのバックエンドで Steam と同じように値を比較し、AppID 480 の Steam の検索で 6 種類の比較すべてを確かめました。a から z は A から Z として扱うため、`desert` は `DESERT` と等しく、`_` は `A` と `a` のどちらよりも大きくなります。アクセント付きの文字や他の文字体系の文字を含むそれ以外の文字は、UTF-8 のテキストの並びと同じくコードポイントで比較します（`LobbySearchQuery.AddStringFilter`）。また、文字列フィルターは AppID 480 の Steam の検索と同じく、比較の種類を問わず、そのキーがないロビーを結果から除き、`SetLobbyData` は空の値で書いたキーを削除するため、そのキーを空の値で書いたロビーも除きます。そのため、`NotEqual` で `ranked` 以外のロビーを探しても、`Equal` で空の値を探しても、そのキーを書いていないロビーや空の値で書いたロビーは見つかりません。一方、数値フィルターは AppID 480 の Steam の検索と同じく、どのバックエンドでもロビーにないキーを 0 として読みます。そのため、`Equal`、`EqualOrLessThan`、`EqualOrGreaterThan` で 0 と比べると、そのキーを書いていないロビーや空の値で書いたロビーも見つかり、`NotEqual`、`LessThan`、`GreaterThan` で 0 と比べると見つかりません。数値フィルターは、整数でない値も AppID 480 の Steam の検索と同じく数値として読むため、そのような値のせいでロビーが除かれることはありません。先頭から空白を飛ばさずに読み、`+` か `-` が 1 つあればその後から、`0x` か `0X` が続けば 16 進数の数字を、`'` が続けば次の文字の UTF-8 の最初のバイトを符号付きのバイトとして、それ以外は 10 進数の数字を、ほかの文字が現れるまで読み、64 ビットであふれたら折り返して足した値の下位 32 ビットを使います。そのため、`12abc` は 12、`5.5` は 5、`abc` と ` 7` は 0、`0x10` は 16、`'A` は 65、`2147483648` は -2147483648 と読みます（`LobbySearchQuery.AddNumericFilter`）。文字列フィルターや数値フィルターは、キーが null または空なら、どのバックエンドでもロビーを除きません。Steam バックエンドはそのようなキーを Steam に渡さずに飛ばすため、ローカルバックエンドも飛ばします。そのため、ゲームがまだ選んでいないキーで作ったフィルターがあっても、残りの条件で見つかるロビーはすべて見つかります（`LobbySearchQuery.AddNumericFilter` も同じです）。`SetLobbyData` に空の値を渡すと `DeleteLobbyData` と同じくそのキーを削除し（すべてのプレイヤーに null の値で通知され、上限からも外れます）、`LobbyCreateOptions.Data` に空の値で入れたキーは作成するロビーに入れないため、どのバックエンドのロビーにも空の値のキーは残りません。AppID 480 の Steam のロビーは、すでに持つキーに空の値を書くとそのキーを空の値のまま残して検索結果に返し、空の値を探すフィルターにも一致しましたが、持たないキーに空の値を書いてもキーを作りませんでした。そのため、空の値をそのまま書くと `IMultiplayerManager.LobbyData` と検索が異なるキーを持つことになります。`IMultiplayerBackend` から直接呼ぶと、ローカルバックエンドも空の値や null の値をその Steam のロビーと同じように扱います。`SetLobbyData` はロビーが持たないキーは作らずに true を返し、すでに持つキーは空の値のまま残します。`CreateLobby` も項目ごとに同じように書くため、空の値の項目はキーを作りません。`GetLobbyData` は Steam バックエンドと同じく空の値で残ったキーに null を返しますが、検索結果にはそのキーが空の値で返ります。文字列フィルターはその値を空の文字列として比較し（`Equal` で空の値を探しても、`NotEqual` で `x` 以外のロビーを探しても、そのロビーが見つかります）、数値フィルターは 0 として読みます。AppID 480 の Steam の検索も同じでした。`DeleteLobbyData` は Steam と同じく、ロビーが持たないキーに false を返します。キーは最大 `MultiplayerLimits.MaxDataKeyLength`（64）文字で、キーや値には、Steam が文字列を終端する NUL 文字や、UTF-8 では表せない対のない UTF-16 サロゲートを含められません。ロビーデータと各プレイヤーのデータは、UTF-8 のキーと値の合計がそれぞれ最大 `MultiplayerLimits.MaxLobbyDataSize`（4 KiB）、`MultiplayerLimits.MaxParticipantDataSize`（2 KiB）です。これらのルールはロビー作成時に渡すデータにも適用され、ルール違反は `MultiplayerReason.InvalidArgument` で、データが多すぎる場合は `MultiplayerReason.MessageTooLarge` で拒否されます。マネージャーは、ロビーに書くほかのテキストや検索に使うテキストでも、同じ文字を `MultiplayerReason.InvalidArgument` で拒否します。ロビー名（`LobbyCreateOptions.Name`）、ゲーム ID（`Initialize` を呼ぶときの `MultiplayerConfig.GameId`）、検索フィルター（`SearchLobbies`）のキーと文字列の値です。Steam はそのようなテキストを NUL で切るため（AppID 480 でロビー名とゲーム ID がそう切られました）、ロビーが別の名前を見せたり別のゲームを指したりして、ゲームが自分のロビーを一つも見つけられなくなるからです。`IMultiplayerBackend` から直接書いたロビーデータのキーと値や検索フィルターに対のないサロゲートがあると、どのバックエンドも UTF-8 が Steam へ運ぶときと同じくそれを U+FFFD として受け取ります。そのため、ロビーのオーナーを含む全プレイヤーで `GetLobbyData`、検索結果のデータ、フィルターがその位置を U+FFFD として読み、そのようなサロゲートだけが異なるキーは同じキーになります。また、どのバックエンドもそのようなテキストを最初の NUL の前までしか受け取りません。Steamworks.NET がテキストを C 文字列として Steam に渡し、AppID 480 の Steam もそう受け取ったからです。そのため、NUL の後だけが異なるキーは同じキーになり、NUL で始まるキーはキーを作らず、ローカルバックエンドは Steam と同じくその書き込みに true を返します（`IMultiplayerBackend.SetLobbyData`）。参加者一覧は `MultiplayerLimits.MaxPlayerNameLength`（64 文字）より長いプレイヤー名を 64 文字に切り、64 文字目と 65 文字目が絵文字などのサロゲートペアであれば 63 文字に切って、ペアの片方を残しません。クライアントも、ホストのパケットに含まれるより長い名前を、受け取った時点で同じように切ります。ローカルバックエンドは、Steam の名前が UTF-8 で届くのと同じく、作成時に受け取ったプレイヤー名の対のないサロゲートをそれぞれ U+FFFD として受け取ります。ホストの参加者一覧も、どのバックエンドが返した名前（`IMultiplayerBackend.GetPlayerName`）でも同じように受け取ります。ホストのパケットがその名前をそのようにクライアントへ運ぶためです。そのため、ホスト自身の参加者一覧を含め、全プレイヤーが各名前を同じ文字列として読みます。ロビーでは、`SendChat` がホストを経由してセッションの全プレイヤーにテキストメッセージを送ります。ホストはメッセージが届いた接続から送信者を決め、送信者を含む全プレイヤーが `OnChatReceived` でメッセージを受け取り、順序はホストがメッセージを渡した順のままです。UTF-8 のバイト数で Steam のロビーチャット上限である 4 KB（`MultiplayerLimits.MaxChatMessageSize`）より長いメッセージは `MultiplayerReason.MessageTooLarge` で拒否され、誰にも届きません。これは `MultiplayerConfig.MaxMessageSize` の値によらず同じです。その値はゲームメッセージだけを制限するためです。入力欄が絵文字を半分で切った場合のように対のない UTF-16 サロゲートを含むテキストは、修正して送るのではなく `MultiplayerReason.InvalidArgument` で拒否されます。UTF-8 ではこれが置換文字として運ばれるため、クライアントがホスト自身のハンドラーとは異なるテキストを受け取ることになるからで、ロビーデータや参加者データがそのようなテキストを拒否するのと同じく拒否することで、そのテキストが書いたとおりには届かないことをゲームが知ることができます。ホストは各クライアントが送る量を制限できます。`SessionRules.MaxMessagesPerSecond` と `SessionRules.MaxBytesPerSecond`（既定値 0 は制限なし）は、クライアントが参加した後に送るすべてのパケット、つまりゲームメッセージ、チャットメッセージ、準備の変更、ロード報告、削除を含む参加者データのリクエスト、そして接続や再参加のときに送る hello を、ヘッダーも含めて 1 秒の区間ごとに数えます。この区間とキックまでの回数はセッションの間ずっとアカウントに属するため、再接続しても、抜けて参加し直しても、新しい区間や新しい回数からは始まりません。ホストは制限を超えたゲームメッセージやチャットメッセージを、処理や中継の前に破棄し、クライアントごとに 1 秒に最大 1 回、ホストで `OnRateLimitExceeded` を発生させます。制限を超えた準備の変更、ロード報告、参加者データのリクエストも数えて通知されますが、待たされます。クライアントがデータのリクエストを、それまでに送ったすべてのリクエストに照らして検査するため、ホストはそうしたリクエストを、届いた順に、後の区間に余裕ができ次第適用します。それらのうち 1 つでも待っているあいだは、区間に余裕があっても、ホストはそのクライアントのゲームメッセージ（信頼性ありのものを含む）とチャットメッセージを破棄して制限超過として数えます。先に送ったリクエストをどれも追い越させないためです。制限を超えた hello も余裕ができるまで待たされます。待っているリクエストが `MultiplayerLimits.MaxDelayedRequests`（64）件を超えたクライアントは、キック時間がなくても `MultiplayerReason.RateLimited` で切断されますが、再参加はできます。待っているリクエスト 1 件は、データの 1 エントリが持てる大きさを超えません。ホストがそれより大きいキーや値を届いた時点で拒否するためです。接続が切れた時点でなお待っていたリクエストは一緒に失われます。`SessionRules.RateLimitKickSeconds` を指定すると、ホストはその時間のあいだ毎区間で制限を超え続けたクライアントを `MultiplayerReason.RateLimited` でキックし、そのアカウントはセッションに再参加できません。ホスト自身の送信は制限されません。ゲーム中に接続が切れたクライアントは、`SessionRules.ReconnectReservationSeconds`（既定 60 秒、0 だとすぐに空ける）のあいだ枠を保持します。その間、ホストとほかのプレイヤーは `OnParticipantDisconnected` を受け取り、`Participant.IsConnected` が false になり、その枠は定員の変更も含めて定員に数えられ続け、`SessionRules.MinPlayersToStart` にも数えられ、ほかのアカウントが使える空き枠ではありません。そのプレイヤー 1 人だけ宛てのメッセージは `MultiplayerReason.ConnectionLost` で拒否され、複数宛てのメッセージはほかの宛先にだけ届きます。より短い予約時間を持つ新しいルールは、そのとき保持されていた枠を最大でその時間までに短縮します。そのプレイヤー自身の状態は新しい `SessionState.Reconnecting` になります。この状態では、ライブラリが 1 秒に 1 回ホストへ再接続を試み、`Send`、`SendChat`、`SetParticipantData`、`DeleteParticipantData`、`ReportLoaded` は `MultiplayerReason.ConnectionLost` で拒否されます。この状態では、`MultiplayerConfig.ReconnectTimeoutSeconds`（既定 10 秒で、応答しない接続が切れたと判定されるまでの時間と同じです。0 だとすぐにセッションを終えます）のあいだ、予約時間のほうが短ければ予約時間のあいだ試み、どちらもプレイヤーが切断に気づいてから数えます。自分の試行時間が先に尽きると `MultiplayerReason.HostLeft` で終わり、予約時間が先に尽きるか、ホストがもう枠を保持していないときに `MultiplayerReason.ConnectionLost` で終わり、キックの後にホストが拒否した場合はホストの理由で終わり、ロビーにホストがいなくなったと表示された時点で `MultiplayerReason.HostLeft` で終わります。ロビーが別のメンバーに移った場合や、このプレイヤーはなお載せているのにホストはもう載せていない場合です。クライアントは、ホスト自身のネットワークや電源が落ちたことと自分の切断を区別できないため、ホストの予約とは別に決めた自分の試行時間が過ぎると、応答しないホストに対するのと同じようにセッションを終え、予約時間いっぱいは待ちません。それでもホストは予約時間まで枠を保持します。間に合って戻れば、参加者データと準備・途中参加のフラグを含めて同じ枠が復元され、戻ったプレイヤーを含む全プレイヤーで `OnParticipantReconnected` が発生します。戻ったプレイヤーは、そのときホストが持つ参加者一覧、ルール、ロビーデータ、開始データを受け取り、離れている間に変わったことについてのイベントは受け取りません。枠はゲームより長く残るため、その間にゲームが終わっていた、または別のゲームが始まっていた場合は、先に `OnReturnedToLobby` または `OnGameStarted` を受け取ります。離れている間に送られたものは受け取れず、メッセージ数は引き続き数えられます。予約中に同じアカウントがクラッシュ後のようにゲームを起動し直して再び参加した場合も、`DuplicateAccount` で拒否されるのではなく自分の枠に戻ります。途中参加を拒否するゲームのロビーが `MultiplayerReason.GameInProgress` で入室を拒否すると（`mu3.closed` でわかります）、`JoinLobby` はロビーに入らずに、ロビーデータが示すホストへ接続します。Steam は途中参加を受け入れる進行中のゲームの招待のみ・フレンドのみのロビーでも、招待のないプレイヤーを同じ理由で拒否しますが、その拒否はそのまま返します。ホストは枠を残しているアカウントだけを迎え入れ、通信断から戻ったプレイヤーと同じようにそのアカウントのためにロビーを開け、公開でないロビーには招待します。ほかのアカウントはロビーに入るのを待たずにすぐ `GameInProgress` で、キックされたアカウントは `MultiplayerReason.Banned` で拒否します。ホストが古い接続の切断に気づくまでは、起動し直したほうを `DuplicateAccount` で拒否します。このためバックエンドは、`GameInProgress` で拒否したロビーのデータをプレイヤーが読めるようにします。Steam バックエンドは拒否に答える前にそのデータを Steam に要求するため（`RequestLobbyData`）、検索で見つけていないロビーでもゲーム中であることを見分け、マシン全体のローカルネットワークはフォルダーに載っていたデータを覚えておきます。参加を拒否するロビーのデータを Steam がロビーの外のプレイヤーに渡すかは、2 つのアカウントでは確かめていません。間に合って戻らなかったプレイヤーは `MultiplayerReason.ConnectionLost` で抜け、自分で抜けた、またはキックされたプレイヤーは枠を保持せず、離れている間のキックは復帰を禁じます。再接続中に抜けたプレイヤーの枠は、試行の 1 つがすでにホストに届いていた場合にだけすぐに空きます。そうでなければホストは知りようがないため、予約時間が尽きたときに空けます。シミュレートした通信断がロビーに影響しないローカルバックエンドでは、クライアントが切り離されている間、またはすでに再接続中に、ホストがゲーム中にクラッシュするか抜けると、ロビーを通じて `HostLeft` で終わります。Steam のロビーが同じように伝えるかは確認していません。Steam での通信断はプレイヤーのロビーメンバーシップを失わせることがあるため、プレイヤーがロビーから外れている間にホストがいなくなると、その試行は自分の試行時間が尽きるまで終わりません。枠に戻ったプレイヤーは、その後 `MultiplayerConfig.JoinTimeoutSeconds` のあいだ自分のロビーメンバーシップを見守り、ロビーが自分をメンバーに載せていないたびに 1 秒に 1 回同じロビーに入り直します。ホストはそのプレイヤーを迎え入れる前にロビーを開けて招待し、ロビーがそのプレイヤーを載せていない間はロビーを開けておきます。途中参加を拒否するゲームでも同じです。また、公開でないロビーにはそのプレイヤーを 1 回招待します。Steam は招待のみ・フレンドのみのロビーにプレイヤーを招待でしか入れないためです。こうして開いている間も、ライブラリのロビー検索はそのセッションを結果から除きます。ホストは予約済みのロビーデータキー `mu3.closed` を、途中参加を拒否するゲームの開始から終了まで `1` に、それ以外は `0` にしておき、検索はこの値が `0` のロビーだけを残すためです。そのため、バックエンドで直接作ったロビーのようにこのキーがないロビーも検索されません（Steam の文字列フィルターはキーのないロビーをどの比較でも除くため、Steam の検索ではそうしたロビーを残せません）。Steam 自体の検索やフレンドリストにはロビーが再び表示されることがあり、ホストはその間に接続してきたほかのアカウントを引き続き `MultiplayerReason.GameInProgress` で拒否します。拒否はすべて再試行し、Steam が入れないロビーに対して返す `MultiplayerReason.LobbyNotFound` も同じです。`MultiplayerReason.Banned` だけはすぐに止めます。ロビーに入り直せなかったプレイヤーはホストの接続でプレイを続け、ゲームは新しい `IMultiplayerManagerEventBus.OnLobbyRejoinFailed` を 1 回、ロビーの最後の応答（たとえば `MultiplayerReason.SessionFull`）とともに受け取り、応答がなければ `MultiplayerReason.Timeout` とともに受け取ります。入り直したロビーが別のメンバーに移っていれば、ホストが抜けたときと同じようにセッションを終えます。マシン全体のネットワークでは、以前ロビーで見つけたプレイヤーを最後に見つけた場所で探すため、Steam がアカウントでプレイヤーにたどり着くのと同じように、ロビーから外れたクライアントもホストに届きます。ゲームが始まると、各プレイヤーは、たとえばシーンのロードが終わった後に `ReportLoaded` でプレイの準備ができたことを報告し、全プレイヤーがこれを `Participant.IsLoaded` から読み取り、`OnParticipantChanged` で受け取ります。ホストは、ゲーム開始時にいたすべてのプレイヤー（枠を保持したまま離れているプレイヤーを含む）を待ち、全員が報告すると `OnAllPlayersLoaded` を、`SessionRules.LoadTimeoutSeconds`（既定 60 秒、0 だと制限なしで待つ）が先に過ぎると、報告しなかったプレイヤーを参加者一覧の順に並べた `OnLoadTimedOut` を受け取ります。抜けた、キックされた、または間に合って戻らなかったプレイヤーはもう待たれず、進行中のゲームに参加したプレイヤーは待たれませんが報告はでき、ロビーに戻るとどちらのイベントもなく待機が終わり、すべてのフラグがクリアされます。接続が切れる前に報告したプレイヤーは、同じゲームに戻ってもロード済みのままで、通信断で失われた報告は自動的に再送されます。同じアカウントがゲームを起動し直して枠を取り戻した場合はロードし直しになるため、そのフラグはクリアされ、ゲームがそのプレイヤーとともに始まっていたなら、ホストは再びそのプレイヤーを待ちます。ロビーと接続は `IMultiplayerBackend` が提供します。`LocalNetwork` 上の `LocalBackend` はテスト用に 1 つのプロセス内で複数のプレイヤーを動かし、後述の `SteamBackend` は Steam でプレイします。すべての失敗とセッション終了には `MultiplayerReason` が付きます。`TryGetConnectionQuality(player, out ConnectionQuality)` は、バックエンドが測定したとおりに、このプレイヤーがほかのプレイヤーと結んでいる接続の状態を返します。往復の ping（ミリ秒）、このプレイヤーへ向かうパケットのうち失われた割合、毎秒の送信・受信バイト数です。ホストはクライアントごとに接続を持ちますが、クライアントが送るものはすべてホストを経由するため、クライアントはホストとの接続だけを持ちます。そのため、クライアントがほかのクライアントについて、プレイヤーが自分自身について、またはセッション外のプレイヤーについて尋ねると false が返ります。`TryGetParticipantPing(player, out int)` は、ホストが測ったホストとセッションの各プレイヤーの間の往復時間を全プレイヤーに伝えるため、ゲームは全参加者の ping をスコアボードに表示できます。ホストはバックエンドが測った値で応答し、`MultiplayerLimits.PingReportIntervalSeconds`（1 秒）ごとに、2 バイトにクライアントごとに 10 バイトを加えた信頼性なしのパケット 1 つでクライアントに伝えます。16 人のセッションでは、バックエンド自身のヘッダーを除いてクライアントごとに毎秒 152 バイト、ホストから毎秒 2,280 バイトです。この値は `TryGetConnectionQuality` とは別のものです。クライアントはここで自分自身を、ホストが測った自分の接続の値として読み、接続を持たないほかのクライアントも読めます。ホスト自身の値は 0 で、セッション外のプレイヤー、ホストが枠を保持している間に離れているプレイヤー、そしてクライアントではまだどの報告にも含まれていないプレイヤーについては false が返ります。クライアントは割り当てなしで読み取れます。プレイモードでは、エディターウィンドウ **Mu3Library > Windows > Multiplayer Debugger** が、`CoreRoot` 配下のコアがシングルトンとして保持するすべてのマネージャーを、Runtime Diagnostics のドロワーがサービスを見つける方法と同じように見つけて表示します。セッションの状態（`Reconnecting` を含む）、ロビー、ホスト・準備・途中参加・離れている・ロード済みのフラグ、ホストが測った各プレイヤーの ping（`TryGetParticipantPing`。クライアントでもすべてのプレイヤーの ping を表示します）、このプレイヤーから各プレイヤーへの自分の接続の品質を並べたプレイヤー一覧、そして送信数と受信数、ウィンドウが前回確認してからの毎秒の数を並べたメッセージの種類を表示し、半秒ごとに読み直します。`LoadAvatar(player, AvatarSize, callback)` は、プレイヤーのアバターを小・中・大のいずれかのサイズで、`AvatarResult` に入った `Texture2D` として取得します。このプレイヤー自身のアバター、セッションのほかのプレイヤーのアバター、または検索で見つかったロビーのホストのように、バックエンドが知ることのできるほかのアカウントのアバターです。マネージャーがすでにそのアバターを保持していればすぐに応答し、そうでなければバックエンドが画像を取得してから `Update` の中で応答します。失敗した場合は null のテクスチャと理由で応答し、アバターを持たないローカルバックエンドは新しい `MultiplayerReason.NotSupported` で応答します。マネージャーは渡したすべてのテクスチャを所有するため、ゲームはどれも破棄してはいけません。同じプレイヤーとサイズをもう一度要求すると同じテクスチャで応答し、ロード中に出された要求は 1 つの応答を共有し、失敗した要求は次回また試みられます。プレイヤーが新しい画像を選んだときに Steam が知らせるように、バックエンドがプレイヤーのアバターが変わったと知らせると、マネージャーはそのプレイヤーについて保持しているすべてのサイズを読み直し、新しい画像を同じテクスチャに描き込むため、ゲームが表示しているテクスチャも一緒に変わります。続いて、プレイヤー、サイズ、そのテクスチャとともに `OnAvatarChanged` を発生させます。画像が変わっていなければ何も発生させません。同じ通知は、Steam が知らなかったアカウントに最初に渡す既定の画像も置き換えます。変更後の読み直しが失敗すると、バックエンドが使える間は失敗のたびに 1 秒後、最大 3 回まで読み直すため、1 回の失敗でその既定の画像が残ることはありません。最後の試みまで失敗すると、マネージャーは警告を 1 回残し、テクスチャはバックエンドが次の変更を知らせるまで表示していた画像のままです。続けて届いた 2 つの通知のように読み直しが重なると、テクスチャはそのうち画像を取得できた最も後の読み直しの画像を受け取ります。そのため、後の読み直しが失敗しても前の読み直しが取得した新しい画像は捨てられず、後の読み直しより遅れて応答した前の読み直しは何も変えません。バックエンドは `IMultiplayerBackendListener.OnAvatarChanged` で変更を知らせます。ほかのプレイヤーがセッションにいる間に届いたそのプレイヤーのアバターは、そのプレイヤーがそれ以前に抜けていても、セッションが終わるまで保持されます。マネージャーは Offline への変更が発生する前に Unity へ破棄を依頼し、プレイモードでは Unity がそのフレームの終わりに破棄します。それ以外のアバター、つまりプレイヤーが抜けた後に届いたものと、このプレイヤー自身のものは、ゲームが先に解放しなければマネージャーの破棄時に破棄されます。`ReleaseAvatar(player)` はプレイヤーが誰であってもそのプレイヤーのアバターをすべてのサイズで破棄し、`ReleaseAvatars()` はこのプレイヤー自身のアバターと、いまセッションにいるプレイヤーのアバターを除くすべてのアバター、たとえばロビー一覧に表示したホストのアバターを破棄します。解放したテクスチャはゲームがまだ表示していても破棄され、プレイモードではそのフレームの終わりに破棄されます。もう一度要求すると、アバターを読み直して新しいテクスチャで応答します。マネージャーは独自の上限を設けません。上限は、ゲームがまだ表示しているテクスチャを破棄してしまうためです。大サイズのアバター 1 つは GPU で約 135 KB、メモリでも同じだけを使います。同じアバターに対する複数のコールバックのうち 1 つがセッションを終わらせたか、そのアバターを解放した場合、マネージャーはその後のコールバックのためにアバターを要求し直すため、破棄中のテクスチャを受け取るものはありません。バックエンドがもう使えない間は、マネージャーが保持していないアバターの要求にすぐに応答します。理由は、Steam をもう使えない Steam バックエンドならそのときのロビーの要求と同じく `MultiplayerReason.SteamNotRunning`、マネージャーより先に破棄されたバックエンドのようなその他のバックエンドなら `MultiplayerReason.BackendError` です。そのときバックエンドを待っていた要求も、遅くとも次の要求か次の `Update` で同じ理由で応答するため、マネージャーが破棄されるまで保持されるコールバックはありません。Steam バックエンドも、Steam がなくなったときにまだ持っていた要求に `MultiplayerReason.SteamNotRunning` で応答するため、この理由で Steam の起動を案内するゲームはアバターでもその理由を受け取ります。バックエンドは `IMultiplayerBackend.LoadAvatar` で画像を最上段の行から下へ並ぶ RGBA32 ピクセル（`BackendAvatar`）として読み取り、マネージャーがテクスチャ用に上下を正しい向きに直します。セッション内、つまり `CreateLobby` または `JoinLobby` 以降は、`SetPresenceStatus(text)` がプラットフォームのプレゼンスにプレイヤーのステータステキストを設定します。Steam のフレンドリストは、これをゲームが定義し、後述の `SteamBackendOptions.PresenceDisplayToken` に指定する `steam_display` トークンを通じてのみ表示します。null または空文字列は削除し、UTF-8 で `MultiplayerLimits.MaxPresenceStatusSize`（255）バイトを超えるテキストは `MultiplayerReason.MessageTooLarge`、NUL 文字や対のない UTF-16 サロゲートを含むテキストは `MultiplayerReason.InvalidArgument`、セッション外での呼び出しは `MultiplayerReason.InvalidState` で応答します。呼び出さなくても、マネージャーはプレイヤーがどのセッションにいて何人いるか（ホストが枠を保持しているプレイヤーを含む）をプラットフォームに伝え、プラットフォームが 1 つのセッションのプレイヤーを 1 つのグループとして表示できるようにします。Steam では `steam_player_group` でそうします。ロビーまたはゲームから、遅れて参加したプレイヤーにも、`Reconnecting` の間も同様です。セッションが理由を問わず終わるか、マネージャーが破棄されると、マネージャーは Offline への変更が発生する前にステータスとグループを削除するため、すべてのセッションはステータスなしで始まります。プラットフォームがその削除を拒否した場合、マネージャーはバックエンドが使える間、次の `Update` で、その後は 1 秒ごとに要求し直し、プラットフォームが受け入れるか新しいセッションが別の内容を表示するまで続け、拒否はログに一度だけ記録し、もう使えないバックエンドの場合は記録しません。バックエンドは `IMultiplayerBackend.SetPresence` でこれらを表示し、ローカルバックエンドは何も表示せずに成功します。要件は `docs/specs/steam-player-hosted-multiplayer.md` にあります。
- `MultiplayerManager` が実装する `IMultiplayerMessenger` で、セッションの参加者同士がゲームメッセージをやり取りします。ホスト、特定のプレイヤー、全員、送信者を除く全員、特定のプレイヤーを除く全員に、信頼性ありまたは信頼性なしで送れます。すべてのメッセージはホストを経由します。ホストはメッセージが届いた接続から送信者を決め、メッセージの種類ごとの `MessagePolicy`（`HostOnly`、`NoClientRelay`）を守らせます。送信したプレイヤー自身宛てのコピーは `Send` が戻る前に処理されます。`MultiplayerConfig.MaxMessageSize` が内容のサイズを制限し（既定 64 KiB）、それより大きいメッセージは `MultiplayerReason.MessageTooLarge` で拒否されます。ホストの上限のほうが小さい場合、クライアントはホストの上限に従います。送信バッファーがいっぱいになるなどの理由で信頼性ありのメッセージが届かないプレイヤーは、メッセージを取りこぼしたまま残るのではなく、`MultiplayerReason.ConnectionLost` でセッションから外れます。セッションを変える要求は、終わったときにセッションがまだ続いていて、変更とその要求のイベントがすべて反映されている場合にだけ成功を返します。要求の途中でイベントハンドラーがセッションを終えるか、終えて別のセッションを始めると、要求は `CreateLobby` と `JoinLobby` がコールバックに応答するのと同じく、セッションが終わった理由を返します。たとえばハンドラーが `Leave` した場合は `MultiplayerReason.LeftNormally` です。要求自身のイベントのハンドラー（たとえば `StartGame` の InGame への変更）でも、要求のメッセージが届かずにホストが外したプレイヤーのイベントのハンドラーでも同じです。そのようにプレイヤーを外した後は、要求は状態を変えず、自身のイベントも発生させません。`StartGame` は状態を InGame に変えず `OnGameStarted` も発生させず、`EndGame` はロビーに戻らず、`UpdateRules`、`Kick`、`SetLobbyData`、`DeleteLobbyData` とホスト自身の `SetReady`、`ReportLoaded`、`SendChat`、`SetParticipantData`、`DeleteParticipantData` は自身のイベントを発生させず、ホストの `Send` は自身のハンドラーにコピーを渡しません。ホストが受け入れていた参加は `OnParticipantJoined` を、反映していたクライアントの準備状態は `OnParticipantChanged` を発生させません。以前は、これらの要求は成功を返し、`StartGame` は Offline になったばかりのセッションを InGame に変えることがありました。ゲームのプロトコルバージョンが同じでも、ライブラリがやり取りするパケットの形式が異なるプレイヤー同士は `MultiplayerReason.VersionMismatch` で互いを拒否します。ホストは hello でライブラリの形式のバージョンを先に読み取り、異なれば残りを読み取る前に拒否するため、別のバージョンが異なる配置で書いた hello も、ハンドシェイクがタイムアウトするまで形式の誤ったものとして破棄されるのではなく拒否されます。すべてのパケットは、含む文字列をゲーム ID、プレイヤー名、データのキーと値、チャットメッセージのようにその種類の最大の長さまでしか読み取らないため、それより長い文字列はデコードする前に形式の誤ったものとして破棄されます。クライアントは、ホストのウェルカムパケットとゲーム開始パケットに含まれる開始データを、`StartGame` が受け付ける最大サイズである `MultiplayerLimits.MaxStartDataSize`（64 KiB）までしか読み取らず、それより大きいものはコピーする前に形式の誤ったものとして破棄します。また、パケットからはロビーデータと参加者データのエントリーを、パケットの残りのバイトが収められる数（エントリーごとに最低 8 バイト）までしか受け取らないため、数千個のエントリーを示す短いパケットは、そのエントリーのための領域を確保する前に形式の誤ったものとして破棄されます。さらに、参加者一覧が `MultiplayerLimits.MaxCapacity` より大きいウェルカムパケットと、満員の参加者一覧に参加するパケット、そしてロビーデータが `MultiplayerLimits.MaxLobbyDataSize` を、1 人のプレイヤーのデータが `MultiplayerLimits.MaxParticipantDataSize` を UTF-8 のキーと値の合計で超えることになるウェルカムパケット、参加パケット、データ変更パケットも、形式の誤ったものとして破棄します。データの変更は、ホストが自分のデータを数えるのと同じ方法でクライアントが持つデータに加えて数えるため、チェックを省くホストでもクライアントの参加者一覧やデータを際限なく増やすことはできません。ホストはまだ受け入れていない 1 つのアカウントの接続を最大 `MultiplayerLimits.MaxPendingConnectionsPerAccount`（2）個までしか保持せず、それを超える接続は、ハンドシェイクがタイムアウトした接続と同じく `MultiplayerReason.Timeout` ですぐに閉じるため、戻ってくるプレイヤーは再試行します。Steam のリレーがアドレスを隠すため、アドレスではなくアカウント単位で数えます。 `MessageWriter` は内容の数値（`byte` から `ulong` まで、`float`、`double`）、`bool`、文字列、バイト列、`Vector2`、`Vector3`、`Quaternion`、`Color` を再利用するバッファーに書き込み、`MessageReader` が同じ順序で読み戻します。数値はリトルエンディアンで、浮動小数点の値は、負のゼロ、NaN のペイロード、非正規化数を含めビットのまま伝わるため、全プレイヤーが書き込まれた値をそのまま読み取ります。唯一の例外はシグナリングの `float` NaN です。エディターが使う Mono ランタイムは、これを書き込む前と `ReadFloat` が読み取るときの両方でクワイエット NaN に変えることがあり、ランタイムの異なるプレイヤー同士ではそのビットが違って読み取られることがあります。このようなビットを正確に保つには、`WriteInt` または `WriteUInt` で書き込み、`ReadInt` または `ReadUInt` で読み取ります。再利用する Writer のバッファーが一度大きくなれば、書き込みは割り当てを行わず、読み取りは返す文字列と配列だけを割り当てます。ランタイムが作れる最大のバイト配列を超えて大きくなる Writer は、数値、文字列、バイト列を書き込む前に `InvalidOperationException` を投げるため、`Length` は変わりません。内容が途中で終わっている、または不正な長さを含む場合は `FormatException` が発生します。マネージャーはハンドラーが投げた例外を捕捉して次のメッセージの処理を続け、そのメッセージの種類のハンドラーがその例外の種類をセッション内で初めて投げたときだけログに記録します。`MessageReader` が投げる `FormatException` は、送信側がハンドラーの読み取るものとは異なる内容を書き込んだもので、何が誤っているかはメッセージが示すため、スタックトレースのない警告として記録し、それ以外の例外は、ゲーム自身のコードの `FormatException` も含めて `Debug.LogException` で記録します。破棄したパケット（形式の誤ったパケットや、接続のハンドシェイクが終わる前に届いたパケットなど）と破棄したメッセージについての警告も同様に、セッション内でパケットの種類またはメッセージの種類と理由ごとに 1 回だけ記録し（パケットの種類を表さないバイトはすべて 1 つの種類として数えます）、このような原因が 32 種類に達するとセッションが終わるまで破棄の警告をそれ以上記録しないため、不正なパケットを大量に送るプレイヤー 1 人がほかのプレイヤーのログを埋め尽くすことはありません。クライアントは、ウェルカムパケットより先に届いた信頼性なしのパケット、つまり ping の報告と、ホストが信頼性なしで送ったゲームメッセージを、警告なしで破棄します。信頼性なしのパケットは信頼性ありのウェルカムパケットと順序を保たないため、損失の後にネットワークが再送するウェルカムパケットを追い越すことがあるからで、ウェルカムパケットより先に届いた信頼性ありのパケットは、これまでどおり誤動作するホストとして警告します。ハンドラーの例外は、登録された種類しかハンドラーに届かないため、この 32 種類とは別に数えます。そのため、不正なパケットをどれだけ送られてもハンドラーの例外が埋もれることはありません。マネージャーのイベント（`IMultiplayerManagerEventBus`）は、ハンドラーを購読した順に 1 つずつ個別に呼び出し、ハンドラーの例外を同じ方法で捕捉します。例外を投げたハンドラーの後のハンドラーもそのイベントを受け取るため、あるシステムのハンドラーのバグがほかのシステムへのイベントを妨げることはなく、セッションとその後のイベントは続き、その例外は、そのイベントのハンドラーがその例外の種類をセッション内で初めて投げたときだけ `Debug.LogException` で記録します。多くのイベントは両方から発生するため、ほかのプレイヤーのパケットが起こしたイベントとこのプレイヤー自身の呼び出しが起こしたイベントを区別せず、バグのあるハンドラーがほかのプレイヤーのチャットの大量送信をログの大量出力に変えることはありません。セッションを終える Offline への遷移とセッションの間のイベントはそのセッションに含めて数え、`CreateLobby` や `JoinLobby` のコールバックのように、このプレイヤー自身の呼び出しに答えるコールバックは、これまでどおりすべての例外を記録します。購読と購読の解除のたびにイベントのハンドラーの一覧をコピーするため、イベントを発生させるときは割り当てが発生しません。`GetMessageCounts` は、登録されたメッセージの種類ごとに `MessageCounts` を 1 つずつリストに格納します。それぞれ、このプレイヤーが送った当該の種類のメッセージ数（成功した `Send` ごとに 1 回数えます）と、ほかのプレイヤーがこのプレイヤー宛てに送って到着した数です。到着数には、自分自身のコピー、破棄したメッセージ、ホストがクライアント間で中継しただけのメッセージは含まれません。カウントは種類を登録してから登録を解除するまで保持され、余裕のあるリストに読み出すと割り当ては発生しません。
- [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) をインストールすると（`MU3LIBRARY_STEAMWORKS_SUPPORT`）、新しいアセンブリ `Mu3Library.Multiplayer.Steam` の `SteamBackend` で Steam 上のセッションを動かせます。セッションの作成・検索・参加には Steam ロビーを、接続には Steam ネットワーキングソケットを使います。接続は `SteamBackendOptions.AllowDirectConnections` を有効にしない限り Valve のリレーだけを経由するよう設定し、プレイヤー同士が IP アドレスを知ることができないようにします。Steamworks.NET 2025.164.1 以降が必要です。`SteamBackend.TryCreate` は、ゲームがまだ Steam を開始していないときだけ `SteamBackendOptions.AppId` で Steam を開始し、その場合に限り破棄時に Steam を終了します。`SteamBackend.CreateOrFallback` は、エディターで Steam を開始できず `SteamBackendOptions.EditorFallbackNetwork` が設定されている場合、代わりに `LocalBackend` を返します。ランタイムが読み込めない、または関数が欠けている Steam のネイティブライブラリも、Steam を開始できない場合として扱います。ランタイムによって `DllNotFoundException`、`EntryPointNotFoundException`、`BadImageFormatException` のどれを投げても、`TryCreate` は例外を投げずに警告として記録し、ライブラリがないときにすでに返していた理由である `MultiplayerReason.SteamNotRunning` を返すため、このときもエディターは代わりに `LocalBackend` を使います。読み込めても `SteamAPI.InitEx` がバージョン不一致を返す古いライブラリは `MultiplayerReason.BackendError` を返し、このときもエディターは代わりに `LocalBackend` を使います。バックエンドを作成した後も、後の呼び出しだけが使う関数が欠けた古いライブラリのように、Steam の呼び出しがこれらの例外や Steamworks.NET 自身のチェックによる `InvalidOperationException` を投げても、ゲームのコードには伝わりません。バックエンドは自身が行うすべての Steam 呼び出し（処理する Steam のコールバックを含む）でこれを捕捉し、最初の 1 件を警告として記録して、使用できない状態（`IsAvailable` が false）になります。以降は、ゲームが Steam を終了したときと同じように応答します。ロビーの作成、参加、検索、アバターと招待は `TryCreate` と同じ理由で `MultiplayerReason.SteamNotRunning` を返し、すぐに応答する呼び出しは false、`None`、null を返します。呼び出しの失敗やゲームによる Steam の終了で Steam がなくなったとき、Steam がまだ応答していなかったロビーの作成と参加も `MultiplayerReason.SteamNotRunning` を返します。このような失敗の後も Steam クライアントは動き続けるため、バックエンドは破棄するときと同じように、同じ順序でその場で接続を閉じてロビーから退出し、自身が設定したリッチプレゼンスのキーを削除します。そのため、ほかのプレイヤーはバックエンドが破棄されるまで待たずに、このプレイヤーの接続が切れてロビーが引き継がれ、フレンドリストからこのプレイヤーのステータスとセッションのグループが消えるのを確認できます。失敗の後、同じコールバックの実行の中やゲーム自身のコールバックの実行で遅れて届いた Steam のコールバックはもう Steam を呼ばず、そのコールバックが応答するはずだったロビーの作成や参加は `MultiplayerReason.SteamNotRunning` を返します。そのような遅れた応答のために Steam がそれでも作成または参加したロビーは、退出するには Steam をもう一度呼ぶ必要があるため、Steam が終了するまで残ります。`MultiplayerManager` は、バックエンドが使えなくなると次の `Update` でセッションを終え、Offline への変更を通知します。理由は、ゲームが Steam を終了した場合も Steam の呼び出しが失敗した場合も、Steam をもう使えない Steam バックエンドなら `MultiplayerReason.SteamNotRunning`、マネージャーより先に破棄されたバックエンドのようなその他のバックエンドなら `MultiplayerReason.BackendError` です。そのようなバックエンドはもう何も通知しないため、セッションがイベントなしにロビーやゲームの状態のまま残ってしまうからです。それより前に、そのようなバックエンドでクライアントのホストへの接続、hello、ホストへの信頼性ありのメッセージの送信が失敗すると、クライアントは `MultiplayerReason.ConnectionFailed` や `MultiplayerReason.ConnectionLost` ではなく同じ理由で、Reconnecting を経ずにすぐにセッションを終えます。そのようなバックエンドで送信が失敗したホストは、参加者を 1 人ずつ `MultiplayerReason.ConnectionLost` で外さずにその更新まで残し、その更新がセッションを一度に終えます。その送信をした要求も `MultiplayerReason.ConnectionLost` ではなく同じ理由を返します。クライアントの `IMultiplayerMessenger.Send`、`SendChat`、`SetReady`、`ReportLoaded`、`SetParticipantData`、`DeleteParticipantData`、ホストが 1 人に送ったもののそのようなバックエンドで届かなかった信頼性ありの `Send`、そして次の `Update` がその理由でセッションを終えるクライアントの信頼性なしの `Send` です。バックエンドが使えるのに失敗した送信は、これまでどおり `MultiplayerReason.ConnectionLost` を返しますが、ロビーがすでにホストの退出を知らせていた場合はセッションが `MultiplayerReason.HostLeft` で終わるため、その理由を返します。参加中にロビーデータと所有者を読み取る途中で、または `MultiplayerReason.GameInProgress` で拒否したロビーを越えてホストに接続する途中で、そのようなバックエンドで失敗した参加も、`MultiplayerReason.VersionMismatch`、`MultiplayerReason.LobbyNotFound`、`MultiplayerReason.GameInProgress` ではなく同じ理由で終わります。そのような Steam バックエンドはロビーデータを読み取れないからです。そのような Steam バックエンドでは、ホストが接続の受け付けを始められないため、`MultiplayerManager.CreateLobby` はロビーの要求と同じ理由である `MultiplayerReason.SteamNotRunning` をすぐに返し、使えるバックエンドが接続を受け付けられないときはこれまでどおり `MultiplayerReason.ConnectionFailed` を返します。もう使えないバックエンドでは `MultiplayerManager.SearchLobbies` はすぐに応答し、そのときバックエンドを待っていた検索は遅くとも次の `Update` で 1 回だけ応答します。理由はセッションを終えるときと同じで、そのような Steam バックエンドなら `MultiplayerReason.SteamNotRunning`、マネージャーより先に破棄されたバックエンドのようなその他のバックエンドなら `MultiplayerReason.BackendError` です。破棄されたバックエンドは保持していた検索に応答せず、検索はセッションに属さないためセッションが終わっても応答しないからです。バックエンドは Steam が動いていないことを一度確認すると、ゲームが Steam を再び開始した後も使用できない状態のままになります。Steam の終了時に Steamworks.NET がバックエンドのコールバックをすべて解除し、バックエンドのソケットとロビーは終了した Steam のものだからです。Steam を再び使うには、マネージャーとバックエンドを破棄して新しく作成してください。Steam が動いていないことを確認した後に破棄したバックエンドは新しい Steam に触れず、以前の Steam を自身が開始していた場合でも新しい Steam を終了しません。作成時にバックエンドが使う関数がすべてあるかを確認せず、呼び出しごとに例外を捕捉するのは、その確認にはそれらの関数の一覧を手作業で管理し、Steamworks.NET 内部の `NativeMethods` からリフレクションで参照する必要があり、この一覧はバックエンドや Steamworks.NET が後で変わるとコンパイルエラーなしに取り残されうるためです。招待の承認、フレンドリストからの参加、招待からのゲーム起動（`+connect_lobby`）はすべて `IMultiplayerManagerEventBus.OnJoinRequested` を発生させ、`JoinLobby` と同じように参加します。招待は `OpenInviteDialog` と `InviteFriend` で送ります。この 2 つは、破棄されたマネージャーと同じく、バックエンドが破棄された後にだけ `MultiplayerReason.NotInitialized` を返し、ゲームが Steam を終了した後を含め Steam を使えないときは、ロビーの要求と同じく `MultiplayerReason.SteamNotRunning` を返します。ロビーを作成した直後は、Steam がロビーデータを反映するまで検索に表示されるのに数秒かかることがあります。Steam がロビーの作成に失敗を返したときは、ロビーを作りすぎたクライアントに返すと Steam のドキュメントが記す `k_EResultLimitExceeded` には `MultiplayerReason.RateLimited` を、`k_EResultTimeout` には `MultiplayerReason.Timeout` を返します。Steam のドキュメントは `k_EResultTimeout` を Steam のサーバーが応答しなかった要求に返すと記しており、Steam は約 20 秒以内にロビーを 21 個作成したアカウントにも、要求の 10 秒後にこの値を返しました。`k_EResultNoConnection` には `MultiplayerReason.SteamNotRunning` を、それ以外の結果と I/O エラーで終わった呼び出しには `MultiplayerReason.BackendError` を返すので、ゲームは最初の 2 つの応答をほかの失敗と区別し、しばらくしてからロビーを作成し直せます。マネージャーが自分から再試行することはありません。Steam が失敗を返した、または I/O エラーで終わったロビーの作成は、Steam の結果または I/O エラーを警告として記録するので、開発者は理由の背後にある Steam の応答を確認できます。対応する理由のない `EChatRoomEnterResponse`（例: `k_EChatRoomEnterResponseRatelimitExceeded`）を Steam が返した、または I/O エラーで終わったため `MultiplayerReason.BackendError` を返したロビーへの参加と、I/O エラーで終わったロビーの検索も、Steam の応答または I/O エラーを同じ形式の警告として記録します。名前の付いた理由はゲームがプレイヤーに示す応答なので、Steam がその理由（`MultiplayerReason.LobbyNotFound`、`SessionFull`、`Banned`、`GameInProgress`）で拒否した参加は警告を記録しません。Steam を使えるのに、それぞれの要求が行う Steam の呼び出し（`SteamMatchmaking.CreateLobby`、`JoinLobby`、`RequestLobbyList`）が無効な呼び出しハンドル（`SteamAPICall_t.Invalid`）を返したため `MultiplayerReason.BackendError` を返したロビーの作成、参加、検索も、警告を記録します。この警告は無効なハンドルを示すので、この失敗を Steam の応答と区別できます。このアセンブリは、Steamworks.NET を Package Manager でインストールしている場合に限り、エディターと 64 ビットのスタンドアロンプレイヤー（Windows x64、macOS、Linux x64）でだけコンパイルされ、`includePlatforms` が 32 ビット Windows プレイヤーを除外しています。これを使うゲームコードも同じ条件で囲む必要があり、`Mu3Library.Multiplayer.Steam` を参照し、同じ `includePlatforms`、`defineConstraints`、`versionDefines` エントリを持つ独自のアセンブリ定義に置く方法を推奨します。この条件と、`UNITY_STANDALONE` に `#if` を掛けても 32 ビット Windows プレイヤーが除外されない理由は、README の[オプションパッケージ](../readme/README.ja.md#-オプションパッケージ)にあります。セッションが終わった理由が Steam の終了前にほかのプレイヤーへ伝わるよう、マネージャーをバックエンドより先に破棄してください。ホストはロビーがメンバーとして載せたプレイヤーだけを受け入れるため、ホストへ直接接続して招待限定やフレンド限定のロビーを回避することはできません。相手が接続を閉じている途中に送ったメッセージがあっても、その終了理由はそのまま伝わります。Steam では、接続品質は Steam 自身の測定値です。ping、ほかのプレイヤーから届くパケットのうち順序どおりに届かなかった割合、データレートで、Steam は数秒分のトラフィックを測定してから報告します。バックエンドは接続ごとに半秒に 1 回以下しか Steam に問い合わせず、その間はその値で答えます。問い合わせるたびに Steamworks.NET が Steam の状態を新しい配列にコピーしますが、その間の読み取りは割り当てを行いません。Steam が閉じたと報告した接続には、すぐに false が返ります。`LoadAvatar` は Steam が持つ 32、64、184 ピクセル四方のアバターを読み取ります。Steam がまだ十分に知らないアカウントの場合は Steam が先にダウンロードします。バックエンドはそのアカウントについて Steam に 1 回だけ問い合わせ（`RequestUserInformation`）、その後は更新のたびに Steam が画像を持ったかどうかだけを確かめますが、Steam がアカウントについて知っていることを知らせた後もまだ画像を渡さなければもう 1 回問い合わせ、10 秒以内に画像がなければ `MultiplayerReason.Timeout` で、Steam がアカウントを知っているのに画像がなければ `MultiplayerReason.BackendError` で、ゲームが Steam を終了したか Steam の呼び出しが失敗した後のそのときの要求やまだ待っていた要求にはロビーの要求と同じく `MultiplayerReason.SteamNotRunning` で応答します。そのようなアカウントには、Steam は既定の画像をすぐに渡し、アカウント自身の画像はダウンロードした後に渡します。これまで Steam で確かめた限りでは 1 秒もかかりませんでした。Steam がアバターの変更を知らせるか（`k_EPersonaChangeAvatar` を含む `PersonaStateChange_t`）、アバター画像を読み込んだと知らせると（`AvatarImageLoaded_t`）、このプレイヤー自身のものも含めてバックエンドがそれを伝え、マネージャーはそのプレイヤーについて保持しているテクスチャを描き直すため、既定の画像はその場で置き換わり、`OnAvatarChanged` は 1 回発生します。統合テストは、このアカウント自身のアバターを 3 つのサイズすべてで Steam 自身のピクセルと上下の向きまで照合して確認し、このアカウントのフレンドではない公開アカウント（2003 年からプロフィールが公開されている Valve の Robin Walker）のアバターを更新のたびに Steam へ問い合わせることなくダウンロードしてテクスチャが Steam の画像を表示するまで待ち、Steam が見つけられないアカウントの要求が 1 回だけ応答することを確認します。セッション中にほかのアカウントのアバターが変わる場合は、まだ 2 つ目のアカウントでは確認していません。Steam では、ステータスはリッチプレゼンスのキー `status`、グループはロビー ID である `steam_player_group` と `steam_player_group_size` です。バックエンドは自分が設定したキーだけを削除し、破棄時も同様で、フレンドリストからの参加はロビーを通るため `connect` キーは設定しません。Steam のフレンドリストは、フレンドのリッチプレゼンスの行を `steam_display` を通じてのみ表示します。これはゲームが自分のアプリ ID 用に定義するローカライズトークンです。一方 Steam は、`status` だけをフレンドリストがフレンドについて開くゲーム情報のテキストとして文書化しています。そのため、ステータスをその行に届けるには、Steamworks パートナーサイトのアプリのリッチプレゼンスのローカライズにトークンを定義し（例: `"#Status" "%status%"`、`%status%` はステータスを表します）、その名前を `SteamBackendOptions.PresenceDisplayToken` に指定します。するとバックエンドは、ステータスが設定されている間 `steam_display` をそのトークンに設定し、ステータスとともに削除します。トークンは Steam がステータスを受け入れた後にだけ設定し、ステータスは Steam がトークンを削除した後にだけ削除するため、Steam が拒否したキーのせいでその行に空のステータスが表示されることはありません。グループのキーはどちらの場合も試します。既定の null のままなら、バックエンドは `steam_display` に触れないため、ゲームが自分で設定できます。トークンは `#` で始まり UTF-8 で最大 255 バイトで、そうでなければ `SteamBackend.TryCreate` が `MultiplayerReason.InvalidArgument` で応答します。Steam のテストアプリ 480 にはゲームのものではない独自のトークンがあるため、トークンがフレンドリストでステータスをどう表示するかは確認していません。Steam は UTF-8 で 256 バイトの値を拒否するため、上限は 255 バイトです。統合テストは、このアカウント自身のリッチプレゼンスからキーを読み戻し、ロビーから設定され（`steam_display` はトークンが設定されていて、かつステータスが設定されている間だけ）、プレイヤーが抜けるときやマネージャーまたはバックエンドの破棄時に削除され、`steam_display` を含めゲームが自分で設定したキーには触れないことを確認します。Steam は `steam_display` をアカウントのキー一覧には載せますがその値は空として返すため、このキーについてはテストが設定されているかどうかだけを確認します。ほかのアカウントのフレンドリストがステータスとグループをどう表示するかは、まだ 2 つ目のアカウントでは確認していません。
- `LocalNetwork.CreateMachineWide(name)` は、同じ PC のすべてのプロセスが同じ名前で到達するローカルネットワークを作ります。同じ PC のエディターとプレイヤービルドが同じ `LocalBackend` で、Steam なしでロビーを作成、検索、参加し、一緒にセッションをプレイできます（`new LocalBackend(LocalNetwork.CreateMachineWide("my-game"), "Player")`）。`new LocalNetwork()` はこれまでどおり、すべてのプレイヤーを 1 つのプロセス内に置きます。バックエンドはそれぞれループバックアドレスのポートを 1 つ開き、ロビーを作ったプロセスはユーザーの一時フォルダー配下のファイルにそのロビーを載せるため、ほかの PC からはロビーを見つけることも接続することもできません。そのプロセスは 2 秒ごとに専用のスレッドでこのファイルを書き直すため、ロビーを載せ続けてもフレームが止まらず、メインスレッドで割り当ても発生しません。バックエンドは送信も専用のスレッドで行い、このスレッドはソケットがその時点で受け取れる分だけを渡します。そのため、読むのが遅いか読まないプレイヤーへ送っても、同じプロセスのプレイヤーであっても送信がそのプレイヤーの読み取りを待つことはなく、フレームはソケットの送信呼び出しに時間を使いません。接続が持っていてソケットがまだ受け取っていない分は 4 MiB までたまり、それを超えると、Steam で送信バッファーがいっぱいのときと同じく送信が失敗します。そのスレッドがバックエンドの不具合で想定外の例外に当たると、そのとき送っていた接続は、データがどこまで出たか分からないため切断されたものとみなして 1 回通知し、スレッドはバックエンドのほかの接続を引き続き送ります。ほかのプロセスの検索やロビー ID による参加は、ロビーファイルをメインスレッドではなくスレッドプールのスレッドで読み、読み終えた後の最初の `Update`、通常は次の `Update` で続きを行います。読み取りは、オーナーがその瞬間に置き換えているファイルを待ってから読み直すため、Windows がその間ファイルを見えなくしたり保持したりしても、そのロビーを見落としません。待機は合計 50 ms で止まり、置き換えの途中で終了したプロセスが残したもののように、ファイルがすべて 1 秒より古いオーナーは待ちません。待機を止めるときは、まだ待っていたそのファイルをもう一度読むため、読み取るスレッドがその時刻を過ぎるまで止められていても、50 ms 以内に終わった置き換えは見つけます。そのため、置き換えに出会った検索や参加は数回後の `Update` で応答し、フレームを止めません。こうして残った一時ファイルや置き換えのバックアップは、10 秒が過ぎてそのロビーファイルがなければ、書き直されなくなったロビーファイルと同じく、読み取るプロセスが削除します。そうしたロビーファイルは読み取ったそのファイルである間だけ削除するため、デバッガーなどで 10 秒より長く止まっていたオーナーがその間に書いた新しいファイルは残ります。1 MiB より大きいロビーファイルや、ロビーを 64 個より多く、または 1 つのロビーのデータ項目を 4,096 個より多く宣言するロビーファイルは、残りを読む前に不正な形式としてスキップし、ほかのファイルは読み続けます。バックエンドもそれより多くは載せません。そのためこのネットワークでは、`CreateLobby` はバックエンドがすでにロビーを 64 個持っていると `InvalidState` で失敗し（マネージャーがセッション中のロビー作成に返す理由と同じく、待っても解消せず、ロビーから抜けると解消します）、作成するロビーのキーが 4,096 個より多いと `BackendError` で失敗し、`SetLobbyData` はロビーのキーを 4,096 個より多くする新しいキーを false で拒否し、いずれも警告を残します。ロビーが持つキーは値にかかわらず 1 つと数え、作成時に空の値の項目はキーを作らないため数えず、大文字と小文字だけが違うキーはロビーが 1 つのキーとして持つため 1 つと数えます。バイト数も同じように数えます。`CreateLobby` は、メンバーにロビーを届けるフレームに収まらないロビー（メンバー名を含めて 1 MiB より 4 バイト小さい大きさまで）や、バックエンドのほかのロビーと合わせてロビーファイルを 1 MiB より大きくするロビーを `BackendError` で失敗させ、`SetLobbyData` はロビーをそのどちらかより大きくする変更を false で拒否し、どちらも警告を残します。ロビーを大きくしない変更はそのまま受け付けます。フレームはその時点でロビーにいるメンバーで数え、プレイヤーが参加するたびに最大 208 バイト（ID、ポート、名前とその長さ）増えます。そのため、所有者はロビーを上限の先まで大きくする参加を警告とともに拒否し、参加するプレイヤーの `JoinLobby` は満員のロビーと同じく `SessionFull` を返し、既存のメンバーはロビーをそのまま保ちます。空き枠ごとにその分の余裕が残っていないロビーは定員より少ないプレイヤーしか受け入れられないことがあるため、検索はその余裕に 208 バイトずつ収まる枠だけを空き枠として示し、そのロビーの定員をメンバー数とその枠数の合計まで減らして示します。そのため、余裕が 208 バイトより少ないロビーは満員として検索から外れ、検索で空き枠を見たプレイヤーは名前にかかわらずその枠に参加できます。ただし、名前がより短いプレイヤーは検索から外れたロビーにもロビー ID で参加できます。すでにロビーを 64 個持つバックエンドに渡ったロビーも引き継がれてメンバーとともに続きますが、そのバックエンドのファイルは最も長く持っているロビー 64 個を載せ続け、引き継いだロビーはバックエンドのロビーが 64 個より少なくなるまで外します。1 MiB に収まらないロビーも外します。外れたロビーは検索とロビー ID による参加から外れ、最初の 1 回だけ警告します。Unity 6000.6.7f1 と Multiplayer Play Mode 3.0.0 では、メインエディターと仮想プレイヤーもこのネットワークで出会います。仮想プレイヤーはメインエディターの環境と一緒に一時フォルダーも引き継ぐためです。Steam では両者が同じアカウントで、ホストはすでに参加したアカウントを `DuplicateAccount` で拒否するため、両者はローカルバックエンドを使う必要があります。ロビーのオーナーが抜けるかそのプロセスが終了すると、Steam ロビーと同じく、残った最初のメンバーにロビーが渡ります。オーナーのプロセスが終了したロビーは、ほかのプロセスがそれに気付いた時点で検索結果から消えます。ほかのプロセスが送ったフレームとファイルに載せたロビーでは、プレイヤー名とロビーデータのキーは 64 文字の 1 文字あたり 3 バイトで UTF-8 の 192 バイトまで、ロビーデータの値は `MultiplayerLimits.MaxLobbyDataSize`（4 KiB）までだけ読みます。これより長い文字列を含むフレームはその接続を閉じ、そのようなロビーは検索と参加の対象から外れ、ほかのロビーと接続はそのまま続きます。すべてのプロセスが読めるように、バックエンドのプレイヤー名は参加者一覧と同じ方法で 64 文字以下に切って送り、このネットワークでは `SetLobbyData` はより長いキーや値を false で拒否し、`CreateLobby` は `BackendError` で失敗し、どちらも警告を残します。Steam も長すぎるキーや値を拒否します。ほかのプロセスが 192 バイト以内で 64 文字より長い名前を送った場合も、受け取った時点で同じように切ります。ネットワーク名には `CON` のように Windows がデバイスに使う名前は使えません。`LocalNetwork.ConnectionTimeoutSeconds`（既定は 10 秒。0 にすると、デバッガーがほかのプロセスを止めている間などでも待ち続けます）の間何も受信しない接続は、切断されたものとみなします。ネットワークのすべてのプロセスに同じ値を設定してください。プレイヤー ID を渡さない場合、このネットワーク上のバックエンドはランダムな ID を選びます。`SteamBackendOptions.EditorFallbackNetwork` にもこのネットワークを渡せるため、Steam のないエディターが同じ PC のほかのエディターやビルドと一緒にプレイできます。どちらの種類のローカルネットワークも、Steam なしでゲームを試せるように、より悪いネットワークを再現できます。`LocalNetwork.SimulatedLatencyMilliseconds` はプレイヤー間のパケットを片道でその分だけ遅らせ、`SimulatedJitterMilliseconds` は各遅延を前後にその分までランダムにずらすため、信頼性なしのメッセージが互いに追い越すことがあり、`SimulatedLossPercent` はパケットのその割合を失わせます。損失で消えた信頼性なしのメッセージは届きませんが、信頼性ありのメッセージは往復 1 回分後に最大 10 回まで再送され、その後ろの信頼性ありのメッセージは待つため、すべて送った順に届きます。1 つのプロセス内のネットワークでは、抜けるホストは最後の信頼性ありのメッセージを、クライアントがホストの退出を知る前に必ず届けます。マシン全体のネットワークでは、接続が閉じるとき、またはそのバックエンドが破棄されるときに、シミュレートしたネットワークがまだ保留していたものが、閉じる処理より先にすぐ送り出され、抜けるホストは最後の信頼性ありのメッセージを先に届けます。ソケットが一度に受け付ける量より大きい最後のまとまった送信も同じで、その残りは、クライアントがホストの退出を知った後、ホストの接続が閉じるのを待つ間に届きます。これらの値はロビーではなくプレイヤー間の接続に作用し、いつでも変更でき、負の値や有限でない値、100% を超える損失は拒否されます。マシン全体のネットワークでは各プロセスが自分の送るものに自分の値を適用するため、すべてのプロセスに同じ値を設定してください。`LocalBackend.SimulateOutage(seconds)` は、ネットワークが切れたときのように、プレイヤーを一定時間セッションの接続から切り離します。そのプレイヤーとの間でセッション接続は新たに開かれず、双方向の信頼性なしのメッセージは失われ、閉じる処理を含む信頼性ありのメッセージは通信断が終わるまで待ちます。通信断で `LocalNetwork.ConnectionTimeoutSeconds` のあいだ無音になった接続は、今は 1 つのプロセス内にも適用されるその値により、両側で切断として扱われ、切り離されたプレイヤーが閉じた接続は相手側ですぐに切断として終わり、ロビーはこれまでどおり続きます。マシン全体のネットワークでは、通信断はそのプロセス側の接続にだけ作用するため、接続が通信断を耐えて生き残った場合、その間に相手が信頼性なしで送ったものは今も届きます。ローカルバックエンドは小さなプローブで各接続を毎秒 4 回測定し、半秒ごとに品質を公開します。ping はシミュレートしたレイテンシーとジッターがプローブに与えた往復時間なので、それらがなければ 0 です。Steam の ping がゲームがメッセージを読む頻度を含まないのと同じく、次の更新までの待ち時間は含めず、バイト数は再送を除いたセッションのパケットを数えます。
- **Multiplayer** サンプル（`Samples~/Multiplayer`、`package.json` に記載）は、プレイヤーホスト型セッションを 1 つのシーン `Sample_Multiplayer` で示し、フローごとにボタンがあります。公開ロビーの作成、ロビーの検索、ロビー ID での参加、Steam オーバーレイでのフレンド招待、準備、ランダムなシードを開始データとしたゲーム開始、`MessageWriter` で書き込み `MessageReader` で読み取る `SampleGreeting` をほかのプレイヤーへ送信、プレイヤーのキック（キックされたプレイヤーは再参加できません）です。参加者一覧にはホストが測った各プレイヤーの ping（`TryGetParticipantPing`）が表示され、ホストはロビーデータのキー `map` を、各プレイヤーは自分の参加者データのキー `color` をボタンで設定・削除します（`SetLobbyData`、`DeleteLobbyData`、`SetParticipantData`、`DeleteParticipantData`）。キーが持つ値を設定しても何も変わらないため、**Set** は常にキーが持つ値とは別の値を選びます。参加者一覧とロビー検索の一覧には `LoadAvatar` で読み込んだアバターが表示され、読み込めなかったアバターは失敗のたびに 10 秒後にもう一度要求されます。サンプルは、ロビーが検索から外れたホストのアバターを解放し（`ReleaseAvatar`）、セッションに入ると残りのホストのアバターを解放します（`ReleaseAvatars`）。アバターのないローカルバックエンド（`NotSupported`）では、一覧にアバターは表示されません。ロビー検索の一覧は、ロビーごとの **Join** ボタンの下に、検索がそのロビーとともに返したゲーム定義のロビーデータ（`LobbyInfo.Data`）を `"map" "forest"` のように表示し、ない場合は `(none)` を表示します。画面上のログと、接頭辞 `[MultiplayerSample]` 付きの Unity ログには、状態の変更とその理由、プレイヤーの参加・退出・ゲーム中の切断と復帰、準備の変更、ゲームの開始と終了、参加リクエスト、メッセージ、削除を含むロビーデータと参加者データの変更、アバターの変更が表示されます。すべての行はその PC のローカル時刻（ミリ秒まで、`HH:mm:ss.fff`）で始まり、Unity ログでは時刻の後に接頭辞が続きます。そのため、時計を同期して同じタイムゾーンに合わせた 2 台の PC のログから、どの行が先か、どれだけ離れているかがわかります。サンプルのコアはコンテナに `MultiplayerManager` を登録し、コンテナがそれを更新・破棄し、バックエンドはマネージャーの後に破棄されます。Steamworks.NET 2025.164.1 以降とスタンドアロンのビルドターゲット（サンプルのアセンブリの `MULTIPLAYER_STEAMWORKS_SUPPORT`）があれば Steam でプレイし、既定は Steam のテストアプリ 480 で、サンプルは `Mu3Library.Multiplayer.Steam` と同様にエディターと 64 ビットのスタンドアロンプレイヤー向けにだけビルドされます。Steamworks.NET がない場合、Steam を起動できない場合、またはコアの **Use Local Backend** フィールドか `-mu3mp-local` を使う場合は、`LocalNetwork.CreateMachineWide` 上のローカルバックエンドでプレイします。エディターでは `SteamBackendOptions.EditorFallbackNetwork` で、プレイヤーではサンプル独自のフォールバックで処理するため、同じ PC のエディターとプレイヤービルドが互いに出会います。ローカルバックエンドには招待がないため、ホストがロビー ID をコピーし、もう一方のプレイヤーが ID で参加します。ボタンは IMGUI なので、シーンは Input System パッケージの有無にかかわらず入力に反応し、TextMesh Pro リソースも不要で、サンプルのプレイヤーは `Application.runInBackground` を設定してバックグラウンドのウィンドウもセッションを続けられるようにし、エディターではプロジェクトの Run In Background 設定が決めます。コマンドラインオプション `-mu3mp-host <lobby name>` と `-mu3mp-join <lobby name>` に `-mu3mp-local`、`-mu3mp-name`、`-mu3mp-timeout` を組み合わせると、ホストによるロビーデータのキーの削除とゲストによる参加者データのキーの削除を含め、ロビーからキックまでの全体の流れを無人で実行し、各ステップをログに記録した後、`AUTO PASS` または `AUTO FAIL` を記録して終了します。プレイヤーは終了コード 0 または 1 で、エディターはプレイモードを抜けることで終了します。オプションに値がない場合は、バックエンドが始まる前に実行が失敗します。値が `-` で始まることはないためです。バックエンドを起動できない場合やタイムアウトが過ぎた場合も失敗します。Steam のテストアプリ 480 ではサンプルのすべてのコピーがゲーム ID を共有するため、実行ごとに固有のロビー名が必要で、そうでなければ `-mu3mp-local` を使います。オプションはサンプルの `README.md` に説明されています。
- `InjectableMembers.GetUnwritableProperties`、`InjectableMembers.GetReadOnlyFields`、`InjectableMembers.GetStaticFields`、`InjectableMembers.GetStaticProperties` は、ある型の setter のない `[Inject]` プロパティ、`readonly` の `[Inject]` フィールド、`static` の `[Inject]` フィールドとプロパティ、つまり必須のときにコンテナが注入を拒否するようになったメンバーを列挙します（変更を参照）。

### 変更
- setter のない必須の `[Inject]` プロパティは、黙って null のまま残らず、注入に失敗するようになりました。以前のコンテナは書き込めない `[Inject]` プロパティをすべて飛ばしていました。そのため get だけのプロパティや、Managed Stripping Level を Medium または High にしてビルドしたプレイヤーで Unity リンカーが setter を削除したプロパティは、`Required` が有効でも null のままでした。一方、埋められない必須フィールドは例外を投げていました。今後コンテナは、このようなプロパティを持つオブジェクトを注入するとき、どのメンバーも注入する前に `InvalidOperationException`（`Inject failed. property has no setter: <型>.<プロパティ>`）を投げ、エディタの DI 検証ツールもこのプロパティを報告します。プロパティに setter（private で構いません）を付けるか、`[Inject(false)]` を付けてください。setter のない任意のプロパティはこれまでどおり飛ばされます。
- `readonly` の必須 `[Inject]` フィールドも、黙って null のまま残らず、同じように注入に失敗するようになりました。以前のコンテナは `readonly` の `[Inject]` フィールドをすべて飛ばしていました。そのため `[Inject] private readonly IFoo _foo;` は `Required` が有効でも null のままでした。今後コンテナは、このようなフィールドを持つオブジェクトを注入するとき、どのメンバーも注入する前に `InvalidOperationException`（`Inject failed. field is readonly: <型>.<フィールド>`）を投げ、エディタの DI 検証ツールもこのフィールドを報告します。コンストラクターや初期化子が値を入れる `readonly` の `[Inject]` フィールドも同じです。コンテナが触れなかったため以前は動いていましたが、今後は例外になります。このようなフィールドからは `[Inject]` を外してください。コンテナに埋めさせるフィールドなら `readonly` を外してください。`readonly` の任意のフィールド（`[Inject(false)]`）はこれまでどおり飛ばされます。
- `static` の必須 `[Inject]` フィールドとプロパティも、黙って null のまま残らず、同じように注入に失敗するようになりました。以前のコンテナはインスタンスメンバーしか探さなかったため、`[Inject] private static IFoo _foo;` は `Required` が有効でも例外も警告もなく null のままでした。`static` メンバーは注入されるオブジェクトではなくクラスに属するため、コンテナは書き込みません。書き込むと、コンテナがオブジェクトを注入するたびに、どのコアのコンテナであっても、同じクラスのほかのオブジェクトが読む値を上書きしてしまいます。今後コンテナは、`readonly` かどうかにかかわらず、このようなメンバーを持つオブジェクトを注入するとき、どのメンバーも注入する前に `InvalidOperationException`（`Inject failed. field is static: <型>.<フィールド>` または `Inject failed. property is static: <型>.<プロパティ>`）を投げ、エディタの DI 検証ツールもこのメンバーを報告します。インスタンスメンバーにするか、`[Inject]` を外して自分で値を設定してください。`static` の任意のメンバー（`[Inject(false)]`）はこれまでどおり飛ばされます。

### 修正
- `Runtime/Materials` の `Black`、`Blue`、`Green`、`Magenta`、`Red`、`White` マテリアルが Unity の組み込み Standard シェーダーを使うようになりました。以前はリポジトリに含まれていない、Unity 組み込みシェーダーソースの `Standard.shader` のコピーを参照していたため、Base をインストールしたプロジェクトではシェーダーが見つかりませんでした。
- スクリプトがパッケージ内にある `Mu3Window` が、スクリプトの隣にドロワーリストを作ろうとしなくなりました。以前はスクリプトのフォルダーでリストを探し、なければそこに作成していましたが、パッケージ内ではこれが失敗し、ウィンドウは表示されるたびにエラーと例外をログに出して何も描画しませんでした。Git URL、レジストリ、tarball でインストールしたパッケージは `Library/PackageCache` にあり、そもそも変更できません。現在、このようなウィンドウはリストをプロジェクトの `Assets/Mu3Library/Editor/DrawerLists/<ウィンドウ型の完全修飾名>.asset` に置き、初めて開いたときに作成します。読み取り専用のパッケージがスクリプトの隣にリストを同梱している場合は、そのコピーから始めます。リストは自分が属するウィンドウ型を記録しているため、`Assets` 以下のどこへでも移動したり名前を変えたりできます。そのパスにそのウィンドウのリストがなければ、ウィンドウは自分の型を記録したリストを読み、そのようなリストが複数あればパス順で最初のものを読んで警告を出し、1 つもないときにだけ新しいリストを作成します。コピーされるのはリストだけで、リストに入っているドロワーは読み取り専用のパッケージに残るため、折りたたみ状態や Scene List ドロワーのフォルダーといったドロワー自体の設定はプロジェクトに保存されません。これらの設定を残すには、そのドロワーをプロジェクトに作成し、代わりにリストへ入れてください。埋め込みパッケージやローカル（`file:`）パッケージでスクリプトの隣にリストがあるウィンドウは引き続きそのリストを読み、インポートした UtilWindow サンプルのようにスクリプトが `Assets` 以下にあるウィンドウは、これまでどおりスクリプトの隣にリストを置きます。
- インポートした UtilWindow サンプルのウィンドウのようにスクリプトが `Assets` 以下にある `Mu3Window` が、スクリプトのフォルダーの外へ移動したドロワーリストを見つけるようになりました。以前はスクリプトのフォルダーとその下のフォルダーでしかリストを探さなかったため、スクリプトの隣に新しい空のリストを作成し、移動したリストは使われませんでした。現在はスクリプトの隣のリストも、パッケージ内のウィンドウのリストと同じくウィンドウ型を記録するため、`Assets` 以下のどこへでも移動したり名前を変えたりできます。ウィンドウはまずスクリプトの隣のリストを読み、次に自分の型を記録したリスト（複数あればパス順で最初のものを読んで警告を出します）、その次にスクリプトの下のフォルダーにあるリストを読み、どれもないときにだけ新しいリストを作成します。UtilWindow サンプルのリストには、ウィンドウ型があらかじめ記録されるようになりました。以前のバージョンのサンプルと一緒にインポートしたリストのように、まだウィンドウ型を記録していないスクリプトの隣のリストは、ウィンドウを初めて開いたときに型を記録するため、リストを移動する前にウィンドウを一度開いてください。それより前にスクリプトのフォルダーとその下のフォルダーの外へ移動したリストは見つかりません。その場合は、スクリプトの隣にできた新しい空のリストを削除し、元のリストをスクリプトの隣に戻してからウィンドウを開いてください。スクリプトの下のフォルダーにあるリストは引き続き読みますが、そのフォルダーにスクリプトを置いた別のウィンドウのリストかもしれないため、ウィンドウ型は記録しません。このようなリストをスクリプトのフォルダーの外へ移動するときは、先にスクリプトの隣へ移動してウィンドウを一度開いてください。スクリプトが同じフォルダーにある 2 つのウィンドウは、ウィンドウ型を記録していない `DrawerList.asset` を 1 つ共有しなくなりました。先に開いたウィンドウがそのリストに自分の型を記録して使い、もう一方のウィンドウは次の項目の警告を出して `DrawerList 1.asset` を作成します。ウィンドウクラスの名前を変えた後のように、どのウィンドウ型にもない名前を記録したリストは、何も記録していないリストと同じように読みます。
- `Mu3Window` が、ドロワーリストを作成する場所にすでにあるアセットを置き換えなくなりました。以前はリストが見つからないと、スクリプトの隣の `DrawerList.asset`、パッケージ内のウィンドウなら `Assets/Mu3Library/Editor/DrawerLists/<ウィンドウ型の完全修飾名>.asset` にリストを作成していたため、そのパスにすでにあったアセットは Unity が新しいリストに置き換えていました。現在のウィンドウは、ユーザーがそこへ移動して名前を変えた別のウィンドウのリストのようなそのアセットと設定をそのまま残し、`DrawerList 1.asset` のように次に空いている名前でリストを作成して両方のパスを示す警告を出し、以後はそのリストを読みます。別のウィンドウ型を記録したリストは、どこにあっても読みません。
- Managed Stripping Level を Medium または High にしてビルドしたプレイヤーで DI が動くようになりました。Unity リンカーはどこからも呼ばれないコードを取り除きますが、コンテナはコンストラクターと `[Inject]` メンバーにリフレクションでしかアクセスしません。そのためリンカーは、引数のあるコンストラクター（コンテナが代わりに引数なしのコンストラクターを呼び、依存関係が入りませんでした）、どのコードも生成せず `ContainerScope.Register` で登録したクラスのすべてのコンストラクター（クラスを生成できませんでした）、どのコードも値を設定しない `[Inject]` プロパティの setter（必須のプロパティでも null のままでした）を取り除いていました。現在は Base のエディターコードがこうしたビルドのたびにリンカーへ link.xml を渡し、`Mu3Library.DI` を参照するアセンブリと、そのアセンブリが直接または間接に参照するすべてのスクリプトアセンブリとプリコンパイル済みアセンブリについて、ビルドがもともと残すすべてのクラスのコンストラクターと、それらのクラスが宣言する `[Inject]` フィールドとプロパティを残します。必須の `static` メンバーもここに含まれます。コンテナはそのようなメンバーを埋めませんが、エディターと同じように例外を投げるにはそのメンバーを見つける必要があります（`static` の `[Inject]` の項目を参照）。リンカーは link.xml だけが名前を挙げ、どのコードも読まないフィールドから `[Inject]` 属性を取り除きますが、コンテナはこの属性でフィールドを見つけます。コンテナにサービスを生成させるためだけに置いたインスタンスの `[Inject]` フィールドがその例です。そのため、これらのフィールドを一つでも宣言するクラスはすべてのフィールドを残します。任意の `static` メンバーは、コンテナがどちらにしても飛ばすため含めません。何からも使われないクラスとアセンブリは引き続き取り除かれます。`[Inject]` メンバーはエディターが読み込んだアセンブリから読み取るため、`#if !UNITY_EDITOR` の中のようにプレイヤーでだけコンパイルされるメンバーには引き続き `[Preserve]` が必要です。Unity はパッケージ内の `link.xml` を読まないため、Base が固定の link.xml を同梱することはできませんでした。
- エディタの DI 検証ツールは、コア自身についても、コンテナが埋められない必須の `[Inject]` メンバー（setter のないプロパティ、`readonly` フィールド、`static` メンバー）を報告するようになりました。以前はコンテナが生成するクラスだけを検査していました。しかしコンテナはコアを自身の `Start` で注入するため、そのようなメンバーは実行時の例外でしか分かりませんでした。登録されたインスタンスは検査しません。これは実行時の動作と一致します。`ContainerScope.RegisterInstance` はインスタンスを注入するときこのようなメンバーで例外を投げて何も登録しないままにし（`ContainerScope.RegisterInstance` の項目を参照）、`Container.RegisterInstance` は登録するインスタンスを注入しません。登録を参照するほかの検査は、これまでどおりコンテナが生成するクラスだけを対象にします。
- `FileCreator.CreateScriptableObject<T>(directory, fileName)` が、`Packages/...` のような `Assets` 外のフォルダーを受け付けなくなりました。そのフォルダーを示すエラーを 1 回ログに出し、引数が空のときと同じく null を返します。以前はエラーをログに出したあと、`ArgumentException` を呼び出し元に投げていました。埋め込みパッケージやローカル（`file:`）パッケージのように変更できるパッケージのフォルダーも受け付けないため、アセットは `Assets` 以下に作成してください。
- `ContainerScope.RegisterInstance` は、注入に失敗したインスタンスを登録したまま残さなくなりました。以前はインスタンスを登録してから注入し、登録されていない必須サービスやコンテナが埋められない必須メンバーのために注入が例外を投げても、登録をそのまま残していました。そのため呼び出し側は例外を受け取ったのに、その後の resolve が注入されていないインスタンスを返し、登録時に飛ばしたライフサイクルの追跡（`IInitializable`、`IUpdatable`、`ILateUpdatable`、`IDisposable`）を始めていました。現在は例外が呼び出し側に届く前に登録を元に戻します。インスタンスは登録しようとしたどのサービス型でも resolve されず、メンバーが resolve するサービスがこのインスタンスに依存していて注入中にインスタンスを resolve した場合でも、ライフサイクルは追跡されません。注入中に作られたシングルトンまたはスコープドのサービスのうち、インスタンスを直接、またはトランジェントを含め注入中に作られた別のサービスを通して受け取ったものもキャッシュから外れます。そのため、その後の resolve は注入されていないインスタンスを持つサービスを返さずに作り直し、スコープは自身の終了時と同じようにそのサービスを `Dispose` します。注入中に作られてもインスタンスを受け取らなかったサービスはそのまま残ります。そのような resolve がインスタンスの `Initialize` をすでに実行していた場合（スコープの初期化後なら実行します）、インスタンスはそれと対になる `Dispose` を受けます。スコープが初期化しなかったインスタンスは、呼び出し側がまだ所有しているため `Dispose` しません。登録ログが有効なら、元に戻すときに取り除いた登録ごとに `[DI Registration] Rolled back | …` をログに出すため、ログでもインスタンスが登録されたままには見えません。同じインスタンスの以前の登録は残り、インスタンスの追跡もそれとともに残ります。ほかのすべての登録もそのまま残ります。コンテナは自身が resolve したものしか知らないため、ファクトリがクロージャーでインスタンスを保持する場合のように別の方法でインスタンスを持つサービスは、キャッシュに残ります。

## [base/0.27.0] - 2026-10-31

### 追加
- `IAddressablesManager.UpdateCatalogs(callback, autoCleanBundleCache, autoReleaseHandle)` と、UniTask がある場合の `UpdateCatalogsAsync(autoCleanBundleCache, autoReleaseHandle)` は、`autoCleanBundleCache` が true のとき、更新されたカタログが参照しなくなったキャッシュ済みバンドルも削除します。`IAddressablesManager` を自前で実装しているクラスは、これらのオーバーロードを追加する必要があります。
- `CoreBase.OnDisable()` は `Awake`、`Start`、`OnEnable`、`OnDestroy` と同じく `protected virtual` です。独自の `OnDisable` を宣言しているコアは、これをオーバーライドして `base.OnDisable()` を呼び出してください。それまではコンパイラが警告 CS0114 を出し、下記の準備に関する修正もそのコアには適用されません。`OnDisable` で UI イベントを解除する Template サンプルのコアは、そのように変更しました。
- Base, URP, Watermelon Game: 各パッケージのルートに、リポジトリの `LICENSE` と同じ MIT ライセンス全文を収めた `LICENSE.md` が入ります。Git インストールはパッケージフォルダだけを受け取るため、これまではライセンスファイルなしでインストールされていました。各 `package.json` は `"license": "MIT"` も宣言し、Package Manager がリポジトリを指すよう、`documentationUrl` を README に（Watermelon Game はランタイム API を説明するパッケージの README に）、`changelogUrl` をルートの `CHANGELOG.md` に設定します。ルートの `CHANGELOG.md` には、パッケージ内の `CHANGELOG.md` が参照するだけの完全なリリースノートがあります。
- `InjectableMembers.GetFields(Type)` と `InjectableMembers.GetProperties(Type)` は、ある型で `[Inject]` が値を設定するフィールドとプロパティを返します。コンテナとエディタの DI 検証ツールの両方がこれを使うため、検証ツールはコンテナが注入するメンバーをそのまま検査します。
- `TimeMode`(`Mu3Library.Utility`)は、時間とともに進む遷移がどの時計に従うかを表します。`Unscaled` は `Time.unscaledDeltaTime` に、`Scaled` は `Time.deltaTime` に従います。各 `AnimationHandler` にはその view 用の **Time Mode** フィールドと `TimeMode` プロパティがあり、`IAudioManager.TimeMode` はそのマネージャーのすべてのフェード、ダッキング、ループ間隔、プレイリストのトラック間の間隔に使う時計を設定します。どちらも既定値は `Unscaled` で、「変更」に説明があります。`IAudioManager` を自前で実装しているクラスは、このプロパティを追加する必要があります。
- Addressables がインストールされている場合、`ISceneLoaderEventBus.OnSceneLoadFailed` が、開始した後に失敗した Addressables の single・additive シーンロードを通知します。たとえば、どのカタログにもないキーでロードした場合です。イベントの `SceneLoadFailedInfo` には、キー（`Target`）、`IsAdditive`、Addressables がロードを失敗させたメッセージが入ります。このイベントが発生する時点で失敗したコマンドはすでに終わっているため、`IsLoading`、`LoadingCount`、状態の照会はそのコマンドを数えなくなり、ハンドラーから次のロードをすぐに開始できます。`ISceneLoaderEventBus` を自前で実装しているクラスは、Addressables がインストールされている環境でこのイベントを追加する必要があります。
- エディター: `ScriptBuilder.TryBuild(spaces, out script, out error, blocks)` は、ブロックを最後まで構築できないとき、スクリプトを返さずに false とその理由を返します。`ScriptBuilder.MaxNestingDepth` は、ビルドが受け付けるコードブロックの入れ子の最大の深さ（64）です。`ScriptIdentifier.IsValidIdentifier` と `ScriptIdentifier.IsValidNamespace` は、名前を変えずにそのまま生成コードに使えるかどうかを返します。
- エディター: Addressable Group Data Exporter と Localization Data Exporter に **Define Symbol** フィールドが追加されました。値を設定すると、書き出すすべてのスクリプトを生成ヘッダーの下で `#if <シンボル>` で囲むため、プロジェクトはそのシンボルが定義されている場所でのみこれらのスクリプトをコンパイルします。たとえば、スクリプトが使うパッケージに対してアセンブリが `versionDefines` で定義するシンボルを指定できます。有効なシンボル名でない場合は **Generate C# Scripts** が無効になり、その理由が表示されます。UtilWindow サンプルのエクスポーターはこの値を `TEMPLATE_ADDRESSABLES_SUPPORT` と `TEMPLATE_LOCALIZATION_SUPPORT` に設定しているため、Template サンプルのキースクリプトを再生成してもガードが保たれます。

### 変更
- Base, URP, Watermelon Game: 3 つのパッケージは、サポートする最も古いエディタとして Unity 6000.3 を宣言します（`package.json` の `"unity": "6000.3"`、以前は `"6000.0"`）。README のバッジ（6000.3+）と要件（Unity 6.3）もこれに合わせました。URP パッケージはもともと Unity 6000.3 を要求する URP 17.3.0 に依存しており、Watermelon Game は URP パッケージに依存するため、以前の下限はこれらの依存関係と矛盾していました。Base も 6000.3 より古いエディタでコンパイルされたことはありませんでした。3 つのパッケージは Unity 6000.3.17f1 で、そのエディタに同梱された Unity パッケージのバージョン（URP 17.3.0 と uGUI 2.0.0 を含む）でコンパイルでき、EditMode テストも通るため、依存バージョンはそのままです。Unity 6000.0〜6000.2 はサポート対象外になりました。
- MVP の view アニメーションと、オーディオのフェード、ダッキング、ループ間隔、BGM プレイリストのトラック間の間隔は既定で非スケール時間で進むため、一時停止メニューのように `Time.timeScale` が 0 の間も進み続けます。以前は `Time.deltaTime` に従っていました。そのため、タイムスケール 0 で開いた `AnimationView` は開く途中のまま止まり、`Close`、`CloseFocused`、外側パネルのクリックでは閉じられず、`TransitionBgm`、`FadeOutBgm`、`DuckBgm` は進みませんでした。1 以外のタイムスケールでも、これからは実時間の速さで進みます。以前の動作を保つには、`AnimationHandler` または `AudioManager` に `TimeMode.Scaled` を設定してください。この変更より前に保存された view には保存値がないため、新しい既定値に従います。
- `CoreBase`、`CoreRoot`、`MVPManager`、`Singleton`、`GenericSingleton` は Unity 6.4 から `FindObjectsSortMode` を受け取らない `FindObjectsByType` オーバーロードでシーンのオブジェクトを探します。6.4 でこの引数を受け取るオーバーロードが obsolete になったためです。それ以前のエディタは従来の呼び出しのままなので、どのバージョンでも同じオブジェクトを見つけ、ソートせずに返します。
- DI コンテナの登録ログは、Unity 6.6 で非推奨になった `DEVELOPMENT_BUILD` シンボルに依存しなくなりました。エディタは常にログを出し、プレイヤーは起動時に `Debug.isDebugBuild` を一度だけ読むため、これまでどおり development build でだけログが出力されます。
- `InputSystemManager.Dispose` は、`AddInputActionAsset` で追加したアセットも含めて、マネージャーが持つすべての Input Action アセットを無効にします。ID でアセットを置き換えたり削除したりするときにすでにそうしていたのと同じで、破棄するのは引き続き JSON から自分で作ったアセットだけです。以前は、マネージャーが有効にした外部のアセットが、スコープが dispose された後も入力を発生させ続けていました。そのようなアセットを動かし続ける場合は、dispose の後でもう一度有効にしてください。
- エディター: Unity 6.4 で `FindFirstObjectByType` が非推奨になったため、DI 検証 drawer とランタイム診断 drawer は `FindAnyObjectByType` で `CoreRoot` を探します。`AppDomain.GetAssemblies()` は Unity がすでにアンロードしたアセンブリまで返すことがあるため、MVP Helper は Unity 6.5 から `CurrentAssemblies.GetLoadedAssemblies()` で型を探します。
- `UpdateCatalogs` と `UpdateCatalogsAsync` は、`AddressablesManager` が初期化された後にだけ Addressables に届きます。まだ初期化されていないマネージャーは、`Initialize` と同じ初期化を、同じ `IsInitializing` の状態と同じ初期化イベントで行い、初期化の実行中に呼んだ更新はその初期化を待ちます。更新はそれらのイベントが終わってから続きます。その初期化が失敗すると、コールバックは null を受け取り、Addressables は呼ばれません。以降の更新も、初期化の呼び出しが成功するまで再試行せずに同じように失敗します。Addressables は失敗した初期化をもう一度実行しないためです。以前は、Addressables の初期化が終わる前に呼んだ更新が、何も解放しないチェーン操作の中で確認を始めていました。
- Template サンプルが 30.4 MiB から 15.7 MiB になりました。Git でインストールすると、サンプルをインポートしなくてもこの分をパッケージと一緒にダウンロードします。BGM 3 曲は 320 kbps から 160 kbps の MP3 に再エンコードし、**Load Type** を Decompress On Load ではなく Streaming でインポートします。そのため、読み込んだ曲がメモリ上で約 27 MiB の PCM に展開されることはなくなりました。Localization シーンのフォントである `NotoSansKR-Bold.ttf` は、印字可能な ASCII、漢字を除く KS X 1001 の文字（完成形ハングル 2,350 字、ハングル互換字母、かな、記号）、日本語ロケールのネイティブ名に使う 3 文字だけを残し、5.9 MiB から 0.7 MiB になりました。サンプルが表示する文字列はすべてこれに含まれますが、KS X 1001 外のハングル音節やほとんどの漢字などほかの文字は、このフォントでは表示されません。そうした文字を表示するプロジェクトでは、完全な Noto Sans KR かほかのフォントを使ってください。サブセットの内容は `Third-Party Notices.txt` に記載しています。シーンのサムネイル 4 枚は 1920×1080 ではなく 960×540 です。Main シーンが基準解像度 1920×1080 で表示するサイズよりは依然として大きいです。

### 削除
- Template サンプルの `Mu3Library.Sample.Template.Editor` アセンブリ定義を削除しました。スクリプトが 1 つもなく、サンプルをインポートしたすべてのプロジェクトで Unity が "will not be compiled, because it has no scripts associated with it" という警告を出していました。
- Template サンプルの NotoSans-Bold、NotoSansJP-Bold フォントとそのフォントアセットを削除しました。どちらも使っていたのは Localization シーンだけで、それぞれテキストのフォントと日本語のフォールバックでした。フォールバックフォントアセットから描いた文字は、TMP Essential Resources だけが提供する設定を TextMesh Pro に読ませるため、このシーンは NotoSansKR-Bold だけを使うようになりました。

### 修正
- 使っていた API のうち 2 つがコンパイルエラーになった Unity 6.5 以降で、パッケージがコンパイルできるようになりました。`Scene.handle` が `int` に変換できない `SceneHandle` になったため、`SceneLoader` は処理が読み込む、または解放する `Scene` そのものを保持し、シーン同士を比較します。`Object.GetInstanceID()` が使えなくなったため、`GameObjectPool` は参照でプール内のオブジェクトを区別します。そのためコンポーネントが `Equals` をオーバーライドしていても影響を受けず、警告にはインスタンス ID の代わりにオブジェクト名を出します。同じコードは、パッケージが現在サポートする最も古いエディタである Unity 6000.3 でもコンパイルできます。
- `package.json` が、パッケージのコードが define シンボルの外で使う Unity パッケージと組み込みモジュールを宣言します。uGUI（`com.unity.ugui`）と UI、Audio、Particle System、JSONSerialize、AssetBundle、UnityWebRequest、UnityWebRequestTexture モジュール、さらにエディタツールが使う IMGUI、Image Conversion、Screen Capture モジュールです。uGUI を削除した、またはこれらのモジュールのいずれかを無効にしたプロジェクトでは、読み取り専用のパッケージ内でコンパイルエラーが出ていましたが、これからは Package Manager がそれらを有効なまま保ちます。オプション統合（UniTask、Addressables、Localization、Input System、Mobile Notifications）はこれまでどおり `dependencies` に含めず、それぞれの define シンボルの中でだけコンパイルされます。
- ファイルが一度も入ったことのないフォルダのメタデータ `Runtime/Prefabs.meta` が、Git インストールに含まれなくなりました。Git は空のフォルダを保存しないため、インストールにはフォルダのない `.meta` だけが入っていました。
- UniTask がインストールされている場合、`CoreBase.PrepareCoreAsync(CancellationToken)` の既定の実装は `async` を使わずに、完了済みの `UniTask<bool>` を返します。以前は `await` のない `async` メソッドだったため、コンパイラ警告 CS1998 が出て、呼び出すたびにステートマシンが作られていました。シグネチャと `protected virtual` はそのままなので、オーバーライドしたコードもそのままコンパイルできます。
- DI のライフサイクル callback は 1 つずつ個別に実行されます。サービスの `Initialize`、`Update`、`LateUpdate`、`Dispose` やコアの更新で起きた例外は `Debug.LogException` で記録され、残りのサービスとコアはそのフレームでもその後のフレームでも動き続けます。以前は 1 つのサービスが失敗すると、その後ろのサービスとコアがすべて止まり、`Initialize` に失敗したコアは `OnCoreInitialized` と `OnCorePrepared` を最後まで通知できませんでした。今はそのコアも両方を通知します。コアの初期化後に初めて resolve されたときに `Initialize` が例外を投げたサービスも、同じように記録されたうえで返されます。
- `CoreRoot` がコアを更新している途中で登録されたり外れたりするコア（たとえばサービスの `Update` でインスタンス化したコア）が、進行中のループの順序を変えなくなりました。以前はそのフレームで、あるコアが 2 回更新され、別のコアが飛ばされていました。新しいコアはこれまでどおりすぐに初期化され、更新ループには次のフレームから加わります。
- 基底クラスが宣言した `[Inject]` フィールドとプロパティが、private を含めて注入されます。派生型を対象にしたリフレクションでは基底クラスの private メンバーが見えず、そのメンバーはエラーもなく null のままで、必須のメンバーも検査されていませんでした。探索は `CoreBase`、`object`、エンジン自身の型で止まります。エディタの DI 検証ツールも同じメンバーを検査します。resolve できない必須の基底クラスメンバーは、コア自身のクラスにある必須メンバーと同じく、コアの開始時に "Inject failed" の例外を投げるようになり、そのコアは準備されなくなります。そのようなメンバーを持つ登録済みのサービスは resolve されるときに例外を投げ、`RegisterClass<T>()` で追加したサービスではそれが `ConfigureContainer` の中で起きるため、コアはまったく登録されません。空のままでよいメンバーには `[Inject(required: false)]` を付けてください。
- 1 つの登録（実装型、キー、ライフタイム）から得られるインスタンスは、どのサービス型で resolve しても同じです。キー付きのシングルトンはサービス型ごとに作られてインスタンスごとに `Initialize` と `Update` が実行され、スコープドの登録は 1 つのスコープ内でもサービス型ごとに別のインスタンスを返していました。1 つのサービス型に登録した複数のファクトリは `ResolveAll` でそれぞれ自分のインスタンスを作り、最初の resolve の後に登録したファクトリも反映されます。以前はシングルトンとスコープドのファクトリがすべて、最初のファクトリが作ったインスタンスを返していました。トランジェントのファクトリは影響を受けていませんでした。
- アプリケーションの終了が始まると（エディタでプレイモードを抜ける場合を含む）、`CoreRoot.Instance` は新しい `CoreRoot` を作らずに null を返します。ルートより後に破棄されるコアが、新しい `CoreRoot` オブジェクトを残さなくなりました。Unity はこれを "Some objects were not cleaned up when closing the scene" と報告していました。
- UniTask がない場合、準備中にコンポーネントが無効になったりオブジェクトが非アクティブになったりしたコアは準備を止め、両方が元に戻ると警告を 1 回出して準備を最初からやり直し、`OnPrepared` に到達します。以前は、オブジェクトが非アクティブになると Unity が準備中のコルーチンを止めるため、コアはずっと `IsPreparing` のままでした。コンポーネントだけを無効にした場合、以前は準備がそのまま進みましたが、現在はこの場合も準備を止めます。その後でオブジェクトを非アクティブにすると、それに気づく `OnDisable` が来ないままコルーチンが止まっていたためで、無効のまま残ったコアはもう準備を終えません。`PrepareCoreAsync` が返すルーチンは、それが yield するすべてのルーチンとともにコアの 1 つのコルーチンの中で実行されるため、止まった準備が後を継いだ準備と並んで進み続けることはありません。ただし、ルーチンが `StartCoroutine` で始めたコルーチンや待っている非同期処理はこれに含まれず、コンポーネントだけが無効な間も動き続けます。UniTask の経路は変わりません。
- `ObservableProperty<T>` に `[Serializable]` を付けました。これを継承する Observable 型には、すでにすべて付いていました。Unity 6.6 のシリアライズアナライザーは、Attribute サンプルの `ObservableFloat` のように、これらの型のフィールドごとに警告 UAC1002 を出していました。`_value` フィールドの名前と位置は変わらないため、シーンやアセットに保存済みの値はこれまでどおり読み込まれます。
- 新しく作った `ObservableList<T>` は空のリストで始まります。そのため最初の変更より前でも `Value` と `ReadOnly.Value` は null ではなく、即時通知を受ける購読者は空のリストを受け取ります。以前は、ほかのメンバーを初めて使ったときにようやくリストが作られていました。
- `ObservableProperty<T>` または `ObservableDictionary<TKey, TValue>` の `Subscribe(callback, notifyImmediately: true)` が呼んだコールバックが例外を投げると、例外が呼び出し元に届く前にそのコールバックの登録を取り消します。以前は呼び出し元がトークンを受け取れないため、コールバックは解除する手段のないまま購読され続け、その後の変更のたびに呼ばれていました。例外はこれまでどおり呼び出し元に届き、その後の変更通知が例外を投げる購読者を分離する動作も変わりません。
- Inspector で `ObservableDictionary<TKey, TValue>` を編集しても、エントリが上書きされたり初期化されたりしなくなりました。Inspector、シーン、JSON のどれから来た行でも、シリアライズされた複数の行が同じキーを持つ場合は最後の行ではなく最初の行が使われるようになったため、「+」で追加した行や新しい行に入力したキーが既存のエントリを置き換えることはありません。そうした行と、オブジェクトのキーが空の行はシリアライズを経てもリストに残り、ドロワーはキーを変えるか行を削除するまで、リストの下の警告でその行を示します。キーが重なる行は、ランタイムのコードがそのキーを削除すると一緒に削除されます。ドロワーはリストに増えた行を初期化しなくなったため、ランタイムの `Add` で追加された、Undo で戻った、または要素の複製で作られたエントリもキーと値を保ちます。そのために持っていたパスごとのサイズキャッシュもなくなりました。以前は新しい行がすべて既定のキーと値に初期化され、次のシリアライズで辞書から行が作り直されたため、新しい行が既定のキーのエントリを置き換えたあと消えていました。
- MVP の owner を閉じると、owner が先に閉じ終わる場合でも、たとえば owner が通常の `View` で子が `AnimationView` の場合でも、owner の view の下に host されたすべての子ウィンドウが unload されます。以前は owner が非表示になると子の close コルーチンが止まり、子は閉じる途中のまま残り続けました。`OnWindowClosed` も `OnWindowUnloaded` も発生せず、`UnloadFunc()` も実行されずプールにも戻らず、プールから取り出した owner を開き直すとその下に再び現れ、フォーカスを保持したまま `CloseFocused()` が何もしないこともありました。現在は、非表示になって close が途中で打ち切られた view を閉じたものとして扱うため、子は owner の次のフレームで unload されます。まだ loading 中の owner を強制 close する場合、たとえば `LoadFunc()` で子を開いたフレームに `CloseAll(true)` を呼ぶ場合は、子を閉じる前に owner を表示するようになったため、子もほかのウィンドウと同じように close を進めます。以前は非表示の owner の下で、Unity が子の close コルーチンの開始を拒否していました。非表示のまま閉じられる view、たとえば owner がまだ loading 中に直接閉じた子は、閉じる遷移を飛ばしてすぐに閉じた状態になります。
- `CloseAsync` は、トーストや通知のキューのように `OnWindowUnloaded` ハンドラーが同じ presenter タイプをすぐに開き直しても、自分が閉じたウィンドウが unload された時点で完了します。プールはそのハンドラーに同じ presenter インスタンスを返しますが、`CloseAsync` はそのインスタンスがマネージャーから離れるのを待っていたため、キューが続けて開いたウィンドウまで待ち、キューが埋まっている間は完了しませんでした。`OpenAsync` も同じ方法で自分が始めたオープンを追うようになったため、1 回のマネージャー更新の中で解放されて開き直されたウィンドウのせいで、後のオープンまで待つことはなくなりました。
- EditMode テストのようにプレイモードの外で最初のウィンドウを開いても、`InvalidOperationException` が発生しなくなりました。`MVPManager` はルートと自分で作った `EventSystem` への `DontDestroyOnLoad` を、Unity が許可するプレイモードでのみ呼びます。プレイモードの外でのそれ以外の動作は変わりません。`Dispose` は引き続き、Unity がプレイモードの外では拒否する `Object.Destroy` で破棄し、view はクラスに `[ExecuteAlways]` がある場合にのみそこで `OnDisable` を受け取ります。
- シーンに `EventSystem` がないときに `MVPManager` が作成する `EventSystem` が、Active Input Handling が有効にしている入力バックエンドの入力モジュールを受け取ります。他のパッケージの依存関係として Input System パッケージが入ったプロジェクトのように、"Input Manager (Old)" でパッケージがインストールされていると `InputSystemUIInputModule` を受け取っていましたが、このモジュールは Input System バックエンドが無効だと入力を何も読まないため、どの MVP view もクリックできませんでした。今後その組み合わせでは `StandaloneInputModule` を受け取ります。パッケージのある "Input System Package (New)" と "Both" は引き続き `InputSystemUIInputModule` を、パッケージのないプロジェクトは `StandaloneInputModule` を受け取ります。README に 4 つの組み合わせをまとめました。
- 開くアニメーションの途中で切り替えられて非表示になったタブパネルの奥のウィンドウのように、開いている途中で host や owner が非表示になったウィンドウが開いた状態に到達します。view が非表示になると open コルーチンが止まるため、ウィンドウは開く途中のまま残り続けました。`OpenAsync` は完了せず、タブが再び表示された後もウィンドウ自身の `CloseSelf()` のような強制でない `Close` は拒否され、`AnimationView` は非表示になったフレームの姿勢のままでした。今後は view が非表示になった時点で開く処理が終わります。残りの遷移は省略され、`OpenEnd()` が実行され、`AnimationView` は開いた姿勢になり、ウィンドウは次のマネージャー更新で開いたものとして扱われます。view が `base.OnDisable()` を呼ばずに `OnDisable` を override している場合は、マネージャーがこの開く処理を自ら終わらせます。
- 非表示または無効になった `AnimationHandler` が姿勢に合った時間係数を保ちます。画面の view はその姿勢のままなのに係数だけを閉じた姿勢である 0 に戻していたため、開いたまま非表示になってから再び表示された `AnimationView` は閉じるアニメーションなしにすぐ閉じていました。また、アニメーションの途中で非表示になったハンドラーは、そのフレームの姿勢で止まっていたのに対し、今後はそのアニメーションの終わりの姿勢になります。
- Addressables、Localization、Input System のないプロジェクトでも Template サンプルがコンパイルできます。生成された Addressables・Localization のキースクリプト、`ISCore`、そして Addressables シーンを読み込む、Addressables のラベルを読む、Input System のアクションアセットを解放する、入力アクションを更新するスクリプトが、対応する `TEMPLATE_*_SUPPORT` シンボルの外でそれらのパッケージを使っていたため、そのようなプロジェクトにサンプルをインポートするとサンプルのすべてのスクリプトがコンパイルできませんでした。パッケージが 1 つでもない場合、そのパッケージを必要とするサンプルの部分はパッケージがインストールされていないことをログに出します。
- Template サンプルのキーボードショートカットと Audio3D サンプルのマウスクリックが、サンプルに新しく追加された `SampleInput` クラスを通してプロジェクトが有効にしている入力バックエンドを読みます。Input System バックエンドが有効なら Input System を、そうでなければ Input Manager を読みます。以前は `UnityEngine.Input` を呼んでいたため、"Input System Package (New)" では毎フレーム `InvalidOperationException` が発生していました。
- Base, URP: Template・Attribute・ScreenEffect サンプルのシーンのボタン・トグル・スライダーが、Input System パッケージがないときも、パッケージがあって "Input Manager (Old)"、"Input System Package (New)"、"Both" のいずれのときも入力に反応します。これらのシーンの `EventSystem` には `InputSystemUIInputModule` があり、パッケージがないと Missing Script になり、"Input Manager (Old)" では入力を何も読みませんでした。現在の `EventSystem` には、Input Manager を読む `StandaloneInputModule` と、サンプルに新しく追加された `SampleInputModuleSelector` があります。このコンポーネントは、パッケージがインストールされていて Active Input Handling が "Input System Package (New)" か "Both" のとき、シーンの開始時にそのモジュールを `InputSystemUIInputModule` に置き換えます。`MVPManager` が自分で作成する `EventSystem` に適用する規則と同じです。3 つのサンプルはこのコンポーネントをそれぞれ 1 つずつ持ちます。そのため Attribute サンプルのスクリプトは、プロジェクトの `Assembly-CSharp` ではなく専用のアセンブリ `Mu3Library.Sample.Attribute` にコンパイルされ、このアセンブリはパッケージがインストールされている間 `ATTRIBUTE_INPUTSYSTEM_SUPPORT` を定義します。`InputSystemManager` を示す Template サンプルの `Sample_IS` シーンは、その機能を使うには引き続きパッケージと "Input System Package (New)" か "Both" が必要で、UI はすべての設定で反応します。
- Base, URP: Template・Attribute・ScreenEffect サンプルの TextMesh Pro テキストが、TMP Essential Resources のないプロジェクトで作成したプレイヤーでも描画されます。Template の Localization シーンでサンプルの NotoSans-Bold SDF とそのフォールバックを使っていた 3 つのテキストを除き、すべてのテキストがそのリソースの LiberationSans SDF フォントアセットを使っており、そのようなプロジェクトではテキストごとに `TMP_Settings` で `NullReferenceException` が発生し、何も表示されませんでした。TextMesh Pro が実行時に設定から読むのはフォントだけではありません。独自のスタイルシートを持たないテキストはそこにある既定のスタイルシートを読み、フォントアセットにない文字はフォールバックフォントを、フォールバックフォントアセットから描いた文字はマテリアルプリセットの設定を、折り返されるか切り詰められる中国語・日本語・韓国語のテキストは改行規則を読みます。TextMesh Pro のシェーダーもそのリソースにしか含まれていません。そこで各サンプルは、テキストが使うものを自分で持ちます。TextMesh Pro が Liberation Sans から作成したラテン文字 250 字の静的フォントアセット `Fonts/Sample Sans SDF.asset`、Normal スタイルを含む `Fonts/Sample Style Sheet.asset`、サンプル固有の名前を付けた TextMesh Pro のモバイル Distance Field シェーダー `Shaders/TMP_SDF-Mobile.shader` で、すべてのテキストがこのフォントアセットとそのマテリアル、スタイルシートを参照します。設定がないと TextMesh Pro はレイアウトに `preferredWidth`・`preferredHeight` も 0 として報告するため、レイアウトがサイズを取るテキスト 6 つ(WebRequest シーンのスクロールするログと Audio シーンのセクション見出し)に、Template サンプルに新しく追加された `SampleTextPreferredSize` を付けました。このコンポーネントは、そのようなプレイヤーで `TMP_Text.GetPreferredValues(width, height)` によりテキストを測ります。これがないとログをスクロールできず、見出しが小さくなっていました。Template サンプルの Localization シーンは、英語・日本語・韓国語の文字列を、ラテン文字・ハングル・かなをすべて含む `NotoSansKR-Bold SDF` 1 つで描画して折り返さず、この動的フォントアセットは実行時にフォント機能を読まなくなりました。各サンプルの `Third-Party Notices.txt` にライセンスを記載しました。フォントとそこから作成したフォントアセットは SIL Open Font License 1.1、シェーダーは Unity Companion License です。Editor では、TMP Essential Resources をインポートするまで TextMesh Pro は引き続きテキストを描画せず、インポートを提案します。サンプルのフォントにない文字を含むテキストにも、そのリソースが必要です。
- UtilWindow サンプルの `DependencyChecker.asset` は空のオブジェクトリストで始まります。リストの唯一の項目がリポジトリに一度も含まれたことのないシーンを指していたため、サンプルをインポートしたすべてのプロジェクトの Dependency Checker でその項目が "Missing" と表示されていました。これでこのアセットに解決できない参照はなくなりました。
- Template サンプルの Localization シーンは、カスタムコードを持つロケールがあってもロケールのドロップダウンを埋めます。`LocaleIdentifier.CultureInfo` は culture 表にないコードでは null のままで、サンプルはその英語名をそのまま参照していたため、`SetDropdownOptions` が `NullReferenceException` を投げてドロップダウンを空のままにしていました。これでそのようなロケールはコードで表示されます。
- エディター: Observable のドロワーは、インスペクト中のオブジェクトからドロワーのフィールドを読む代わりに、選択された各オブジェクトからプロパティパスをたどって編集対象のインスタンスを見つけます。`[Serializable]` クラスの中、配列やリストの要素、複数選択にある Observable フィールドでも、編集が適用され購読者に通知されるようになりました。以前は、シリアライズ可能なクラスの中のフィールドは編集のたびに `ArgumentException` を投げ、要素のフィールドは通知なしに変わり、複数選択での編集は最初のオブジェクトにしか通知しませんでした。値のドロワーは編集を先に適用し、その後で値が変わったインスタンスに通知します。
- Editor で Undo、Redo、プレハブの元に戻す操作が Observable の値を変えると、操作の直後にメインスレッドで、元に戻った値を購読者に通知します。Unity は復元したデータを Observable を通さずに生きているオブジェクトへ直接書き込むため、Attribute サンプルの `ObservableFloat` を表示するラベルのような購読者は、以前の値のままになっていました。Undo と Redo は、Inspector での編集が行われる場所である選択中のオブジェクトの Observable を対象とし、選択中の GameObject のコンポーネントも含みます。元に戻す操作は、元に戻したプレハブインスタンスを対象とします。数値、bool、char、文字列、列挙型、Unity オブジェクトの参照、またはそれらのフィールドだけでできた構造体を値に持つ Observable は、`Set` と同じく、復元で値が変わったときだけ通知し、そのようなキーと値を持つ `ObservableDictionary<TKey, TValue>` はインデクサーと同じ規則でエントリを比較します。Unity はリストやその他のオブジェクトをその場で詰め直すため、以前の内容とは比較できません。そのため `ObservableList<T>` や、そのような値を持つ Observable とディクショナリは、最後の通知の後に Unity がそのオブジェクトを逆シリアル化していれば、そのオブジェクトを対象とする Undo、Redo、元に戻す操作のたびに、内容が同じでも通知します。逆シリアル化そのものは引き続き購読者を呼び出さないため、シーンを読み込んだりプレハブをインスタンス化したりしても誰にも通知しません。そのために `ObservableProperty<T>` は `ISerializationCallbackReceiver` を明示的に実装し、そのコールバックは復元を記録するだけです。`ISerializationCallbackReceiver` を自ら実装する派生クラスはこのコールバックを置き換えるため、その復元は通知されません。EditMode テストが元に戻す操作も確認するようになりました。`PrefabUtility.RevertPropertyOverride`、`RevertObjectOverride`、`RevertPrefabInstance` はそれぞれ元に戻った値を通知し、元に戻す操作を Undo するとオーバーライドした値を再び通知し、元に戻す操作で値が変わらなかった Observable には通知しません。
- `PlaySfx` や `PlayEnvironment` がプールから取り出した、または最も古く再生中のサウンドから引き継いだ SFX・環境音のソースが、最大音量で再生されます。`FadeOutSfxAll`、`FadeOutFirstSfx`、またはその環境音版がプールに戻したソースはフェードアウトが終わった無音のままで、その後にそのソースで再生したサウンドは聞こえませんでした。`FadeInSfx` と `FadeInEnvironment` は今までどおり無音から始まります。
- 長さ 0 秒以下のオーディオフェードがすぐに反映されます。`TransitionBgm(clip, 0f)`、`FadeInSfx(clip, 0f)`、`FadeInEnvironment(clip, 0f)` は無音のままだったのに対し最大音量で再生され、`FadeOutBgm(0f)` のような 0 秒のフェードアウトは、ソースを一時停止・停止したりプールに戻したりする前に無音にします。
- `PlayBgm`、`PlayBgmForce`、`TransitionBgm` とその `WithKey`・非同期版は、`StopBgm` がすでにそうしていたように、再生中の BGM プレイリストを終了します。以前はプレイリストが動き続け、2 つのトラック間の間隔が終わると呼び出し側が始めたばかりのトラックを次のトラックに置き換え、決まった回数だけ再生するよう要求したトラックが終わるとプレイリストが再開しました。プレイリストは引き続き自分のトラックを再生し、プレイリストが再生中のクリップで `PlayBgm` を呼ぶと、プレイリストは各トラックを 1 回しか再生しないため、そのクリップを要求した設定で最初から再生し直します。プレイリストの外でフェードアウト中のクリップで `PlayBgm` を呼ぶと(たとえば `FadeOutBgm` の直後)、フェードをキャンセルしてそのクリップを最大音量で再生し続けます。以前は呼び出しが無視され、フェードがクリップを一時停止していました。
- `HostOptions.Host` が非アクティブな場合のように、非表示の host の下で開いたウィンドウが開いた状態に到達します。Unity が open コルーチンの開始を拒否してエラーを記録したため、ウィンドウは開く途中のまま残り続けました。`OpenAsync` は完了せず、強制でない `Close` は無視され、そのウィンドウがフォーカスを持ったまま `CloseFocused()` が何もしないこともありました。今後は開く遷移の待機を省略します。`OpenStart()` と `OpenEnd()` が続けて実行され、`AnimationView` はすぐに開いた姿勢になり、host が表示されるとウィンドウは完全に開いた状態で現れます。host が非表示のまま閉じると、`AnimationView` は同じように閉じた姿勢になるため、次に開くときは再びアニメーションします。
- owner が先に閉じ終わっても、その下に host された子ウィンドウは、子の view が `base.OnDisable()` を呼ばずに `OnDisable` を override していても unload されます。view が非表示になると close が途中で途切れますが、そうした close をマネージャーが次の更新で自ら終わらせるため、上で説明した unload はその呼び出しに依存しなくなりました。
- EditMode テストのようにプレイモード外で `AudioManager` のルートを作っても、`InvalidOperationException` が発生しなくなりました。`MVPManager` と同じく、`DontDestroyOnLoad` はプレイモードでのみ呼びます。
- UniTask がインストールされている場合、`GetResultAsync`、`PostResultAsync`、`GetDownloadSizeResultAsync` は、401、404、500 のような HTTP エラーレスポンスに、コールバック API と同じくそのレスポンスの `StatusCode` と `ResponseHeaders` で答えます。そのため呼び出し側は、期限切れのログインと存在しないリソースを区別し、`Retry-After` ヘッダーを読めます。UniTask はこのようなレスポンスで例外を投げ、マネージャーはそれを予期しない失敗として扱って、ステータスコード -1、ヘッダーなし、ログには例外という結果を返していました。接続が拒否された場合のように応答を受け取れなかったリクエストは、こちらもコールバック API と同じくステータスコード 0、ヘッダーなしで答え、どちらの場合も失敗したリクエストをエラーとして記録するようになりました。リトライとキャンセルの動作は変わりません。
- 開始した後に失敗した Addressables のシーンロードを、「追加」で説明した `OnSceneLoadFailed` で通知します。以前はローダーがログを残すだけだったため、ロード開始イベントで表示してロード完了イベントで閉じるローディング画面が、いつまでも残っていました。
- `UpdateCatalogs` と `UpdateCatalogsAsync` は、自分の `autoReleaseHandle` を、ハンドルを解放するかどうかとして Addressables に渡します。この値がバンドルキャッシュ整理のパラメーターに入っていたため、既定の呼び出しで誰も頼んでいないキャッシュ済みバンドルが削除され、キャッシュを整理できない環境では、成功した更新が null を返して既知のキーを更新しませんでした。`autoReleaseHandle: false` では、ハンドルが 2 回解放されていました。バンドルキャッシュは、「追加」で説明したオーバーロードを通したときだけ整理されるようになりました。`CheckForCatalogUpdatesAsync` と `UpdateCatalogsAsync` は、結果を完了コールバックの中で受け取り、これまでどおりプレイヤーループで再開します。以前は Addressables がハンドルを解放した後、1 フレーム遅れてハンドルを読んでいたため、リモートカタログを相手にする場合のように確認や更新が非同期で終わるたびに "Attempting to use an invalid operation handle" を投げ、成功した更新でも既知のキーが更新されませんでした。
- `autoReleaseHandle: true` で呼んだ `CheckForCatalogUpdates`、`UpdateCatalogs` とその UniTask 版は、Addressables が返したハンドルを Addressables が解放しない場合に自分で解放します。Addressables が自動解放するのはカタログ操作そのものだけです。先に待つものがあるとき、つまり自身の初期化や、まだカタログ更新を把握していない更新で自分から始める確認を待つときは、その操作を包むチェーン操作を返し、このチェーンは解放しません。Addressables の初期化が終わる前のすべての確認と更新、そして先行する確認が更新を見つけていないすべての更新（既定の `UpdateCatalogs` 呼び出しを含む）でこれが起き、チェーンは保持していた操作とともにメモリに残っていました。マネージャーはコールバックの後、次の ResourceManager の更新で、つまり Addressables が自動解放するものを解放した後にハンドルをもう一度確認し、まだ有効なら解放するようになったため、どのハンドルも 1 回だけ解放されます。「変更」で説明したとおり、更新はマネージャーの初期化が終わるまで Addressables に届かなくなったため、Addressables がその更新のために始める確認が、マネージャーの届かないチェーンの中に残ることはなくなりました。
- `ChangeLocaleAsync` は、ロケールの変更が終わってから完了します。つまり Localization パッケージが、テーブルのプリロードを含めて新しいロケールで初期化をやり直し、そのロケールについて `OnLocaleChanged` を発生させた後です。`IsLocaleChanging` はそれまで true のままで、`CancelChangeLocale()` は選択をそのままにして待機を終えます。以前は、パッケージがすぐに完了させてしまう選択ロケールのハンドルを待っていたため、テーブルがまだ読み込み中で `OnLocaleChanged` も発生する前の、呼び出したフレームで完了していました。すでに選択されているロケールを選んでも何も再開しないため、呼び出しはすぐに完了します。ただし、最初の呼び出しがまだ待っているロケールで 2 回目の呼び出しをした場合のように、初期化やそのロケールの通知がまだ進行中なら、それも待ちます。
- `InputSystemManager.StartInteractiveRebind` は、リバインドが完了したとき、キャンセルされたとき、開始できなかったときに、アクションの有効状態をリバインド前に戻します。無効にしたアセット内のアクションをリバインドすると、そのアクションだけが有効のまま残っていました。"2D Vector" のようなコンポジットを指すバインディングインデックスは、範囲外のインデックスと同じく、アクションに触れる前に弾かれ、エラーログと null で答えます。以前は Input System の例外が外に出て、アクションは無効のまま残っていました。
- `EaseInOutQuadD` や `GetEasingFunctionDerivative(Ease.EaseInOutCubic)` のような `EaseInOut` イージング関数の導関数が、そのイージング関数の傾きを返すようになりました。各 `EaseInOut` 関数は前半と後半を 2 倍に引き延ばした時間で計算しますが、`EaseInOutSineD` 以外のすべての導関数がこの係数 2 を落としていたため、そこから求めた速度は実際の半分でした。`EaseInOutElasticD` は引き延ばした時間も反映せず位相も誤っていたため、曲線にまったく沿わない値を返し、`SpringD` は項の 1 つを 5 倍強く引いていました。EditMode テストが、すべての `EasingFunction.Ease` の種類をそのイージング関数の中心差分による導関数と比較するようになりました。半分になった速度を補うためにこれらの値を 2 倍にしていたコードは、その補正をやめる必要があります。
- エディター: `ScriptBuilder` が 1000 行で出力を打ち切らなくなりました。Resources アセットがおよそ 450 個以上ある Resources パススクリプトや、アクションがおよそ 160 個以上ある Input System 名前スクリプトは、クラスの途中で終わったまま "generated" のログとともにそのまま保存され、CS1513 でコンパイルに失敗していました。出力の長さには制限がなくなり、自分自身を含むブロックを止めるため、`MaxNestingDepth` より深く入れ子になったコードブロックはビルドしません。そのため、またはコンテンツ項目が null か、以前は警告を出して飛ばしていた未対応の型であるためにブロックを最後まで構築できないとき、`Build` はスクリプトの一部を返す代わりに `InvalidOperationException` を投げます。`Build` を直接呼び出すコードは、この例外を捕捉するか `TryBuild` を使ってください。Resources パスと Input System のエクスポーター、MVP Helper は `TryBuild` を使い、エラーを記録してファイルを書き込みません。`AppendStackCountMax` はもう効果がないため obsolete になり、`Build` は行数をログに出さなくなりました。
- エディター: MVP Helper が既定の設定のままでもコンパイルできるスクリプトを生成します。名前空間を空にすると、名前のない `namespace` を書く代わりに名前空間ブロックなしで 4 つのスクリプトを書き、既存の型も、一度も見つからなかった `.{名前}` ではなくグローバル名前空間で探します。`My Popup` のように有効な C# 識別子でないスクリプト名や名前空間では **Create MVP Components** が無効になり、その理由が表示されます。前後の空白は無視されます。既存のスクリプトファイルを置き換える前には確認を求め、上書きをキャンセルするとスクリプトを 1 つも書き込みません。UtilWindow サンプルの `MVPHelper.asset` は、保存フォルダー、スクリプト名、名前空間が空で **Ignore Type Overlap** がオフの状態で始まります。以前は Template サンプルの `LinkParent` スクリプトを指していたため、両方のサンプルをインポートしたプロジェクトでは 1 回のクリックでそれらが空の雛形に置き換わっていました。
- エディター: Resources Path、InputSystem Data、Addressable Group Data、Localization Data の各エクスポーターが、MVP Helper と同じく名前空間を検査します。`My Game`、`Game.`、`1st`、`class` のように、C# 識別子を `.` でつないだ形でない名前空間を入力すると、エクスポーターのほかの入力チェックと同じく、生成ボタンの代わりにその理由を示す警告が表示されます。前後の空白は無視されます。以前は検査せずにそのまま `namespace` に書き込んでいたため、保存したスクリプトがそのアセンブリでコンパイルできませんでした。空の名前空間では、これまでどおり名前空間ブロックなしでスクリプトを生成します。
- エディター: `ButtonInvoke` のボタンを描画する fallback Inspector が、`CreateInspectorGUI` を通じて UI Toolkit で UI を構築するようになりました。Unity の既定の Inspector を描画し、その下にボタンを追加します。この Inspector は `ButtonInvoke` を使うかどうかに関係なく、独自の Custom Inspector を持たないすべての `MonoBehaviour` と `ScriptableObject` を描画しますが、それを IMGUI で描画していたため、Base をインストールすると、他のパッケージの UI Toolkit ドロワーのように `CreatePropertyGUI` だけを実装したプロパティドロワーを使うフィールドが、そのようなすべての Inspector で "No GUI Implemented" と表示されていました。そうしたドロワーが描画されるようになり、IMGUI のドロワーは Unity 自身の既定の Inspector と同じようにその中で引き続き動作し、複数オブジェクトの編集とボタンもこれまでどおり動作します。`ButtonInvokeEditorBase` を継承して `OnInspectorGUI` をオーバーライドしたエディターは、その場合 `CreateInspectorGUI` が null を返すため、引き続きそのメソッドで描画されます。`OnInspectorGUI` を直接呼び出すツールには、引き続き IMGUI 版が描画されます。README に fallback Inspector の説明があります。
- `AddressablesManager` のカタログの確認と更新（UniTask 版を含む）は、Addressables の中で重ならなくなりました。Addressables は新しい確認を始めるたびに、まだ保持している確認ハンドルを解放します。カタログ更新を把握していない更新が自分から始める確認も同じです。そのため、最初の確認が終わる前に呼んだ 2 回目の確認や、確認のコールバックの中で呼んだ更新が、同じハンドルを 2 回解放していました。コールバックは結果を受け取れず、確認操作は 2 回破棄され、そのとき ResourceManager の更新の外へ出た例外が以降のすべての更新を止めたため、そのセッションの Addressables の操作はもう終わりませんでした。呼び出しは、呼んだ順に 1 つずつ Addressables に届くようになりました。別の呼び出しの実行中に呼んだ呼び出しは（そのコールバックの中で呼んだものを含め）、その呼び出しのコールバックの次の ResourceManager の更新で、つまりそのハンドルが整理された後に始まります。`autoReleaseHandle: false` で求めたハンドルも、コールバックの直後ではなくその更新で解放されます。`Dispose` は、まだ Addressables に届いていないカタログ呼び出しを null で通知するため、await した `CheckForCatalogUpdatesAsync` や `UpdateCatalogsAsync` がいつまでも待つことはなく、Addressables がすでに実行している呼び出しはこれまでどおり終わります。Addressables に届く前に例外を投げた呼び出しはログに残して null で通知し、その後の呼び出しにも順番が回ります。
- `AddressablesManager.Dispose()` は初期化ハンドルを解放しなくなりました。Addressables は初期化が終わるとその操作を自分で解放し、実行中の初期化は参照を加えずにすべての呼び出し元へ返すため、マネージャーが参照を持ったことはありません。初期化の途中で、または終わった初期化を Addressables が手放す前に破棄されると、操作を 1 回多く解放し、操作は自分の完了の中で破棄されて、マネージャーの後に登録されたコールバックがそれを読めませんでした。`Dispose` は完了ハンドラーも実際に外すようになりました。ハンドラーは型のないハンドルを通して登録されていて、その `Completed` イベントはすべてのハンドラーを包むため、base/0.24.0 で加えた削除は一度も一致せず、`Dispose` の後の完了がまだ破棄済みのマネージャーに届いていました。
- `Addressables.InitializeAsync` が例外を投げたとき、`AddressablesManager.IsInitializing` は false のままになるため、以降の初期化の呼び出しやカタログ更新は、始まってもいない初期化を待たずに新しく試みます。

## [urp/0.4.0] - 2026-10-31

### 追加
- Base, URP, Watermelon Game: 各パッケージのルートに、リポジトリの `LICENSE` と同じ MIT ライセンス全文を収めた `LICENSE.md` が入ります。Git インストールはパッケージフォルダだけを受け取るため、これまではライセンスファイルなしでインストールされていました。各 `package.json` は `"license": "MIT"` も宣言し、Package Manager がリポジトリを指すよう、`documentationUrl` を README に（Watermelon Game はランタイム API を説明するパッケージの README に）、`changelogUrl` をルートの `CHANGELOG.md` に設定します。ルートの `CHANGELOG.md` には、パッケージ内の `CHANGELOG.md` が参照するだけの完全なリリースノートがあります。

### 変更
- Base, URP, Watermelon Game: 3 つのパッケージは、サポートする最も古いエディタとして Unity 6000.3 を宣言します（`package.json` の `"unity": "6000.3"`、以前は `"6000.0"`）。README のバッジ（6000.3+）と要件（Unity 6.3）もこれに合わせました。URP パッケージはもともと Unity 6000.3 を要求する URP 17.3.0 に依存しており、Watermelon Game は URP パッケージに依存するため、以前の下限はこれらの依存関係と矛盾していました。Base も 6000.3 より古いエディタでコンパイルされたことはありませんでした。3 つのパッケージは Unity 6000.3.17f1 で、そのエディタに同梱された Unity パッケージのバージョン（URP 17.3.0 と uGUI 2.0.0 を含む）でコンパイルでき、EditMode テストも通るため、依存バージョンはそのままです。Unity 6000.0〜6000.2 はサポート対象外になりました。

### 削除
- パッケージの `Mu3Library.URP.Editor` アセンブリ定義と ScreenEffect サンプルの `Mu3Library.URP.Sample.ScreenEffect.Editor` を削除しました。どちらもスクリプトがなく、パッケージをインストールした、またはサンプルをインポートしたすべてのプロジェクトで同じ警告が出ていました。スクリプトのないアセンブリは一度もコンパイルされていないため、これらを参照しても効果はありませんでした。
- URP がインストールされているときに `Mu3Library.URP.asmdef` が `versionDefines` で定義していた `MU3LIBRARY_URP_SUPPORT` Define シンボルを削除しました。このシンボルを読むコードはなく、URP はパッケージの必須の依存関係なので、シンボルは常に定義されており、このシンボルで囲まれたコードもありませんでした。`versionDefines` のシンボルはそのアセンブリの中にだけ存在するため、アセンブリ定義参照で追加したスクリプトのように `Mu3Library.URP` にコンパイルされるコードだけがこのシンボルを参照できました。そのようなコードがこのシンボルを判定している場合は、Player Settings の Scripting Define Symbols などで自分で定義する必要があります。

### 修正
- Base, URP: Template・Attribute・ScreenEffect サンプルのシーンのボタン・トグル・スライダーが、Input System パッケージがないときも、パッケージがあって "Input Manager (Old)"、"Input System Package (New)"、"Both" のいずれのときも入力に反応します。これらのシーンの `EventSystem` には `InputSystemUIInputModule` があり、パッケージがないと Missing Script になり、"Input Manager (Old)" では入力を何も読みませんでした。現在の `EventSystem` には、Input Manager を読む `StandaloneInputModule` と、サンプルに新しく追加された `SampleInputModuleSelector` があります。このコンポーネントは、パッケージがインストールされていて Active Input Handling が "Input System Package (New)" か "Both" のとき、シーンの開始時にそのモジュールを `InputSystemUIInputModule` に置き換えます。`MVPManager` が自分で作成する `EventSystem` に適用する規則と同じです。3 つのサンプルはこのコンポーネントをそれぞれ 1 つずつ持ちます。そのため Attribute サンプルのスクリプトは、プロジェクトの `Assembly-CSharp` ではなく専用のアセンブリ `Mu3Library.Sample.Attribute` にコンパイルされ、このアセンブリはパッケージがインストールされている間 `ATTRIBUTE_INPUTSYSTEM_SUPPORT` を定義します。`InputSystemManager` を示す Template サンプルの `Sample_IS` シーンは、その機能を使うには引き続きパッケージと "Input System Package (New)" か "Both" が必要で、UI はすべての設定で反応します。
- Base, URP: Template・Attribute・ScreenEffect サンプルの TextMesh Pro テキストが、TMP Essential Resources のないプロジェクトで作成したプレイヤーでも描画されます。Template の Localization シーンでサンプルの NotoSans-Bold SDF とそのフォールバックを使っていた 3 つのテキストを除き、すべてのテキストがそのリソースの LiberationSans SDF フォントアセットを使っており、そのようなプロジェクトではテキストごとに `TMP_Settings` で `NullReferenceException` が発生し、何も表示されませんでした。TextMesh Pro が実行時に設定から読むのはフォントだけではありません。独自のスタイルシートを持たないテキストはそこにある既定のスタイルシートを読み、フォントアセットにない文字はフォールバックフォントを、フォールバックフォントアセットから描いた文字はマテリアルプリセットの設定を、折り返されるか切り詰められる中国語・日本語・韓国語のテキストは改行規則を読みます。TextMesh Pro のシェーダーもそのリソースにしか含まれていません。そこで各サンプルは、テキストが使うものを自分で持ちます。TextMesh Pro が Liberation Sans から作成したラテン文字 250 字の静的フォントアセット `Fonts/Sample Sans SDF.asset`、Normal スタイルを含む `Fonts/Sample Style Sheet.asset`、サンプル固有の名前を付けた TextMesh Pro のモバイル Distance Field シェーダー `Shaders/TMP_SDF-Mobile.shader` で、すべてのテキストがこのフォントアセットとそのマテリアル、スタイルシートを参照します。設定がないと TextMesh Pro はレイアウトに `preferredWidth`・`preferredHeight` も 0 として報告するため、レイアウトがサイズを取るテキスト 6 つ(WebRequest シーンのスクロールするログと Audio シーンのセクション見出し)に、Template サンプルに新しく追加された `SampleTextPreferredSize` を付けました。このコンポーネントは、そのようなプレイヤーで `TMP_Text.GetPreferredValues(width, height)` によりテキストを測ります。これがないとログをスクロールできず、見出しが小さくなっていました。Template サンプルの Localization シーンは、英語・日本語・韓国語の文字列を、ラテン文字・ハングル・かなをすべて含む `NotoSansKR-Bold SDF` 1 つで描画して折り返さず、この動的フォントアセットは実行時にフォント機能を読まなくなりました。各サンプルの `Third-Party Notices.txt` にライセンスを記載しました。フォントとそこから作成したフォントアセットは SIL Open Font License 1.1、シェーダーは Unity Companion License です。Editor では、TMP Essential Resources をインポートするまで TextMesh Pro は引き続きテキストを描画せず、インポートを提案します。サンプルのフォントにない文字を含むテキストにも、そのリソースが必要です。
- ScreenEffect サンプルの `ScreenEffectCore.OnDestroy` が自身の後片付けの後に `base.OnDestroy()` を呼ぶため、破棄されたコアは `CoreRoot` から外れてサービスを解放します。以前は同じセッションでシーンを読み込み直すと "Core is already exist" が記録され、新しいコアが初期化されませんでした。
- Grayscale、GaussianBlur、DepthOutline、Shake の 4 種類のスクリーンエフェクトがプレイヤービルドで動作します。パッケージに新しく追加した `Runtime/Resources/Mu3Library.URP/ScreenEffectShaders.asset` がこれらのエフェクトのシェーダーを参照し、各エフェクトはこのアセットからシェーダーを取得します。以前はエフェクトが `Shader.Find` で名前だけを頼りにシェーダーを探しており、ビルドに含まれるものがどれもそのシェーダーを参照していなかったため、プロジェクトが Always Included Shaders に手作業で追加しない限り、プレイヤーにはシェーダーが含まれず、どのエフェクトも何も描画しませんでした。現在はプロジェクト側の設定は不要で、すでにその一覧に追加してあるシェーダーもそのまま動作します。アセットが Resources フォルダーにあるため、パッケージをインストールしたプロジェクトのプレイヤービルドには常に 4 つのシェーダーが含まれます。プロジェクトが独自のシェーダーを使うために `ScreenPassBase` から派生したパスは引き続き名前でシェーダーを探すため、そのシェーダーはプロジェクトがビルドに含める必要があります。
- シェーダーが見つからないスクリーンエフェクトは、プレイセッションごとにシェーダー名 1 つにつきエラーを 1 回だけ記録し、そのパスはそれ以上シェーダーを探しません。以前はパスがマテリアルを要求するたびに探し直して記録し直しており、有効なエフェクトはすべて毎フレーム、カメラごとにマテリアルを要求していました。エラーメッセージには、シェーダーをビルドに含める方法が示されます。プロジェクトが後から読み込むシェーダー（たとえば AssetBundle から）を使うために派生したパスは、そのシェーダーを読み込んだ後に作成する必要があります。
- ScreenEffect サンプルのシーンの Global Volume にボリュームプロファイルがありません。サンプルに含まれない `UnityProject_URP` 開発プロジェクトの `SampleSceneProfile.asset` を参照していたため、サンプルをインポートしたプロジェクトではプロファイルが "Missing" と表示され、シーンはそのプロファイルのポストプロセスなしで描画されていました。これでシーンは開発プロジェクトのアセットを参照しません。開発プロジェクトでもそのプロファイルの Bloom、Vignette、Tonemapping なしで描画されますが、4 種類のスクリーンエフェクトはこのボリュームを使わないため、これまでどおり動作します。

## [game/watermelon/0.7.0] - 2026-10-31

### 追加
- `InputHandler.OnApplicationFocus(bool)` と `InputHandler.OnApplicationPause(bool)` は `protected virtual` で、「修正」で説明するとおり、アプリがフォーカスを失ったときや一時停止したときに進行中のドラッグをキャンセルします。独自の `OnApplicationFocus` や `OnApplicationPause` を宣言している `InputHandler` のサブクラスは、これらをオーバーライドして基底メソッドを呼び出してください。それまではコンパイラが警告 CS0114 を出し、そのハンドラーではドラッグがキャンセルされません。
- Base, URP, Watermelon Game: 各パッケージのルートに、リポジトリの `LICENSE` と同じ MIT ライセンス全文を収めた `LICENSE.md` が入ります。Git インストールはパッケージフォルダだけを受け取るため、これまではライセンスファイルなしでインストールされていました。各 `package.json` は `"license": "MIT"` も宣言し、Package Manager がリポジトリを指すよう、`documentationUrl` を README に（Watermelon Game はランタイム API を説明するパッケージの README に）、`changelogUrl` をルートの `CHANGELOG.md` に設定します。ルートの `CHANGELOG.md` には、パッケージ内の `CHANGELOG.md` が参照するだけの完全なリリースノートがあります。
- `BoardItemsConfig.IsComplete()` は、最初の 11 個のアイテムエントリがすべてアイテムを作れるかどうか、つまりエントリが存在してスプライトを持っているかどうかを返し、`IsComplete(List<int>)` はアイテムを作れないエントリのインデックスも返します。ボードと `BoardConfig` はこれを使って、そのようなカタログを拒否し、報告します。詳しくは「修正」に記載しています。
- `InputHandler.OnTouchCanceled`、`BoardArea.OnTouchCanceled`、`BoardController.OnDragCancel(Vector2)` は、離す前に取り上げられたドラッグを、`InputHandler` がそのドラッグについて最後に報告した画面位置とともに通知します。この位置はボードの外の場合もあります。「修正」で説明しています。
- 既定で有効な `InputHandler.IgnorePressOverUI`（**Ignore Press Over UI** フィールド）は、UI の上で押した入力がドラッグを始めないようにします。「変更」で説明しています。`InputHandler.DragStartFilter` を使うと、プロジェクト独自のルールで押下を止められます。マウスの押下とタッチがドラッグを始める前に毎回その画面位置で問い合わせ、追加したすべての関数が true を返す必要があります。サブクラスでは代わりに `protected virtual` の `CanStartDrag(Vector2)` と `IsPointerOverUI(Vector2)` をオーバーライドできます。
- `InputHandler` は `protected virtual` の `IsMousePresent`、`MousePosition`、`GetMouseButtonDown()`、`GetMouseButton()`、`TouchCount`、`GetTouch(int)` を通して入力を読むため、サブクラスで別の入力ソースからボードを操作できます。`BoardArea` は、自分の GameObject にすでにあるサブクラスを使い、`InputHandler` を追加しません。
- `IGuardedBoardCommand`（`Mu3Library.Game.WatermelonGame.Board.Command`）は、1 つのステップの中で複数のコマンドを進めるコマンドのための任意のインターフェースです。ボードはこのコマンドを受け取るときにガードを渡し、ガードはボードが実行中でなくなると false になります。`CompositeBoardCommand` がこれを実装します。自身が含むグループにガードを渡し、`protected` の `CanContinueStep()` で、派生したグループが現在のステップでもう 1 つコマンドを進めてよいかを伝えます。ボードが実行中でなくなったか、そのステップの中でグループ自身がキャンセルまたは破棄された場合は進められません。`IBoardCommandContext` は変わりません。

### 変更
- Base, URP, Watermelon Game: 3 つのパッケージは、サポートする最も古いエディタとして Unity 6000.3 を宣言します（`package.json` の `"unity": "6000.3"`、以前は `"6000.0"`）。README のバッジ（6000.3+）と要件（Unity 6.3）もこれに合わせました。URP パッケージはもともと Unity 6000.3 を要求する URP 17.3.0 に依存しており、Watermelon Game は URP パッケージに依存するため、以前の下限はこれらの依存関係と矛盾していました。Base も 6000.3 より古いエディタでコンパイルされたことはありませんでした。3 つのパッケージは Unity 6000.3.17f1 で、そのエディタに同梱された Unity パッケージのバージョン（URP 17.3.0 と uGUI 2.0.0 を含む）でコンパイルでき、EditMode テストも通るため、依存バージョンはそのままです。Unity 6000.0〜6000.2 はサポート対象外になりました。
- Unity 6.4 で `FindFirstObjectByType` が非推奨になったため、サンプルの `WatermelonGameManager` は `FindAnyObjectByType` で `BoardController` を探します。サンプルシーンのボードは 1 つだけなので、結果は同じです。
- UI の上で押した入力は、ボードのドラッグを始めなくなりました。そのため、ボードの上に描かれたポーズボタンやアイテムボタンを押しても、保持中のアイテムがついて来て、離したときに落ちることはありません。`InputHandler` は押した位置を現在の `EventSystem` でレイキャストし、このレイキャストは uGUI のキャンバスと UI Toolkit のパネルに届きます。UI Toolkit のパネルに届くのは、その `EventSystem` に入力モジュールがあり、UI Toolkit 連携が有効な間（既定）だけです。`PhysicsRaycaster` や `Physics2DRaycaster` が当てたものはシーンオブジェクトなので数えず、`EventSystem` がなければどの押下も止めません。ボードを覆う全画面のレイキャストターゲットは、すべての押下を止めるようになります。以前の動作を保つには **Ignore Press Over UI** をオフにします。
- Input System パッケージがインストールされた "Both" では、`InputHandler` は Input Manager ではなく Input System を読みます。"Input System Package (New)" と同じで、「修正」で説明しています。`OnTouchBeganHandler`、`OnTouchMovedHandler`、`OnTouchEndedHandler` が受け取る `Touch` を読むサブクラスは、このとき `fingerId` として Input System のタッチ ID を受け取ります。この値は新しいタッチで再利用されません。
- サンプルの `item_box_background.png` を、ピクセルを変えずに再圧縮し、1.8 MiB から 1.0 MiB にしました。

### 修正
- `package.json` が、ランタイムが使う Physics 2D、Audio、JSONSerialize モジュールも宣言します。
- ゲーム中にポーズメニューや画面遷移のためにボードの階層を非表示にしても、すべてのアイテムがそのまま残ります。`BoardItem.OnDisable` がアイテムをアイテムプールに戻すときと同じようにリセットしていたため、階層を再び表示すると、ボード上のすべてのアイテムとプレイヤーが保持中のアイテムがインデックス、スプライト、コライダー、物理状態を失っていました。これらのアイテムは、動かず、合成されず、ゲームを終わらせず、スナップショットにも入らない見えない障害物としてボードに残り、`SetBoardConfig` は次の `Prepare` まですべての設定を拒否していました。`OnDisable` はアイテムに手を加えなくなりました。メソッドは `protected virtual` のまま残るため、`base.OnDisable()` を呼ぶオーバーライドも引き続きコンパイルできます。アイテムプールに戻るアイテムは、ボードがプールに入れる前に自らリセットするため、これまでどおりリセットされます。
- `OnItemMerged` や `OnScoreChanged` のハンドラーで `GameEnd()` や `Prepare()` を呼ぶと、ボードはそのフレームでそれ以上アイテムを渡しません。以前は、これらのイベントを発生させるコマンドの後も `Update` が続いたため、`OnGameEnded` の後や `GameStart()` の前にプレイヤーの手へ新しいアイテムを渡すことがあり、続くドラッグが実行中でないボードにそのアイテムを落として、`SpawnCount` を増やし、ドロップ音を鳴らし、`OnItemDropped` を発生させていました。`OnDragging` と `OnDragEnd` も、実行中でないボードでは保持中のアイテムをそのままにします。
- `OnItemMerged` や `OnScoreChanged` などボードコマンドのイベントのハンドラーが `GameEnd()` や `Prepare()` を呼ぶと、ボードはそのフレームでそれ以上コマンドを進めません。そのため、終了したゲームのスコアとイベントは終了時のまま残ります。以前は後に続くコマンドも自分のステップを進めたため、同じフレームで見つかった 2 つ目の合成がペアをボードから取り除き、終了したゲームのスコアに点数を加え、`OnGameEnded` の後に別の最終スコアで `OnScoreChanged` を発生させ、`OnItemMerged` で通知されていました。イベントを発生させたコマンドは引き続き実行中のステップを終えるため、`OnScoreChanged` のハンドラーがゲームを終了させた合成も、合成後のアイテムをボードに置いて `OnItemMerged` を通知します。`GameEnd()` の後に残ったコマンドは進められないまま `Commands` に残り、`Prepare` が破棄します。protected の `UpdateCommands()` も、実行中でないボードで呼ぶと何も進めません。`EnqueueCommand` がすでにそのように説明しています。`SequenceCommand` と `ParallelCommand` も、追加に記した `IGuardedBoardCommand` を通じて、含むコマンドの間で同じように止まります。グループの中でイベントを発生させたコマンドは進めていたステップを終え、グループはそのフレームにそれ以上コマンドを進めません。そのため、シーケンスで合成の後に続くステップや、グループ内の 2 つ目の合成は、終了したゲームにスコアを加えることも、通知されることもありません。ボードの外で `BoardCommandRunner` によって実行するグループは、引き続きそのステップのコマンドをすべて進めます。
- 合成が発生させるイベント（`OnScoreChanged`、`OnItemRemoved`、`OnItemAdded`、`OnMergeComboChanged` など）のハンドラーが `Prepare()` を呼ぶと、その合成は残りのステップを飛ばします。`Prepare` は実行中の合成を、合成していたボードと一緒に破棄しますが、合成はそのまま続いていました。そのため、復元したボードのアイテムを再び取り除くことがあり、合成後のアイテムを新しいボード（復元したボードを含む）に置き、その合成を新しいボードの `MergeCount` に数え、`OnBoardPrepared` の後に `OnItemMerged` を発生させていました。これらのハンドラーから呼んだ `GameEnd()` では、これまでどおり合成は進めていたステップを終えます。
- `RemoveItemsCommand` と `PromoteItemCommand` も、自身が発生させるイベントのハンドラーが `Prepare()` を呼ぶと残りのステップを飛ばし、ボードの `TryReplaceItem` と `AddScore` はハンドラーがボードを準備し直した時点で止まります。以前は、除去コマンドが取り除いたアイテムのスコアを新しいボードに加え続け、復元したボードのアイテムを再び取り除くことがありました。昇格コマンドは新しいボードにスコアを加え、`TryReplaceItem` は `OnItemRemoved` のハンドラーがボードを準備すると代わりのアイテムを新しいボードに置いていました（現在は置かずに false を返します）。`AddScore` は `OnScoreChanged` のハンドラーがボードを準備すると `OnBoardPrepared` の後に `OnScoreAdded` を発生させ、その値は新しいボードの開始スコアから以前のスコアを引いたものだったため、新しいボードが以前のスコアより低く始まると負の値でした。これらのハンドラーから呼んだ `GameEnd()` では、これまでどおりコマンドは進めていたステップを終えます。
- ボード自身のステップも、自身が発生させるイベントのハンドラーが `Prepare()` を呼ぶと（スナップショットの復元を含む）そこで止まります。以前は、離す操作の途中で `OnHoldingItemChanged`、`OnHoldingItemMoved`、`OnItemAdded` のハンドラーがボードを準備すると、手に持っていたアイテムが新しいボードに落ちることがあり、そのドロップを新しいボードの `SpawnCount` に数え、ドロップ間隔を始め、`OnBoardPrepared` の後に `OnItemDropped` を発生させていました。手にアイテムを渡すときは、`Prepare` が引いたプレビューの上にもう一度プレビューを引くため、復元したボードが保存されていたアイテムを 1 つ飛ばしていました。`TrySpawnItem` はすでにプールに戻ったアイテムと一緒に true を返し、`SpawnItemCommand.SpawnedItem` がそのアイテムを保持していました。手が空になるときのハンドラーがボードを準備すると、`GameEnd()` は新しいボードで `OnGameEnded` を発生させていました。自身が発生させるイベントでボードが準備し直された `Prepare` は、内側の `Prepare` の後もそのボードとそのボードが受け取ったコマンドを消したり、その上に復元したりし、`OnBoardPrepared` を 2 回発生させていました。このような場合、`TrySpawnItem`、`TryReplaceItem`、`TrySpawnHoldingItem` は false を返します。これらのハンドラーから呼んだ `GameEnd()` では、これまでどおりステップを終えます。
- サンプルの `BoardConfig.asset` が、リポジトリに一度も含まれたことのない 9 個のオーディオクリップを参照しなくなりました。BGM トラック、ゲーム開始・ゲーム終了・ドロップの音、5 個の合成音です。インポートしたサンプルでは、これらが "Missing (Audio Clip)" と表示されていました。スロットが空になったため、サンプルのボードはこれまでどおり音を鳴らさず、サンプルのアセットとシーンにあるすべての参照が解決されます。
- 最初の 11 個のアイテムエントリのうちスプライトのないエントリがある設定を、`SetBoardConfig` と `Prepare` が拒否し、エラーにそのエントリのインデックスを記載します。以前はそのようなエントリが受け入れられ、そこから作られるアイテムはすべてスケール 0 で、見えず、触れるコライダーもないまま、ログもなく作られていました。アセットの編集中は、`BoardConfig` が同じインデックスを記載した警告を出します。
- ゲーム中に `SetBoardConfig` でボードスプライトのサイズが異なる設定を適用しても、ボード上のすべてのアイテムがボードに対して同じ位置に残ります。ボードはスプライトのサイズに関係なく同じビューポートに合わせられるため、アイテムがぶら下がるボードのトランスフォームのスケールが変わりますが、アイテムはローカル位置をそのまま保っていました。そのため、小さいスプライトはアイテムを壁の外へ押し出して果てしなく落下させ、大きいスプライトはアイテムを中央へ寄せていました。以前は保持中のアイテムだけが再配置されていました。上端より上に積み重なったアイテムもその上の位置を保ち、同じサイズのスプライトに替えた場合はすべてのアイテムがその場に留まります。
- `Prepare` の後は、スナップショットの復元も含め、次のアイテムがボードの現在のスポーン回数に対応するステージから出ます。`BoardItemSpawnRule` はステージの最初の回数のときか、バッグが空になったときにしかスポーンバッグを補充しなかったため、より後の回数で復元したボードは最初のステージのバッグから引き続け、より前の回数で復元したボードはそのステージにない大きなアイテムを引いていました。バッグを補充したステージとは別のステージに属する回数が来ると、そのステージのバッグを補充するようになりました。
- `Prepare` がスコアを変えると `OnScoreChanged` を発生させます。ボードを最初からやり直すときは 0 で、スナップショットを復元するときはスナップショットのスコアで発生させます。このイベントはボードの準備が終わった後、`OnBoardPrepared` の直前に発生します。このイベントに従うスコア表示は、以前は最初の合成まで前のゲームのスコアを表示していました。
- `InputHandler` は Active Input Handling が有効にする入力バックエンドを読みます。以前は `UnityEngine.Input` だけを読んでおり、これは "Input System Package (New)" では入力を受け取らないため、その設定ではボードで何もドラッグもドロップもできませんでした。現在は、Input System パッケージがインストールされていてそのバックエンドが有効なら `Mouse.current` と EnhancedTouch API のタッチを読み、タッチを読む間は `EnhancedTouchSupport.Enable()` の呼び出しを 1 回分保持して、`OnDisable` で返します。それ以外の場合は Input Manager を読みます。パッケージは引き続き Input System に依存しません。アセンブリは `com.unity.inputsystem` がインストールされている間だけ `MU3LIBRARY_INPUTSYSTEM_SUPPORT` を定義し、`Unity.InputSystem` を参照します。パッケージなしで "Input System Package (New)" を使うと、ハンドラーが読める入力がないため、警告を 1 回出します。サポートする設定はパッケージの README にあります。
- `InputHandler` を無効にした、追跡していたタッチが消えたかシステムにキャンセルされた、マウスの接続が切れた、のいずれかで離す前に取り上げられたドラッグはキャンセルされ、保持中のアイテムはドラッグが最後に置いた位置で手に残ります。以前は、ハンドラーを無効にしたときとタッチが消えたときに画面位置 (0, 0) で離したと通知していたため、アイテムがボードの左端へ瞬間移動してプレイヤーのドロップとして落ち、`SpawnCount` に数えられていました。システムにキャンセルされたタッチと接続が切れたマウスも、離したものとして扱われてアイテムを落としていました。`OnTouchEnded` でドラッグを追うリスナーは、「追加」で説明した `OnTouchCanceled` も購読する必要があります。
- アプリがフォーカスを失ったときや一時停止したときに進行中だったドラッグは、ほかの方法で取り上げられたドラッグと同じくキャンセルされ、保持中のアイテムは手に残ります。入力バックエンドはフォーカスがなくなると押されたボタンを自ら離しますが、以前は `InputHandler` がそれをプレイヤーが離したものとして扱い、保持中のアイテムを落として `SpawnCount` に数えていました。Windows プレイヤーでは、Input Manager がフォーカスのない最初のフレームでボタンを離したと報告していました。既定のバックグラウンド動作では、Input System はバックグラウンドで実行されるプレイヤーがフォーカスを失ったときにマウスをリセットし、バックグラウンドで実行されないプレイヤーではフォーカスが戻ったときにリセットまたは同期して、そのときになってアイテムを落としていました。エディタの Game ビューでは、Input System の場合、フォーカスがほかにある間もプレイモードがボタンを押されたままと読み、フォーカスが戻った後に最初に読んだ離す入力でドラッグが終わっていました。現在、ハンドラーは「追加」で説明した `OnApplicationFocus(false)` と `OnApplicationPause(true)` でドラッグをキャンセルし、Input System では読んでいるマウスがリセットされたときにもキャンセルします。 Input System のテストフィクスチャでフォーカスを切り替える EditMode テストには、フィクスチャがフォーカス変更を送れるようになった Input System 1.20.0 以降が必要です。Unity 6000.3 が解決する 1.19.0 ではこれらのテストを除外し、パッケージのほかのテストはそのままコンパイルされて実行されます。
- コードで `AddComponent<BoardArea>()` によって追加した `BoardArea` が、例外なく有効になり、タッチを転送します。このとき追加される `InputHandler` は、シリアライズされたシーンデータだけが埋めていた `OnTouchBegan`、`OnTouchMoved`、`OnTouchEnded` を null のままにしていたため、`BoardArea.OnEnable` が `NullReferenceException` を投げ、ボードはタッチを受け取れませんでした。

## [base/0.26.0] - 2026-08-17

### 追加
- Base パッケージに新しいオプションアセンブリ `Mu3Library.Notifications` が加わりました。`INotificationManager`/`NotificationManager` が Mobile Notifications パッケージの統合 `NotificationCenter` を包みます — Android チャンネルを含む初期化、権限リクエスト、時刻・遅延でのスケジュール、キャンセル、バッジのクリア、システム設定を開く操作、アプリを開いた通知の取得まで。`INotificationManagerEventBus.OnNotificationReceived` はアプリ実行中に届いた通知を知らせます。このアセンブリは Android・iOS・エディターのみ、かつ `com.unity.mobile.notifications` がインストールされている間だけ(`MU3LIBRARY_NOTIFICATIONS_SUPPORT`)コンパイルされるため、パッケージやプラットフォームのないプロジェクトは何のコストも払いません。パッケージは yield 方式の権限・照会オペレーションに対してイベントを push しないため、マネージャーは各オペレーションを、そのオペレーションが生きている間だけ存在する短い async ループで見守ります — 待機中のものがなければ何もポーリングせず、フレーム単位のドライバーなしに、どのようにホストされても同じように動作します。UniTask がインストールされていれば `RequestPermissionAsync` と `GetLastRespondedNotificationAsync` で同じ答えを await できます。Template サンプルに `NotificationCore` が追加されました。

## [base/0.25.0] - 2026-08-17

### 追加
- `Mu3Logger`(Foundation): 純粋な C# 層が登録された sink を通してログを出すようになりました。Base ランタイムが起動時に Unity コンソール sink を登録し、Foundation のイベントクラスはこれまで飲み込んでいた disposed ハンドラーや不正な id のケースを報告します。
- `AudioManager`: `SetMixerGroups` が各カテゴリのソースを `AudioMixerGroup` にルーティングします。音量計算は `AudioSource.volume` に残ります。`SaveVolumes`/`LoadVolumes` は 4 カテゴリの音量を `IPlayerPrefsLoader` で保存・復元し、`DuckBgm` はボイスや大きな SFX の下で音楽を一時的に下げ、`FadeInSfx`/`FadeInEnvironment` は設定と位置を受け取ります。UniTask API(`FadeInBgmAsync`, `FadeOutBgmAsync`, `TransitionBgmAsync`, `DuckBgmAsync`)はフェードが実際に終わったときに完了し、新しいフェードに置き換えられるとキャンセルとして完了します。
- `ILocalizationManager`: `GetAsset<T>(tableName, key, callback)` と `GetAssetAsync<T>(tableName, key)` が現在のロケールの AssetTable アセット — 言語で変わるフォントやスプライト — を読み込みます。`GetString` が StringDatabase を包むのと同じ形で、Localization パッケージ自身の AssetDatabase をそのまま使います。
- `IMVPManager`: `OpenAsync`/`CloseAsync` はウィンドウが開き終わったとき、またはマネージャーから完全に離れたときに完了するため、呼び出し側はウィンドウイベントをつなぐ代わりにアニメーションを await できます。
- `IWebRequestManager`: PUT、PATCH、DELETE メソッドを追加。コールバック API に指数バックオフのリトライ、実行中のリクエストを中断する `WebRequestCancellation`、ダウンロード進捗を知らせる `onDownloadProgress` コールバックが加わりました。
- `IPlayerPrefsLoader`: bool、enum(名前で保存)、JSON オブジェクトのエントリと、それぞれのデフォルト値をサポートします。
- `IInputSystemManagerEventBus`: アセットの追加/削除とリバインドの開始/完了/キャンセルのイベントが加わりました。
- `GameObjectPool`: `MaxSize` は満杯のプールが持てないオブジェクトを破棄し、`Prewarm` はプールを事前に満たし、返却フックがすべての enqueue で走り、`Count` が待機中のオブジェクト数を答えます。
- エディター: `DIValidatorDrawer` はコンストラクターや必須の `[Inject]` メンバーを解決できない登録を、何も resolve せずに報告します。`RuntimeDiagnosticsDrawer` は管理中の MVP presenter と Addressables キャッシュを表示し、パッケージ更新メニューが WatermelonGame パッケージをカバーします。
- 診断: `Container.GetAllDescriptors`/`IsRegistered`/`GetActiveSingletonInstances`、`CoreBase` の対応 API、`CoreRoot.RegisteredCores`、`MVPManager.GetPresenterDiagnostics`、Addressables のキャッシュカウンターが新しいドロワーを支えます。
- テスト: DI コンテナ、Foundation のイベントクラス、Observable、`GameObjectPool`、`PlayerPrefsLoader` の EditMode テストを追加し、BuiltIn プロジェクトに testable として登録しました。
- Base パッケージにパッケージ単位の `README.md`/`CHANGELOG.md` を追加しました。

### 変更
- `Container.CreateScope()` が internal になりました。コアは生存期間を通して正確に 1 つのスコープを所有します。2 つ目のスコープはシングルトンの `Initialize()` を二度実行したり、コンテナがまだ配っているインスタンスを dispose したりできました。**Breaking**: スコープを直接作っていたコードは `CoreBase` を経由する必要があります。
- `AudioController`: 有限ループが normalized time 0.97 の代わりに `AudioSource.isPlaying` が消えるのを待ちます。ワンショット SFX とプレイリストのトラックが末尾を失わずに最後のサンプルまで再生されます。
- `AudioManager`: カテゴリ音量の setter が 0..1 にクランプします。BGM プレイリストは null クリップを先に除外し、再生できるものが残らないリストを拒否します。以前は無限再帰に陥りました。
- `AddressablesManager`: アセットキャッシュのキーが要求タイプを含みます。1 つのアドレスを 2 つのタイプで読み込むと、互いのハンドルを解放する代わりに 2 つのエントリを保持します。`ReleaseCachedAsset` はそのキーが生んだすべて — 単一、リスト、キー付き辞書のエントリ — をまとめて解放します。`IsKeyExist` と `GetCachedAddress` は引き続き base key で答え、カタログ更新が既知キー集合を更新し、失敗した依存関係ダウンロードも完了を報告して呼び出し側を永遠に待たせません。
- `InputSystemManager`: 同じ id でアセットを差し替えると、離れるアセットを無効化します。マネージャーが JSON から自分で作ったアセットは離れるときに破棄され、`Dispose` がマネージャーの所有物を片付けます。
- `Container`: 同じ実装を別のライフタイムで再登録すると、黙って捨てられる代わりに警告付きで新しい登録が勝ちます。
- Observable が購読者を 1 つずつ呼び出します。例外を投げた購読者は報告され、残りの購読者への通知を妨げません。

### 修正
- `CoreRoot`: 破棄された重複コアが、生き残った同じタイプのコアをレジストリから引きずり出さなくなりました。登録されたインスタンスだけが自分のタイプを外せて、重複コアは自分のスコープを片付けます。
- `SceneLoader`: additive の更新パスがスナップショットを走査します。シーンコールバックが別のシーン操作を開始・停止しても、collection-modified 例外でパスが壊れません。失敗した Addressables シーンロードはハンドルをリークせず解放します。
- `CoreBase`: コンテナができる前の `GetClass`/`RegisterClass` は例外の代わりに null を答えるか報告し、`Start` 時点で非アクティブだったコアは有効化時に準備を再試行します。
- `Singleton`/`GenericSingleton`: 破棄された重複インスタンスが生き残ったインスタンスの static 参照を消さず、アプリ終了中のアクセスがゴーストオブジェクトを再生成しません。
- `ResourceLoader`: 同じパスの同時非同期ロードが 1 つのリクエストを共有し、同じアセットの再キャッシュは警告しなくなりました。
- `OutPanel.CanvasGroup` が、初回アクセス前は null だった backing field ではなく lazy プロパティで答えます。
- `AudioManager`: オーディオコントローラー生成エラーが常にソースのせいにする代わりに、欠けている側 — ソースまたはクリップ — を指します。

## [urp/0.3.0] - 2026-08-17

### 追加
- URP パッケージにパッケージ単位の `README.md`/`CHANGELOG.md` を追加しました。

### 変更
- `ScreenEffectManager` が `IDisposable` を実装します。dispose 時に永遠に付いたままになる代わりに `RenderPipelineManager.beginCameraRendering` から自分を外します。エフェクト自体は所有者に残ります。

### 修正
- `ScreenEffectManager.UnregisterEffectAll<TEffect>()` が再びエフェクトを削除します。エフェクトタイプをレンダーパスの名前である `PassType` と比較していたため一致することがなく、黙って何も削除しませんでした。

## [game/watermelon/0.6.0] - 2026-08-17

### 追加
- `InputHandler`: マウスが専用に予約された finger id でタッチと同じドラッグパイプラインを動かします。タッチスクリーンのないエディターとデスクトップでもゲームがプレイでき、タッチしか受け取らないプロジェクトはこれまでどおり動作します。
- テスト: `BoardCommandRunner` の EditMode テストを追加し、Base のテストと合わせて WatermelonGame プロジェクトに testable として登録しました。

## [base/0.24.1] - 2026-08-16

### 変更
- `ScreenChangeNotifier`: 画面はゲームが動いている間だけ追従します。ゲームが画面を読むまで `ScreenSize` と `SafeArea` は空のままで、edit mode では `OnChanged` が発生しません。
- `SafeRect`: 内側に寄せるための safe area を持たない画面では、rect が親を丸ごと覆います。画面をゲームが動いている間だけ追従するようにしたため、edit mode がこの状態になりました。従来は大きさを報告しない画面に対して rect をそのままにしていたので、edit mode で作った rect は play mode が合わせるまで作成時の大きさを保っていました。

### 修正
- `SafeRect`: edit mode で rect が毎フレーム新しい大きさになる問題を修正しました。`ScreenChangeNotifier` がエディタループから画面を読んでおり、そこでの `Screen` はエディタが描いている view を返します。あるティックでは game view、次のティックでは scene view や inspector でした。そのためすべてのティックが「たった今変わった画面」に見え、画面では何も変わっていないのに毎回異なる 2 つの値から safe area が適用し直されていました。

## [base/0.24.0] - 2026-08-16

### 追加
- `ILocalizationManager`: `GetStringAsync(EntryData)` を追加し、非同期 API が揃いました。これまではテーブル名とキーしか受け取らず、コールバック API のほうは Localization データエクスポーターが生成する `EntryData` をすでに受け取っていました。
- `ILocalizationManagerEventBus`: `OnLocaleChanged` が選択ロケールのすべての変更を通知します。このマネージャーの外で行われた変更も含みます。`LocalizationManager` が Localization パッケージへの購読を自ら所有し `Dispose()` で外すため、呼び出し側が `LocalizationSettings` に直接登録して解除を忘れることがなくなります。

### 変更
- `ILocalizationManager`: `AddLocaleChangedEvent(Action<Locale>)` と `RemoveLocaleChangedEvent(Action<Locale>)` を削除しました。ロケール変更の購読はイベントバスの担当なので、`ILocalizationManagerEventBus.OnLocaleChanged` が両方を置き換えます。マネージャーを `ILocalizationManagerEventBus` として解決し、`+=` と `-=` を使ってください。
- `ILocalizationManager`: `GetAllKeys` は `IReadOnlyList<string>` を、`GetAvailableLocales` は `IReadOnlyList<Locale>` を返します。これまでの `GetAvailableLocales` は Localization パッケージが保持する `List<Locale>` そのものを渡しており、呼び出し側が並べ替えたり空にしたりできました。
- `Mu3Library.Localization.Data`: `EntryData`、`LocaleData`、`TableData` を `Mu3Library.Addressable.Data` と同じく `MU3LIBRARY_LOCALIZATION_SUPPORT` で囲みました。エクスポーターが生成するスクリプトにはこのガードがないため、define を切ったまま生成済みの Localization スクリプトを残しているプロジェクトは、そのスクリプトも併せて削除する必要があります。
- `LocalizationManager.InitializeAsync()`: 初期化の失敗が await の外へ再スローされなくなりました。コールバック API と同じく `IsInitialized`、`InitializeError`、`OnInitializeResult` を通じて報告され、ログもこれまでどおり残ります。
- `LocalizationManager`: `LocalizationSettings` アセットを持たないプロジェクトには、使い捨ての既定設定を渡す代わりに空文字列、空のリスト、またはフォールバックロケールを返します。`LocalizationSettings` のメンバーを読むとアクセス時に既定の設定オブジェクトが作られ、その警告も出るため、各入口でまず `LocalizationSettings.HasSettings` を確認します。
- `AddressablesManager.InitializeAsync()`: 初期化の失敗が await の外へ再スローされなくなりました。コールバック API と同じく `IsInitialized`、`InitializeError`、`OnInitializeResult` を通じて報告され、ログもこれまでどおり残るため、3 つの入口が 1 つの失敗を同じ形で伝えます。また、ハンドルの取得と完了処理の手順を書き直す代わりに `BeginInitialize()` を通すので、コールバック経路と async 経路が食い違う余地がなくなります。

### 修正
- `LocalizationManager`: カスタムロケールコードで既定ロケールを解決するときや英語名でロケールを探すときに例外が出なくなりました。`LocaleIdentifier.CultureInfo` は culture 表にないコードでは null のままで、Localization パッケージはこれを正常なケースとして文書化していますが、どちらの検索もこの値をそのまま参照していました。
- `LocalizationManager`: `GetSelectedLocale(Action<Locale>)` が、自分で確認したハンドルをそのまま待ちます。完了ハンドラーを登録する際に `LocalizationSettings.SelectedLocaleAsync` を読み直していましたが、その間に `SelectedLocale` を代入すると既存のオペレーションが解放されて新しいものが作られるため、完了を確認したハンドルとコールバックを載せたハンドルが別物になり得ました。今はプロパティを一度だけ読みます。
- `LocalizationManager`: キャンセルされた `ChangeLocaleAsync(Locale)` が、自分を置き換えた変更の完了を報告しなくなりました。追い越された呼び出しが自身の `finally` で `IsLocaleChanging` を下ろしていましたが、その時点では新しい呼び出しがすでに上げた後でした。今はキャンセルソースを保持している呼び出しだけがこの状態を片付けます。
- `LocalizationManager`: `CurrentLocale` がマネージャーの外で起きたロケール変更に追従します。この値を書いていたのはマネージャー自身の変更メソッドだけだったため、`LocalizationSettings.SelectedLocale` を直接設定した場合や起動時のセレクターが選んだ場合には、以前のロケールを報告し続けていました。
- `LocalizationManager`: `ChangeLocaleToNative()` が、enum 名と culture の英語名が一致しないシステム言語も解決します。`SystemLanguage.ToString()` と `CultureInfo.EnglishName` の比較では `ChineseSimplified` が `Chinese (Simplified)` に一致することはありませんでした。今は Localization パッケージが `SystemLanguage` から作る識別子を最初に試し、次に地域を問わない同一言語、最後に英語名を試します。
- `LocalizationManager`: `GetStringAsync(string, string)` がテーブル読み込み失敗時に意図どおり空文字列を返します。await の後ろにあった状態チェックは、失敗したオペレーションを await するとその前に例外が投げられるため到達できませんでした。
- `AddressablesManager`: `InitializeAsync()` が、例外の伝播中に `finally` の中で await しなくなりました。初期化がすでに動いているときに入ってきた呼び出し側はそこで `UniTask.WaitUntil` を待っていましたが、これにはタイムアウトもキャンセルトークンもないため、例外が表に出ないまま待機に縛られていました。
- `AddressablesManager`: `Dispose()` が初期化ハンドルを解放する前に完了ハンドラーを外します。片付けの済んだマネージャーに、遅れて届いた完了が `_isInitialized` を書き戻すことができなくなります。

## [game/watermelon/0.5.0] - 2026-08-16

### 追加
- `BoardItemInfo.ColliderOffset`: catalog 項目の collider 中心を collider 直径に対する比率で指定する設定を追加しました。既定値は `(0.0, -0.03)` です。board は item index ごとの collider 直径をどの画面解像度でも同じに保つため、ここに書いた offset もどこでも同じ比率だけ接触領域を動かします。このフィールドが存在する前に serialize された項目は `(0, 0)` として読まれ、collider は sprite の中心に置かれます。
- `BoardItemScaleRule.GetBoardContactDiameter(int, Vector2)` と `BoardItemScaleRule.GetBoardContactDiameter(int, Vector2, float, float)`: board local 空間での item index の接触直径を返す method を追加しました。index と board の大きさだけで決まり、config が持つ sprite には左右されません。
- `BoardItem.BoardLocalColliderCenter`: item の位置を基準に親(board) local 空間で測った collider 中心を追加しました。保持中の item を clamp する基準であり、spawn marker が乗る基準でもあります。

### 変更
- `BoardItemScaleRule`: board 基準の resize を item sprite ではなく item collider の大きさに合わせるよう変更しました。従来は sprite を item index が要求する直径に合わせたうえで、その内側で collider を縮めていたため、`BoardItemInfo.ColliderScale` が実際の当たりの大きさを決め、config を差し替えるとすべての index の接触領域が一緒に変わっていました。今は rule が collider をその直径に届かせるまで item を拡大し、sprite はその結果に合わせて描かれるため、どの config を適用しても item index ごとの接触領域は同じです。collider が sprite に占める割合が小さい項目はその分だけ sprite が以前より大きく描かれますが、これは接触領域を一定に保つための意図した結果です。
- `BoardItemScaleRule.GetBoardScale`: `Sprite` を受け取っていた位置で `BoardItemInfo` を受け取ります。項目の collider 比率も測る対象になったためです。`GetBoardScale(int, Sprite, Vector2)` と `GetBoardScale(int, Sprite, Vector2, float, float)` は削除したので、catalog 項目を渡してください。sprite の overload を override していた派生 class は新しい overload を override してください。
- `BoardController`: 保持中の item を sprite の境界ではなく接触領域で item 領域内に clamp し、spawn marker も接触中心の上に置きます。item index を落とせる位置が sprite の余白に左右されません。
## [base/0.23.3] - 2026-08-15

### 修正
- `UIAreaGrid`、`UIAreaElement`、`SafeCanvas`: play mode の実行中にプレハブを読み込んでも、`SendMessage cannot be called during Awake, CheckConsistency, or OnValidate` がコンソールを埋め尽くさなくなりました。Unity はアセットがデシリアライズされるたびに `OnValidate` を呼び出し、これには Addressables がランタイムで読み込むプレハブも含まれます。しかしこれらのコンポーネントは play mode の実行中、その場でレイアウトを適用していました。grid は element の anchor を設定し、canvas は safe rect を作成して画面に合わせていました。anchor を設定すると Unity は子に `OnRectTransformDimensionsChange` を送りますが、このメッセージはどのモードが動いていても `OnValidate` の中では拒否されます。現在は edit mode と同じように play mode でもこの処理を `OnValidate` の外へ遅らせます。

## [base/0.23.2] - 2026-08-15

### 修正
- `SafeRect`: anchor が毎フレーム 2 つの値の間で入れ替わり、コンポーネントが所有する rect の大きさが変わり続ける問題を修正しました。従来は `OnRectTransformDimensionsChange` の中で `Screen` を自分で読んでいましたが、このメッセージは canvas の再構築中に送られ、`Screen` は問い合わせたパスのレンダーターゲットを返します。つまり scene view の再描画では scene view の大きさを、game view の再描画では game view の大きさを報告し、どちらの答えも「画面がもう一方に変わった」ように見えていました。現在このコンポーネントが読む画面は `ScreenChangeNotifier` だけなので、1 フレームは 1 つの画面だけを報告し anchor が安定します。
- `SafeRect`: safe area を報告しない画面が、毎回「変わった画面」として扱われなくなりました。空の safe area の代わりに使う全画面 rect を適用済みの値として記録していたため、記録した rect が画面の報告と一致することはなく、`IsScreenChanged()` が true のままとなり、コンポーネントが受け取るすべてのメッセージで safe area を適用し直していました。現在は読み取った値をそのまま記録し、代替の rect は従来どおり anchor の計算と `OnCalculated(Rect)` に渡されます。
- `ScreenChangeNotifier`: play mode の実行中はエディタループが画面を読まなくなりました。play mode は player loop から画面を読んでいるため、両方のループが同じフレームを読み、異なる 2 つの答えで画面を二重に報告することがありました。

## [base/0.23.1] - 2026-08-15

### 修正
- `MVPManager`: `LoadFunc()` や `OpenFunc()` の中で開いた presenter が親を owner として解決するようになりました。manager が presenter を状態リストへ入れるのは対応するライフサイクルコールバックが返った後だったため、どちらのコールバックから呼んだ `OpenAsChild()` も owner エントリを見つけられず、`Owner presenter not found or not active` を記録して子を切り離した状態で開いていました。ownership の連結も、owner の `RectTransform` を host に使うことも、連鎖 close も抜け落ちていました。すべての phase 遷移がその phase に対応するコールバックより先に行われるようになり、presenter は自身の `LoadFunc()`、`OpenFunc()`、`CloseFunc()`、`UnloadFunc()` の実行中も解決できます。
- `MVPManager`: 連鎖 close がまだ loading 中の子にも届きます。そうした子は load 待ち行列にしか存在せず close 経路はその一覧を読まなかったため、owner を強制的に閉じると消えていく view の下に孤児として残っていました。loading 中の view は一度も表示されておらず非アクティブなので、close コルーチンが動けるよう先に有効化します。
- `MVPManager`: 閉じられない presenter が子に手を出さなくなりました。従来の close 経路は子の連鎖を先にすべて強制 close してから、自分自身が閉じられない状態だと判明していたため、開いたままの presenter の子だけが破棄されていました。
- `MVPManager`: sorting order の配置がまだ loading 中の presenter も数えます。従来は view が画面に出ているエントリしか読まなかったため、同じフレームに開いた同一タイプの view 2 つが prefab の sorting order のまま重なっていました。現在はレジストリを読み、配置中の presenter 自身だけを除外します。
- `MVPManager`: `CloseAll()`、`CloseAll(IEnumerable<string>)`、`CloseAllWithoutDefault()` がまだ loading 中の presenter も候補にします。close と同じフレームに開いた window は load 待ち行列にしか存在せず、close 経路がその一覧を読まなかったため、閉じられずに残って直後に現れていました。強制 close はその window も閉じ、強制でない close は従来どおり残します。

### 変更
- `MVPManager`: 3 つの close-all オーバーロードが、それぞれ持っていたループの組の代わりに 1 つの候補収集処理を共有します。opened、opening、loading の順に走査するため、連鎖 close の対象となる子より先に必ず owner へ到達します。
- `MVPManager`: presenter の検索が `Dictionary<PresenterBase, PresenterEntry>` レジストリを経由します。このレジストリはエントリを開いた瞬間から pooling されるか view が破棄されるまで保持し、opened / open-check / load-check の 3 リストを線形走査する方式を置き換えます。検索は O(1) になり、5 つの状態リストは純粋な状態別キューになり、owner の可否判定が「その時どのリストにいたか」ではなく記録された phase に基づくようになったため、close 中や unload 中の presenter は新しい子を受け取りません。`CleanupDestroyedPresenters()` も 5 つのリストではなくレジストリを 1 回だけ走査します。

## [base/0.23.0] - 2026-08-15

### 追加
- `ScriptIdentifier`: script exporter が使用する C# 識別子の規則を 1 箇所で持つ editor utility を追加しました。keyword を避ける `Sanitize`、先頭文字も大文字にする `SanitizePascal`、元の表記を保ち使用できない文字だけを下線に置き換える `SanitizeUnderscore`、public member 名を作る `ToPublicMember` を提供します。従来は各 exporter drawer が必要な規則を個別に複製していたため、同じ修正を drawer ごとに繰り返す必要がありました。
- `FileCreator.WriteScript(string, string, string)`: 生成 script を書き出す単一の経路を追加しました。指定した system folder に `{fileName}.cs` を UTF-8 BOM 付きで保存し、書き出した path を返します。
- `FileFinder.IsAssetsFolder(Object)`: asset が project の `Assets` folder 内にあるかを確認する検査を追加しました。exporter drawer 群と MVP helper drawer がそれぞれ同じ複製を持っていました。
- `CameraExtensions.IsReady(Camera)`: 表示に合わせて配置する処理が待つべき camera の準備状態の検査を追加しました。camera が存在し、描画しており、viewport rect と pixel サイズが面積を持つかを確認します。`WorldSpaceBackground` と Watermelon の board 領域がそれぞれ同じ複製を持っていました。
- `RectTransformExtensions.AnchorTo(RectTransform, Vector2, Vector2, bool)`: rect が親の正規化された範囲を占めるときに通す anchor の適用を追加しました。`fill` が有効な間は offset を空にするので、rect がその範囲をちょうど埋めます。`Stretch()` はこの関数を通すようになり、`UIAreaGrid.Apply(RectTransform, UIAreaType, bool)` と `SafeRect` がそれぞれ同じ処理の複製を持っていました。
- `Mu3WindowDrawer`: exporter drawer 群がそれぞれ複製していた `DrawRefreshButton(Action)`、`DrawAssetsFolderField(SerializedObject, SerializedProperty, string)`、`DrawNamespaceField(string, Action<string>, string)`、`DrawClassNameField(string, Action<string>, string, string)` を追加しました。`DrawAssetsFolderField` は `Assets` 外の folder を空にしつつ警告を残します。MVP helper の folder 行は従来、警告なしで空にするだけでした。
- `UIAreaGrid` と `UIAreaElement`: 9分割領域の anchor 補助機能を追加しました。`UIAreaGrid` は自身の RectTransform を `UIAreaBoundary` の分割線で左/中央/右の column と下/中央/上の row に分け、子の `UIAreaElement` が選んだ `UIAreaType` の領域に anchor を合わせます。既定では各軸の両端が 0.08 ずつを占め、中央が 0.84 を持ちます。`GetAreaRect(UIAreaType)`、`GetAreaAnchors(UIAreaType, out Vector2, out Vector2)`、`Apply()`、`Apply(RectTransform, UIAreaType, bool)` で同じ配置を code から取得し適用できます。
- `UIAreaGrid.CreateElementsAutomatically`: すべての領域に子 element を 1 つずつ用意する自動生成を追加しました。既定は有効です。`ResolveElements()` は各領域と子を対応付けて不足分を生成し、`GetElement(UIAreaType)` は生成せずにその領域の element を返し、`CreateElement(UIAreaType)` は手動で 1 つ追加します。`GetRectTransform(UIAreaType)` と `TryGetRectTransform(UIAreaType, out RectTransform)` は element を経由せずにその領域の RectTransform を直接取得します。1 つの領域が持つ element は 1 つだけです。`UIAreaElement.AreaType` は同じ grid の別の element が持つ領域への変更を拒否し、`UIAreaElement.IsAreaTaken(UIAreaType)` はその領域が空いているかを報告し、`CreateElement(UIAreaType)` は 2 つ目を作らず既存の element を返し、`ResolveElements()` は複製されて使用中の領域に載った element を空き領域へ移します。
- `UIAreaElement`: grid が管理する値を `DrivenRectTransformTracker` で報告し、RectTransform inspector 上でそれらが読み取り専用として表示されます。anchor は常に管理され、`FillArea` が有効な間は位置と大きさも加わり、pivot と rotation、scale は管理しません。親に grid がない element は何も管理しません。
- `UIAreaGrid.DrawAreaGizmo` と `UIAreaGrid.AreaGizmoColor`: 9 つの領域の外枠を scene view に描く機能を追加しました。既定は有効で、scene view の gizmo 表示設定に従います。`OnDrawGizmos` で grid の local 空間に描くため、回転と scale にそのまま追従します。Screen Space - Overlay canvas は gizmo pass の後に描画されるため、その canvas では UI が覆った部分の外枠が隠れます。
- `UIAreaGrid.HorizontalEditMode` と `UIAreaGrid.VerticalEditMode`: 1 本の分割線が及ぼす範囲を決める軸ごとの `UIAreaEditMode` を追加しました。`Uniform` は grid 全体が 1 組の分割線を共有するため、上の領域を右へ広げると右のライン全体が狭くなります。`Independent` は row（横）と column（縦）ごとに分割線を持つため、同じ編集で右上の領域だけが狭くなります。軸を `Independent` に切り替えると共有の分割線を各 row/column に先に複製するため、配置が飛びません。
- `UIAreaGridEditor` と `UIAreaElementEditor`: 2 つの component の inspector を追加しました。min/max slider で分割線を動かし、別の element が既に持つ領域が無効化される 3x3 の格子から領域を選び、不足している element を生成し、各 element の object と有効状態、fill 状態を grid から直接調整し、影響を受ける子の anchor を `Undo` に記録しながら適用します。
- `SafeCanvas` と `SafeRect`: safe area の component を追加しました。`SafeRect` は自身の RectTransform を `Screen.safeArea` に合わせて anchor を取り、大きさや向きが変わる画面に追従します。`SafeCanvas` は自身の canvas に `SafeRect` を 1 つ用意します。`SafeRect.Calculate()` で safe area を手動で適用でき、`OnCalculated(Rect)` が適用された領域を派生 class に渡します。anchor は親を基準とするため、直下の子にある `SafeRect` だけが canvas のものと認められます。これは `UIAreaElement` が直上の親の `UIAreaGrid` だけに従うのと同じです。
- `SafeCanvas.SafeRect`、`SafeCanvas.CreateSafeRect()`、`SafeCanvas.ResolveSafeRect()`: `SafeRect` は canvas が持つ safe rect を報告し、無い間は null を返すだけで生成はしません。`CreateSafeRect()` は手動で生成しますが、既に持っている場合は 2 つ目を作らずそれを返し、`ResolveSafeRect()` は不足しているものを生成して画面に合わせます。
- `SafeRect`: component が所有する項目を `DrivenRectTransformTracker` で報告するため、RectTransform の inspector では anchor と位置、大きさ、pivot が読み取り専用として表示されます。回転と scale は駆動しません。edit mode でも自身を合わせるので、editor は player と同じ配置を示し、駆動する項目は scene ファイルに書き込まれません。
- `ScreenChangeNotifier`: 画面の大きさや safe area が変わると `OnChanged` を知らせ、確認した値を `ScreenSize` と `SafeArea` で報告する画面通知を追加しました。Unity は `Screen.safeArea` の event を用意していないため、listener ごとに確認する代わりに、この 1 か所からフレームごとに 1 回だけ画面を読みます。play mode では `Application.onBeforeRender` を、edit mode では editor loop を使います。例外を投げる listener は `Debug.LogException` で報告され、残りの listener が画面に追従することを妨げません。
- `SafeRect`: 毎フレーム自分で確認する代わりに、画面を知らせる側を通して追従するようになったため、scene に safe rect ごとの `Update()` が残りません。canvas が大きさや向きの変わった画面に追従すると Unity が `OnRectTransformDimensionsChange` を送り、画面の大きさはそのままで safe area だけが変わる場合(端末を上下逆にしたときなど)は `ScreenChangeNotifier` が担当します。component が override していた `Update()` は無くなったので、これを override していた派生 class は `OnRectTransformDimensionsChange()` を override するか、`ScreenChangeNotifier.OnChanged` を購読してください。

### 変更
- `SubscribeHandler.UnSubscribe(uint)`: `ISubscriptionInfo` と `SubscriptionInfo` がすでに使用している表記に合わせ、`Unsubscribe(uint)` に改名しました。
- `NotificationArguments.CancelmText`: Template sample で隣の `ConfirmText` と表記を合わせ、`CancelText` に改名しました。
- `WorldSpaceBackground`: namespace を `Mellow.Utility` から、folder の位置と package の他と揃う `Mu3Library.Utility` に移しました。この型を参照していた project は `using` の修正が必要です。
- `CoroutineSafeRunner`: namespace を `Mu3Library.Coroutine.Foundation` から、`Foundation/Coroutine` folder と隣の `Mu3Library.Foundation.Event` に揃う `Mu3Library.Foundation.Coroutine` に移しました。この型を参照していた project は `using` の修正が必要です。
- `MVPManager.Dispose()`: `OnWindowLoaded`、`OnWindowOpened`、`OnWindowClosed`、`OnWindowUnloaded` を片付け、manager root・render camera・out panel の参照を空にし、自身が作った `EventSystem` を破棄するよう変更しました。scene に元からあった `EventSystem` は project の所有物なので触りません。従来は作った `EventSystem` が `DontDestroyOnLoad` object として manager より長く残り、event も購読者を保持したままでした。
- `LocalizationManager`: fallback locale を最大 1 つだけ作り、`Dispose()` で破棄するよう変更しました。project 設定から取得した locale は asset なので破棄しません。従来は cache した既定 locale が空になるたびに、誰も解放しない fallback が作られる可能性がありました。
- `SceneLoader`: built-in・editor・Addressables の scene command がそれぞれ複製していた command guard を 1 箇所にまとめました: `GuardSingleScenePreload`、`GuardAdditiveScenePreload`、`GuardAdditiveSceneUnload`、`ActivatePreloadedSingleScene`、`ActivatePreloadedAdditiveScene`。拒否理由と検査順、発生する event は変わらず、build settings の検査・scene asset の検査・Addressables handle の参照といった backend 固有の部分だけが各自に残ります。
- `LocalizationManager`: `IDisposable` を実装するよう変更しました。`AddressablesManager` や `SceneLoader` と同じく、所有する DI scope が core と一緒に破棄します。dispose 時に one-shot 購読を解除し、Localization 初期化 operation に付けた完了 handler を外し、進行中の locale 変更を取り消し、event と cache した locale を片付けます。初期化 operation 自体は Localization package の所有物なので release しません。
- MVP Helper: 生成した MVP script を `FileCreator.WriteScript` 経由で UTF-8 BOM 付きで保存するよう変更しました。従来はこの drawer だけが platform 既定の encoding で書き出しており、他の exporter と異なっていました。
- catch した exception を文字列にして `Debug.LogError` で出力していた箇所を、すべて `Debug.LogException` に変更しました。exception の型と stack trace が console にそのまま残ります: `LocalizationCharacterCollectorDrawer`、`InputSystemManager.AddInputActionAsset(string, ...)`、`WebRequestManager.CreateUnexpectedFailureResult` と `WebRequestManager.ParseResult`。`WebRequestManager` の 2 箇所は従来の失敗メッセージを `WebRequestResult` でそのまま返すため、呼び出し側が受け取る url・method の情報は変わりません。`Application.logMessageReceived` でこれらを判別していた project は、`LogType.Error` の代わりに `LogType.Exception` を受け取ります。

### 修正
- `CanvasExtensions.CopyTo`: `overwriteScaler` が `CanvasScaler` 設定を、`overwriteRaycaster` が `GraphicRaycaster` 設定をコピーするよう修正し、option 名と実際の動作が逆にならないようにしました。
- `AddressablesManager.Initialize(Action)`、`AddressablesManager.InitializeWithResult(Action<bool, string>)`、`LocalizationManager.Initialize(Action)`、`LocalizationManager.InitializeWithResult(Action<bool, string>)`: callback を `OnInitialized`・`OnInitializeResult` に残したままにせず、これらの manager がすでに備えていた one-shot 購読で登録するよう修正しました。初期化が失敗した後に再度初期化を呼んでも、先の呼び出しに渡した callback が再び呼ばれることはなく、初期化が終わった後も callback とそれが捕捉した対象が manager の寿命の間残り続けることはありません。
- `CoreRoot`: 破棄時に購読 handler を dispose し、`OnCoreInitialized` と `OnCorePrepared` を片付けるよう修正しました。自身が作った core 待ち購読が自身より長く残りません。`CoreBase` は破棄時にすでに同じ処理を行っていました。

## [game/watermelon/0.4.0] - 2026-08-15

### 追加
- `BoardController`: `OnScoreAdded`、`OnBoardConfigChanged`、`OnHoldingItemChanged`、`OnHoldingItemMoved`、`OnItemDropped`、`OnItemAdded`、`OnItemRemoved`、`OnItemMerged`、`OnMergeComboChanged` event を追加しました。外部 project は board を polling せずに UI や演出を更新できます。`OnScoreAdded` は 1 回の変更が実際に支払った点数を渡し、0 での clamp により変化しなかった場合は発生しません。`OnItemRemoved` は item が catalog 情報と位置を保持したまま呼ばれます。`OnItemAdded` は player の drop、合成、command、復元された snapshot を問わず、board に加わるすべての item で発生します。
- `BoardController`: 保持中の item が待機する位置を board 領域の幅比率で読む `HoldingNormalizedX` を追加しました。`OnHoldingItemMoved` が渡す値と同じです。
- `BoardMergeInfo`: `BoardController.OnItemMerged` に渡す merge 情報を追加しました。合成された catalog index、生成された index と instance、board 正規化位置、支払った点数、`IsValid` を保持します。
- `BoardController.CountMerge(BoardMergeInfo)` と `IBoardCommandContext.CountMerge(BoardMergeInfo)`: merge 内容を併せて報告する merge 集計を追加しました。board と `MergingCommand` が行うすべての merge がこの経路を使用します。既存の `CountMerge()` は内容なしで集計し、`BoardMergeInfo.Unknown` を報告します。
- `CompositeBoardCommand`: `CompositeBoardCommand(Action, IBoardCommand[])` constructor と `Step(float)` hook を追加しました。command のまとまりは子を 1 段進める方法だけを記述すれば済みます。`SequenceCommand` と `ParallelCommand` がそれぞれ完了 callback と `OnRun`/`OnUpdate`/`OnComplete` の配線を持っていました。`OnRun` と `OnUpdate` を override して子を自前で駆動しているまとまりはそのまま動作します。

### 変更
- `MergingCommand`: merge sound を集計より先に再生するよう変更しました。`OnItemMerged` の購読者はその merge の combo 段階をそのまま参照できます。merge 追跡のために `CountMerge()` を override していた `BoardController` 派生クラスは `CountMerge(BoardMergeInfo)` を override してください。
- `BoardSnapshot.FromJson`: 読み取れない snapshot を文字列にして `Debug.LogError` で出力していたものを `Debug.LogException` に変更しました。exception の型と stack trace が console にそのまま残ります。`Application.logMessageReceived` でこれを判別していた project は、`LogType.Error` の代わりに `LogType.Exception` を受け取ります。

### 削除
- `BoardController.SetBoareConfig(BoardConfig)`: `SetBoardConfig(BoardConfig)` を呼ぶだけだった誤字の互換 alias を削除しました。`SetBoardConfig(BoardConfig)` を使用してください。
- `BoardArea`: board local 版へ転送するだけで 1 つの座標空間に 2 つの名前を与えていた "board world normalized" 変換を削除しました: `BoardWorldNormalizedPositionToWorld`、`BoardWorldNormalizedPositionToScreen`、`BoardWorldNormalizedPositionToLocal`、`WorldToBoardWorldNormalizedPosition`、`TryWorldToBoardWorldNormalizedPosition`、`ScreenToBoardWorldNormalizedPosition`、`TryScreenToBoardWorldNormalizedPosition`、`LocalToBoardWorldNormalizedPosition`、`TryLocalToBoardWorldNormalizedPosition`。対応する `BoardLocalNormalized` 変換を使用してください。

## [game/watermelon/0.3.0] - 2026-08-09

### 追加
- `BoardController`: 公開 board command queue（`EnqueueCommand`、`CancelCommand`、`CancelCommands<T>`、`CancelAllCommands`、`HasCommand<T>`、`Commands`、`CommandCount`）と `OnCommandEnqueued`、`OnCommandFinished`、`OnCommandFailed` event を追加しました。実行中の command が追加・cancel した変更は現在の command の advance 後に適用され、例外が発生した command は log を残して cancel・破棄しますが、残りの command は継続します。
- `IUpdatableBoardCommand` と `ICancelableBoardCommand` を command contract の任意部分として追加しました。`IBoardCommand` は最小 contract のまま、frame 更新と事前 cancel をサポートします。
- `BoardCommand` を `OnRun`、`OnUpdate`、`OnComplete`、`OnCancel`、`OnDispose` hook、`Complete` / `Cancel` transition、`BoardCommandState` state を持つ lifecycle base に変更しました。独自 state machine が必要な command は `IBoardCommand` を直接実装できます。
- `BoardCommandRunner` を追加し、任意 contract を含む単一 command を実行します。board queue、command group、board 外部の host で共有できます。
- `IBoardCommandContext` と `BoardController.CommandContext` を追加しました。外部 command はこの surface を通じて item の生成・置換・削除、score・merge count、sound、queue、board state を利用します。surface は `TrySpawnItem`、`TryReplaceItem`、`RemoveItem`、`ContainsItem`、`GetItemInfo`、`AddScore`、`CountMerge`、`PlayBoardSound`、`PlayItemMergeSound`、`EnqueueCommand` と、読み取り用の `Area`、`Config`、`ScoreRule`、`Items`、`HoldingItem`、`ItemIndexCount`、`IsPrepared`、`IsRunning`、`Score` から成ります。
- `ActionCommand`、`DelayCommand`、`WaitUntilCommand`、`SequenceCommand`、`ParallelCommand`、`CompositeBoardCommand` の flow command を追加し、project が独自の scheduler を書かなくても board work を順序化・遅延・group 化できるようにしました。
- bonus item、削除 power-up、単一 item の昇格、board の shake、score bonus 用に `SpawnItemCommand`、`RemoveItemsCommand`、`PromoteItemCommand`、`ShakeBoardCommand`、`AddScoreCommand` を追加しました。
- `MergingCommand` が board から渡された 2 つの callback を実行する代わりに `IBoardCommandContext` を通じて merge 自体を行うように変更しました。board が見つけた pair と project が選んだ pair に同じ command を使え、merge 後の index、score、合成後の item の生成、その位置、sound は `protected virtual` の hook `GetMergedIndex`、`GetMergeScore`、`SpawnMergedItem`、`TryGetMergedPosition`、`PlayMergeSound` で拡張できます。board 全体で subclass を使うには factory の `BoardController.CreateMergingCommand(BoardItem, BoardItem)` を override し、pair の確認は `TryCreateMergingCommand` に移りました。
- `MergingCommand` を他の item command と同じ `Board.Command.Item` に移動し、`Board.Command.Merge` namespace と folder を削除しました。
- `BoardController.AddScore(int)`、`CountMerge()`、`Items`、`Config`、`Area`、`ItemIndexCount`、`ContainsItem(BoardItem)`、public `GetItemInfo(int)` を追加しました。すべての score 変更と merge count が 1 つの経路を通り、負の score は 0 未満になりません。
- `BoardItem.AddVelocity(Vector2, float)` を追加し、board 上にすでにある item の速度を保ったまま押せるようにしました。
- `BoardConfig`: board の sound を保持する任意の `SoundConfig` を追加しました。`BoardSoundType` ごとの clip（`GameStart`、`GameEnd`、`ItemDrop`）で構成され、すべての clip は空のままにでき、clip がない場面は無音になるため、すでに用意できている sound だけを設定して使えます。
- `BoardSoundConfig`: `BgmClips`、`BgmShuffle`、`BgmTrackInterval`、`BgmLoopCount` で構成する任意の BGM playlist を追加しました。game start で再生を開始し game end で停止します。停止するのは board 自身が開始した playlist だけです。
- `BoardSoundConfig`: `ItemMergeClips` と `MergeComboInterval` により、連続 merge に応じて変わる merge 効果音を追加しました。最初の merge は先頭の clip を再生し、その interval（既定 5 秒）以内に続く merge ごとに index が 1 つ進み、最後の clip で止まります。interval を過ぎてからの merge は連続性を最初からやり直します。現在の段階は `BoardController.MergeComboIndex` で確認でき、`PlayItemMergeSound()` は `protected virtual` です。
- `BoardController`: `SoundConfig`、`AudioManager`、および `protected virtual PlayBoardSound(BoardSoundType)` の hook を追加しました。この package に再生経路を別途作らず、board の sound は `Mu3Library.Audio.AudioManager` で再生します。project がすでに動かしている `IAudioManager` を割り当てれば同時再生数の設定をそのまま共有し、board はその lifetime や volume に関与しません。割り当てがない間は、board が実際に再生する最初の sound で自前の instance を作り（clip が 1 つもない設定では作られません）、`Update` で自ら駆動し、board と一緒に破棄します。
- `BoardController`: board sound の volume を `SfxVolume` と `BgmVolume` に移動しました。player が変更する volume 設定が届かなかった `BoardSoundConfig` に持たせる代わりに、project が board に直接設定します。両方とも 0–1 に clamp され、`BgmVolume` は board 所有の audio manager に即時反映され、割り当てられた manager は自身の volume を保ちます。

### 変更
- `BoardArea`: spawn guide line の横幅を spawn marker の 1/10 から 2/5 に変更しました。board の横幅に対しては 1/25 です。

### 修正
- `BoardArea`: spawn guide line が意図したサイズで描画されるようにしました。tiled の `SpriteRenderer` は sprite の bounds ではなく `SpriteRenderer.size` の領域に描画するため、サイズは renderer size で合わせ、子 transform の scale は繰り返される 1 セグメントの大きさだけを決めるように両軸を同じ値に保ちます。
- `BoardArea` と Watermelon sample: board Gizmo に item area の矩形を追加し、sample board の背景と sound 設定を更新しました。

## [game/watermelon/0.2.0] - 2026-08-08

### 追加
- `BoardArea`: 任意の outline sprite を設定した board 幅に合わせ、item 超過境界へ配置する機能を追加しました。
- `BoardConfig`: drag 中だけ表示する縦方向の tiled 方式の spawn guide line sprite 設定を追加しました。guide line の幅は spawn marker の幅の 1/10 で、guide line は board sorting order `+1`、spawn marker は `+2` で描画されます。
- `BoardController`: item の生成間隔（既定 0.5 秒）を追加し、touch のたびに item が連続生成されないようにしました。状態は `CanSpawnItem` と `DropCooldown` で確認できます。
- `BoardController`: item を放した瞬間に下方向へ与える初速度を追加しました。値は 1 秒あたりの board area 高さの比率として設定し、board area は画面解像度に応じて大きさが変わるため、どの端末でも同じ力が加わります。item ごとに質量が異なるため、`BoardItem.SetDropVelocity(Vector2)` は force ではなく velocity として適用します。
- `BoardController`: 落下加速度を board area 高さに対する比率（1 秒の 2 乗あたり）で設定し、item を落とす際に `BoardItem.GravityScale` として適用するようにしました。初速度と併せて、落下の開始だけでなく全区間が、どの解像度でも board に対して同じ割合を同じ時間で移動します。調整されるのは board item のみで、project の gravity 設定は変更しません。
- `BoardSnapshot`: `ToJson` と `FromJson` による JSON の serialize / deserialize を追加し、score、spawn / merge count、holding item と preview item の index、board 基準の item 位置と回転を保存できるようにしました。
- `BoardController`: holding item、preview item、board item の位置と回転を含めて board を保存・復元する `ExportSnapshot`、`ExportSnapshotJson`、`ImportSnapshotJson` を追加しました。
- `BoardConfig`: すべての board item に適用する physics material、linear damping、angular damping を設定する任意の `ItemPhysicsMaterial` と `ItemRigidbodySettings` を追加しました。
- `BoardItem`: item prefab を変更せず board 全体の physics を設定できる `PhysicsMaterial`、`LinearDamping`、`AngularDamping` property を追加しました。
- `BoardController`: 次の item の preview を `NextItemIndex`、`NextItemInfo`、`OnNextItemChanged` として追加しました。spawn rule から 1 つ先に引いておくため、手持ちの item の次に何が来るかを確認でき、手持ちの item 自体は `HoldingItem` で公開されます。
- `BoardController`: item を落とした後の drop interval の間、game end 判定を停止する `IsGameEndCheckPaused` を追加しました。item が高く積まれた状態では落下 item がほぼ即座に着地判定となるため、その間に item が滑って落ち着いてから判定します。

### 変更
- `BoardController`: board 設定を検証済みの `SetBoardConfig(BoardConfig)` 境界から適用するように変更しました（`SetBoareConfig` は compatibility alias として維持）。active item と holding item の scale、board 基準の physics を atomic に更新します。
- `BoardItemsConfig`: 11 個の default fruit より後ろの catalog entry を将来の rule 用に保持し、default spawn / merge rule は 11 個の entry のみに制限するように変更しました。
- `BoardController`: merge candidate を contact 確認前に index ごとに group 化して無関係な pair の比較を省き、warmup 後は frame ごとに group を確保しないようにしたうえで、layout rebuild 中の board child renderer と out collider を cache するように変更しました。
- `BoardArea`: 公開している world XY bounds API を維持しつつ、camera に aligned または tilted な board plane でも local board bounds が正しくなるように変更しました。
- `WatermelonGame` sample: dependency を検証・cache し、scene や設定の dependency が欠けていれば board を prepared と通知せず、board の prepare が成功した後だけ game start するように変更しました。sample board に item-out line と spawn marker の画像を設定しました。
- `BoardItemInfo`: fruit の contact が設定した sprite size により近くなるよう、default collider diameter ratio を `0.96` から `0.98` に変更しました。
- `BoardController`: 落とす item が touch 時ではなく drop interval の終了と同時に board 上端で待機するようにしました。直前の item を落とした位置で待機し、touch はその item を掴んで動かすだけになります。
- `BoardArea`: component を `Board/Area` 配下の単一責務の部品へ分割しました。`BoardAreaBoundsCalculator` が board の矩形を計算し、`BoardAreaCoordinateConverter` が座標を変換し、`BoardAreaView` が board と item 基準線を描画し、`BoardAreaOutColliders` が item を board 内に留め、`BoardAreaInputRelay` が board に属する touch のみを通知します。矩形そのものは新規の `BoardAreaBounds` と `CoordinateBounds` が保持します。component の public API は変更なく、各部品へ委譲するだけです。
- `BoardItemScaleRule`: item の直径を、減少していく面積倍率ではなく board area の幅を基準に線形配分するようにしました。最小の果物は `1/20`、最大の果物は `2/5` です。`GetBoardScale` は最小比率に加えて最大比率も受け取り、`GetBoardWidthDiameterRatio(int)` は board 幅に対する item 直径の比率を返します。

### 削除
- merge effect: `BoardItemInfo.MergingEffect` / `MergedEffect`、`MergingCommand` の effect 再生、および sample の merge effect prefab・material・texture を削除しました。当該 prefab は Unity 5 時代の legacy prefab format で保存されており、`ParticleSystemRenderer` に `serializedVersion` が無く大半の field が欠落し、0 番の material が null でした。このため最初の merge で effect を生成した瞬間に `ParticleSystemRenderer::PrepareForRender` で editor が native crash していました。

### 修正
- `BoardArea`: drop cooldown 中に開始した drag でも holding item の準備後に guide line が表示されるようにし、guide line の board 基準サイズを transform scale で適用するようにしました。`SpriteRenderer.size` で適用すると guide line が消えていました。
- `MergingCommand`: 無効・cancel・failure となった command の merge reservation を解放し、すでに pool で再利用された item を変更しないように修正しました。
- `BoardItem`: pool から再利用する instance の presentation、collider、physics、support、merge state を次の初期化前に reset するように修正しました。
- `InputHandler`: touch の移動と終了が drag を開始した finger に紐づいたままになるように修正しました。
- `BoardArea`: `CalculateBounds(Camera, float)` と `CalculateBounds(Camera, Vector2, float)` が渡された aspect ratio を実際に使用するようにしました。従来は常に board sprite の比率にフォールバックしていました。
- `BoardController`: game end 判定を接触ベースに変更しました。上端が board line を越えた item が床または他の item に支えられている場合に game end とします。item は必ず line より上に置かれるため、まだ着地していない item は落下状態として除外され、左右の壁は支持対象から除外されます。item-out line は表示専用になりました。
- `BoardItem`: 落下が board の床か他の item の上でのみ終わるように修正しました。側面の壁をかすめただけでも着地と判定され、壁際に積まれた item が早すぎる game end を招いていました。
- `BoardController`: merge 中の item が command 完了まで board に登録されたままになり、同一 item の重複登録を防ぐようにしました。board を再準備するとすべての item が回収されます。従来は item が失われたり重複 entry が残って board が際限なく増えていました。誤記だった `OnDestory` を修正し、command が実際に破棄されるようにしました。
- `MergingCommand`: merge が二度以上開始・完了せず、command 破棄後には完了しないように修正しました。

## [game/watermelon/0.1.1] - 2026-08-07

### 追加
- `BoardItemInfo`: merge effect 用の任意 `ParticleHandler` resource と、生成 effect 完了後の自動 cleanup を追加しました。
- Watermelon Game sample: 静的な合成 VFX texture と `WatermelonMergingEffect` / `WatermelonMergedEffect` prefab を追加し、`BoardConfig` から参照するようにしました。

### 修正
- `MergingCommand`: null の merge effect があっても merge command 全体を停止せずスキップするようにしました。

## [base/0.22.0] - 2026-08-07

### 追加
- `Mu3Library.Base`: `ParticleSystem` を必須コンポーネントとする `ParticleHandler` を追加し、再生、一時停止、停止、クリア、再起動、loop 制御、自然終了 `OnCompleted` を含むライフサイクルイベントを提供します。
- `Mu3Library.Base`: 必須の `SpriteRenderer` 背景をカメラのビューポートに合わせる `Mellow.Utility.WorldSpaceBackground` を追加しました。
- `GameObjectPool<T>` と `GameObjectPool<T, TArgs>`: 一括 enqueue/dequeue overload と、新規生成・pool から取得したオブジェクトへ適用できる任意の初期化 callback を追加しました。
- `GameObjectPool<T, TArgs>`: 生成 callback を引数なしに変更し、`CreateArguments` 派生クラスを受け取る型安全な初期化 callback を追加しました。

## [urp/0.2.1] - 2026-08-07

### 追加
- `Mu3Library.URP.Cam.CameraStackSetter`: 再利用可能な sample で Universal Camera Data を安全に保証する `EnsureUniversalCameraData(Camera)` を追加しました。

## [game/watermelon/0.1.0] - 2026-08-07

### 追加
- `Mu3Library.Game.WatermelonGame`: board、item、merge、configuration、input の runtime assembly を追加しました。
- `BoardArea`: board fitting、collision boundary、正規化位置変換、camera projection helper、初期化安全な `Try...` variant を追加しました。
- `BoardItemsConfig`: 0 始まりの index で扱う 11 個の固定 fruit item を追加しました。
- `BoardItemScoreRule`: 標準の三角数 progression を提供する virtual `GetScore(int)` score extension point を追加しました。
- Watermelon Game sample: `BoardConfig` asset、fruit/background image、sample manager/core script、プレイ可能な `Demo` scene を追加しました。

### 変更
- `BoardItemScaleRule`: item size が board area の local 幅を使用し、orthographic / perspective camera 計算に対応するよう変更しました。

### 修正
- `BoardArea`: board bounds と生成された boundary collider の配置を修正しました。
- `BoardItem`: 設定 sprite に合わせて円形 collider の半径を同期しました。

## [base/0.21.0] - 2026-08-03

### 変更
- `ButtonInvokeAttribute`: シリアライズされたフィールド方式を、引数なしで `void` を返すインスタンスメソッド方式へ置き換えました。適用されたメソッドを直接呼び出すため、同名のオーバーロードがあっても `AmbiguousMatchException` は発生しません。label とボタン高さは任意で、label を省略すると `Invoke {method name}` 形式で表示されます。

### 削除
- `ButtonInvokeAttribute` のフィールド適用、メソッド名引数、`drawProperty` オプション。

## [base/0.20.0] - 2026-08-03

### 追加
- `IAddressablesManager` / `AddressablesManager`: 複数のアセットをロードし、各 resource location の `PrimaryKey` でインデックスした `Dictionary<string, T>` を返す `LoadAssetsWithKeys<T>` と `LoadAssetsWithKeysAsync<T>` を追加しました。

### 変更
- `LocalizationDataExporterDrawer`: `Split by Table` トグルを削除し、共有 `{ClassName}Locales` スクリプト、各テーブルの `EntryData` インスタンスを含むテーブルごとの `TableData` 派生スクリプト、簡潔な root テーブルインデックスを常に生成するようにしました。

## [base/0.19.1] - 2026-08-02

### 修正
- `AddressablesManager`: `MU3LIBRARY_ADDRESSABLES_SUPPORT` と `MU3LIBRARY_UNITASK_SUPPORT` の両方が定義されている場合にのみ UniTask 実装がコンパイルされるように保護しました。
- `ResourceLoader`: キャッシュされた `GameObject`、`Component`、`AssetBundle` インスタンスはローダーのキャッシュから解放しつつ、`Resources.UnloadAsset` を直接呼び出さないように修正しました。

## [base/0.19.0] - 2026-07-29

### 追加
- `ICoreRoot` / `CoreRoot`: Core の準備完了を監視する `OnCorePrepared` イベントと、一度だけ実行する `SubscribeOnCorePreparedOnce<T>(Action)` / `SubscribeOnCorePreparedOnce(Type, Action)` API を追加しました。
- `CoreBase` / `IDICore`: Core の準備状態を確認する `IsPreparing` および `IsPrepared` を追加しました。

## [base/0.18.0] - 2026-07-28

### 追加
- `ICoreRoot` / `CoreRoot`: Core の初期化完了を監視する `OnCoreInitialized` イベントと、一度だけ実行する `SubscribeOnCoreInitializedOnce<T>(Action)` / `SubscribeOnCoreInitializedOnce(Type, Action)` API を追加しました。

### 変更
- `CoreBase` / `IDICore`: `IsPrepared` を `IsInitialized` に改名し、DI scope の初期化完了後に Core 初期化通知が発生するようにしました。
- `CoreRoot`: Core 初期化通知を Core scope の初期化後に行うようにし、初期化購読が破棄可能な `ISubscriptionInfo` token を返すようにしました。
- Template サンプル: `WaitForOtherCore` callback を Core 間の `[Inject]` 依存性に置き換えました。

### 削除
- `CoreBase.WaitForOtherCore<TCore>`: 旧 Core 間準備状態待機 helper を削除しました。

## [base/0.17.0] - 2026-07-27

### 追加
- `IObjectInjector`: `ContainerScope` の内部を公開せず、コンテナ外で生成されたオブジェクトにも既存の `[Inject]` フィールドとプロパティ注入を適用できる限定的な注入契約を追加しました。
- `MVPManager`: コンテナ管理下のインスタンスが presenter pool から新規作成または再利用された presenter に、初期化前に `[Inject]` メンバー注入を適用するようにしました。
- `Mu3Library.Foundation`: 再利用可能な subscription infrastructure のための Unity 非依存 runtime assembly を追加しました。

### 変更
- `AddressableGroupDataExporterDrawer`: 生成される Addressables データを `{ClassName}Labels` の文字列ラベルスクリプト、グループごとの `GroupData` 派生スクリプト、ネストした `EntryData` 派生アセットクラス、簡潔な root グループインデックスへ再構成しました。split トグルと `LabelData` ランタイム型を削除しました。
- `SubscribeHandler`: 再利用可能な one-shot subscription 実装を `Mu3Library.Foundation` へ移動し、`Mu3Library.Event` namespace と public API は維持しました。
- `SubscribeHandler`: logging integration を再設計するまで Foundation の診断ログを一時的にコメントアウトしました。
- `SubscribeHandler` / `SubscriptionInfo`: subscription lifecycle の冪等な解除、例外安全な cleanup、one-shot callback cleanup、内部 ID 衝突防止を強化しました。
- Event Bus interface と実装: one-shot subscription メソッドが `uint` ID ではなく、破棄可能な `ISubscriptionInfo` token を返すように変更しました。

## [base/0.16.0] - 2026-07-12

### 変更
- `ContainerScope`: `RegisterClass<T>()` で生成されたクラスを含む `CoreBase` 登録サービスが、生成後かつライフサイクル callback の前に `[Inject]` フィールドとプロパティへ自動注入されるようにしました。factory 生成インスタンスと事前生成して登録したインスタンスにも適用されます。

## [base/0.15.0] - 2026-07-01

### 追加
- `ISceneLoader` / `SceneLoader`: `PreloadSingleSceneWithAddressablesAsync`、`ActivateSingleSceneWithAddressablesAsync`、`LoadSingleSceneWithAddressablesAsync`、`PreloadAdditiveSceneWithAddressablesAsync`、`ActivateAdditiveSceneWithAddressablesAsync`、`LoadAdditiveSceneWithAddressablesAsync`、`UnloadAdditiveSceneWithAddressablesAsync` の Addressables UniTask helper を追加しました。
- `ISceneLoaderEventBus` / `SceneLoader`: single / additive scene lifecycle 更新向けに構造化 `SceneLifecycleInfo` callback を追加しました。payload は要求 target/key を維持したまま `ResolvedSceneName` を公開し、Addressables の runtime scene name がまだ解決されていない間は `UnnamedAddressableScene` を使います。
- `ScenePhase`: 構造化 lifecycle callback が additive unload 完了を明示的に報告できるよう `Unloaded` を追加しました。

## [urp/0.2.0] - 2026-06-24

### 追加
- `Mu3Library.URP.Cam.CameraStackSetter`: `SetCameraStackToMainAsFirst`、`SetCameraStackToMain(Camera)`、`SetCameraStackToMain(Camera, int)`、`SetCameraStackAsFirst(Camera, Camera)`、`SetCameraStack(Camera, Camera)`、`SetCameraStack(Camera, Camera, int)` helper を追加し、任意の URP overlay camera を `Camera.main` または明示的な root camera stack に挿入できるようにしました。

### 変更
- `Mu3Library_URP/package.json`、`README.md`、各ローカライズ README、各ローカライズ changelog: URP パッケージ version を `0.2.0` へ更新し、公開 UPM install tag 参照もあわせて更新しました。

## [urp/0.1.5] - 2026-06-21

### 削除
- `Mu3Library_URP/Runtime/Scripts/AGENTS.md`、`Mu3Library_URP/Runtime/Shaders/AGENTS.md`、`Mu3Library_URP/Samples~/AGENTS.md`: import 対象の URP パッケージ表面から package-local agent routing 文書を削除し、Unity package import 時に `.meta` とずれた AGENTS 文書が含まれないよう整理しました。

### 変更
- `Mu3Library_URP/package.json`、`README.md`、各ローカライズ README: URP パッケージ version を `0.1.5` へ更新し、公開 UPM install tag 参照もあわせて更新しました。

## [base/0.14.2] - 2026-06-20

### 変更
- `IMVPManager` / `MVPManager` / `PresenterBase`: `OpenOptions` を削除し、直接 `HostOptions` を受け取るオーバーロードへ置き換えつつ、`Open` / `OpenAsChild` の convenience オーバーロードは引き続き最後の明示 open シグネチャ 1 つへだけ委譲する形を維持しました。

## [base/0.14.1] - 2026-06-17

### 追加
- MVP UI runtime に `OpenOptions` と `HostOptions` を追加しました。これにより、連結して開く presenter で ownership と visual host、およびルートレイアウト配置を分けて設定できます。

### 変更
- `IMVPManager` / `MVPManager` / `PresenterBase`: 連結 presenter の open フローを `owner` 用語と明示的な host option 中心へリファクタリングしました。`HostOptions.Host` を指定しない場合は owner のルート view 配下へ配置する既定動作を維持しますが、毎回の open では owner の `RectTransform` 値をコピーする代わりに child view resource のルートレイアウトを再適用します。

## [base/0.14.0] - 2026-05-25

### 追加
- `ButtonInvokeAttribute` / `ButtonInvokeAttributeDrawer`: シリアライズされたフィールドに引数なしのインスタンスメソッドを呼び出す Inspector ボタンを表示する機能を追加し、Attribute サンプルでも `ConditionalHideAttribute` とあわせて例を追加しました。

## [base/0.13.0] - 2026-05-24

### 追加
- `GameObjectPool<T>`: 利用側がプール空時の生成を定義できる任意の `Create` デリゲートコンストラクターと、プール済みの非アクティブオブジェクトを破棄する `Clear()` を追加しました。

### 変更
- `GameObjectPool<T>`: 内部 `List<T>` を `Queue<T>` に切り替え、プール済みインスタンス ID を追跡して重複した非アクティブオブジェクトの再登録を防ぎ、resource 参照から直接 instantiate しないように変更しました。
  以前の `GameObjectPool(T resource)` コンストラクターは削除されたため、呼び出し側は `GameObjectPool(Create onCreate)` へ移行し、生成ロジックを明示的に渡す必要があります。

## [urp/0.1.4] - 2026-05-24

### 変更
- `Mu3Library_URP/package.json`: URP manifest が `com.github.doqltl179.mu3library.base` `0.13.0` に依存するよう更新し、パッケージメタデータを Base `0.13.0` に揃えました。

## [base/0.12.0] - 2026-05-24

### 追加
- `ISceneLoaderEventBus` / `SceneLoader`: 既存の `SubscribeOnSingleSceneLoadedOnce` を超えて、single-scene の `LoadStarted`、`Preloaded`、`Changed` コールバックと、additive の `LoadStarted`、`Preloaded`、`Loaded`、`Unloaded` コールバックまで one-shot 購読 helper を拡張しました。
  この変更により `ISceneLoaderEventBus` の実装契約が変わるため、custom 実装は upgrade 時に新しい one-shot 購読 method も実装する必要があります。
- `ILocalizationManagerEventBus` / `LocalizationManager`、`IAddressablesManagerEventBus` / `AddressablesManager`、`IMVPManagerEventBus` / `MVPManager`: localization の初期化完了/結果イベント、Addressables の初期化イベント、MVP の window lifecycle イベント向けに one-shot 購読 helper を追加しました。
  この変更により各 event-bus の実装契約が変わるため、custom 実装は upgrade 時に新しい one-shot 購読 method も実装する必要があります。
- `SubscribeHandler`: `Action`、`Action<T>`、`Action<T1, T2>` 登録向けの再利用可能な `SubscribeOnce(...)` オーバーロードを追加し、各 service が自分の handler instance を通して one-shot 購読を管理できるようにしました。

### 変更
- `SceneLoader`: `OnSingleSceneLoaded`、`OnAdditiveSceneLoaded`、`OnAdditiveSceneUnloaded` は、優先的に `SceneManager.sceneLoaded` / `SceneManager.sceneUnloaded` のタイミングへ揃えるように変更しました。一方で `OnAdditiveScenePreloaded` は引き続き activation 前の milestone のままです。あわせて Built-in / Editor の additive unload は `allowSceneActivation` で完了を遅延させなくなり、unload progress は基盤となる async operation の値をそのまま反映します。

## [base/0.11.0] - 2026-05-02

### 追加
- `.github/workflows/unity-compile-gate.yml`: `scripts/compile-gate/run-unity-compile.ps1` を実行する manual self-hosted Windows ワークフローと、push / pull request イベントで動く GitHub-hosted の案内 job を追加。

### 変更
- `IWebRequestManager` / `WebRequestManager`: UniTask WebRequest API に任意の `propagateCancellation` フラグを追加。デフォルトではキャンセルを失敗/既定値の経路として扱い、明示的なキャンセルが必要な呼び出し側だけが opt-in できるように変更。
- `ISceneLoader` / `SceneLoader`: シーン読み込み API を明示的な `Preload*`、`Activate*`、`Load*`、`Unload*` コマンド中心へ簡素化。fake loading 制御を削除し、phase/status 参照と同じ命名規則の `*Async` 待機 helper を追加し、Editor と Addressables のシーン読み込み surface も同じフローに揃えました。
  - `ISceneLoaderEventBus` を `LoadStarted`、`Preloaded`、`Loaded`、`Unloaded` の lifecycle callback 中心に保ちつつ progress callback を復元し、rejection 報告を `OnSceneCommandRejected(SceneCommandRejectedInfo)` へ統合したうえで、single-scene 遷移用の `OnSingleSceneChanged(previousSceneName, loadedSceneName)` を追加しました。
  - `UseFakeLoading`、`FakeLoadingTime`、および従来の CancellationToken ベース scene async helper 契約を削除。

### 修正
- `README.md` と各ローカライズ README: WebRequest の opt-in キャンセル伝播動作を文書化。

## [urp/0.1.3] - 2026-05-02

### 変更
- `Mu3Library_URP/package.json`: URP manifest が `com.github.doqltl179.mu3library.base` `0.11.0` に依存するよう更新し、パッケージリリースを Base `0.11.0` に揃えました。

## [urp/0.1.2] - 2026-04-26

### 追加
- `ShakeEffect` / `ShakePass`: URP の shake screen effect で振幅とは独立してループ周期を制御できるよう、`SetPeriod(float period)` を追加。
- `GaussianBlurEffect` / `GaussianBlurPass`: 対応する pass と shader 実装を含む新しい URP フルスクリーン gaussian blur effect を追加。
- `DepthOutlineEffect` / `DepthOutlinePass`: threshold を変えずに depth ベースの outline を太くできるよう、`SetOutlineThickness(float outlineThickness)` と対応するサンプル slider を追加。

### 変更
- `IScreenEffect` / `IScreenEffectManager`: URP ScreenEffect の契約インターフェース名を `IPassInjector` から変更し、マネージャー登録 API を `RegisterPass` / `UnregisterPass` から `RegisterEffect` / `UnregisterEffect` に整理して、現在の effect ベースのフローと公開 API 名を一致させました。
- `ScreenEffectBase` / `ScreenPassBase`: カスタム URP ScreenEffect と Pass 実装向けの共通基底クラスを追加し、active 状態、dispose、pass 生成、shader/material のライフサイクル管理を共通化しました。
- `ScreenEffectManager` / `IScreenEffectManager`: URP の ScreenEffect パス登録クラスとインターフェース名を、現在の責務に合わせて `PostVolumeManager` / `IPostVolumeManager` から改名。Unity Volume ベースの責務を表さなくなったため。
- `ScreenEffect` サンプル: `ScreenEffectCore` を既存の handler 中心セットアップのまま維持し、grayscale / shake / gaussian blur / depth outline と同じ統合パターンで effect を追加できるよう、対応する sample handler スクリプトを追加。
- `GaussianBlurEffect` / `GaussianBlurPass`: フルスクリーン blur API surface、sample handler、serialized sample field、sample scene object 名を正式な gaussian blur 命名へ確定し、公開調整項目も `Blur Radius` に統一。もしこのブランチ上の未リリース blur プロトタイプを採用していた場合は `GaussianBlur*` へ移行が必要。

### 修正
- `ShakeEffect` / `ShakePass`: `SetPeriod(float period)` の変更時にアニメーション途中で揺れ位置が別オフセットへ跳ばないよう、現在の位相を維持するよう修正。
- `Mu3Library_URP/package.json`: `ScreenEffect` サンプルをパッケージ manifest の `samples` 一覧に公開し、Unity Package Manager から検出およびインポートできるよう修正。

## [base/0.10.0] - 2026-04-26

### 追加
- `IMVPManager`: 親リンク付き `Open<TPresenter>(IPresenter parent, ...)` オーバーロード 4 種を追加 (引数なし、`Arguments` あり、`OutPanelSettings` あり、両方あり)。親リンクで presenter を開くと、子の RectTransform が親に連結され、anchored position・size delta・local scale を引き継ぎます。
- `IPresenter`: ランタイムで presenter の RectTransform レイアウト値を読み書きできるよう `AnchoredPosition`、`SizeDelta`、`LocalScale` プロパティを追加。

## [base/0.8.0] - 2026-04-05

### 追加
- `AudioManager`: `PlayBgmPlaylist(AudioClip[] clips, ...)` および `StopBgmPlaylist()` による BGM プレイリスト機能を追加。
  - `AudioClip` の配列を受け取り、順番に連続再生する。
  - `loopCount`: 0 以下 = 無限サイクル; 正の値 = その回数だけ全サイクルを再生 (デフォルト: -1)。
  - `shuffle`: 各サイクル前に Fisher-Yates アルゴリズムで再生順をランダム化 (デフォルト: false)。
  - `interval`: トラック間の待機時間（秒）(デフォルト: 1.0)。
  - `PlaySfx` と同じパターンで 8 種類のオーバーロードを提供。
  - `PlayBgmPlaylist` 呼び出し時、現在再生中の BGM を先に停止する。
  - `StopBgm` または `StopBgmPlaylist` 呼び出し時にプレイリストを非アクティブ化する。
  - インターバルのカウントダウンはポーズを考慮し、BGM が一時停止中はタイマーが進まない。
- `IAudioManager`: 新しい `IAudioManager.BgmPlaylist.cs` partial ファイルを通じて `PlayBgmPlaylist` オーバーロードおよび `StopBgmPlaylist` を追加。
- `ResourcesPathExporterDrawer`: プロジェクト内の `*/Resources/*` パスのアセットを自動スキャンし、フォルダー階層を入れ子 static クラスで表現する C# スクリプトを生成するエディター Drawer。各アセットはリソース相対パス（拡張子なし）とファイル名を保持する `ResourcePathData` フィールドとして公開される。
- `ResourcePathData`: `Path` と `Name` 文字列プロパティを持つ `Mu3Library.Resource.Data` 名前空間の新しいクラス。

### 変更
- `LocalizationNameExporterDrawer`、`AddressableGroupNameExporterDrawer`、`InputSystemNameExporterDrawer`: それぞれ `LocalizationDataExporterDrawer`、`AddressableGroupDataExporterDrawer`、`InputSystemDataExporterDrawer` に改名。関連するサンプル `.asset` ファイルも同様に改名。
- `LocaleData`、`EntryData`、`TableData`: `Mu3Library.Localization.Data` 名前空間のスタンドアロン public クラスに移動; コンストラクターを `internal` から `public` に変更; `#if MU3LIBRARY_LOCALIZATION_SUPPORT` ガードを削除（Unity.Localization への依存なし）。
- `EntryData`: `TableName` プロパティを追加; コンストラクターが `EntryData(string tableName, string key, string id)` に更新。
- `LocalizationDataExporterDrawer`: 生成スクリプトに `LocaleData`・`EntryData`・`TableData` クラス定義をインラインで含めず、`using Mu3Library.Localization.Data;` でインポート。`EntryData` 構築時に最初の引数としてテーブル名を渡すよう変更。
- `LabelData`、`EntryData`、`GroupData`: `Mu3Library.Addressable.Data` 名前空間にスタンドアロン public クラスとして追加（`#if` ガードなし; 純粋 C#）。`GroupData` は生成される per-group sealed class の基底クラスとなり、`Name`、`Entries`、`Labels` 辞書を保持。
- `AddressableGroupDataExporterDrawer`: 生成スクリプトの構造を Localization パターンに合わせるよう変更 — `Labels` クラスは `const string` の代わりに `LabelData` インスタンスを保持; `Groups` クラスは型付き `*Data` グループインスタンスと `IReadOnlyDictionary<string, GroupData> All` を保持; per-group クラスは `sealed class *Data : GroupData` 形式で生成。非フォルダーエントリーは `EntryData` フィールド、フォルダーエントリーは `EntryData Data` フィールドと `Assets` 内部クラスを維持。生成コードに `using Mu3Library.Addressable.Data;` を含む。

## [base/0.6.0] - 2026-03-23

### 追加
- `MVPManager` / `IMVPManager`: `FocusIgnoredLayers` プロパティと `SetFocusIgnoredLayer(string layerName, bool ignored)` メソッドを追加。
  - 無視（ignored）レイヤーの Presenter はフォーカスおよび `OutPanel` 更新の計算から除外される。
  - 無視レイヤーは実行時にトグル可能で、変更時に即座に `UpdateFocus()` が呼ばれる。
- `LocalizationNameExporterDrawer`: 生成スクリプトにルート `Locales` クラス（`All` 文字列配列、およびロケールごとに `Code`・`EnglishName`・`NativeName` を `const string` で公開する内部クラス）とルート `Tables` クラス（`All` 文字列配列、および各テーブルクラスの `Name` を参照する `const string` エントリ）を追加。各テーブルクラスにも、ルート `Locales` 構造を `const string` 参照でミラーリングする `Locales` 内部クラスが追加される。
- `AddressableGroupNameExporterDrawer`: 生成スクリプトにルート `Groups` クラス（グループクラスの `Name` を参照する `const string` エントリと `All` 配列）、ルート `Labels` クラス（全グループ・エントリから収集した一意のラベルを `All` 配列と `const string` 値で提供）、およびルート `Labels` エントリを `const string` 参照でミラーリングするグループごとの `Labels` 内部クラスを追加。

## [base/0.5.0] - 2026-03-18

### 変更
- リポジトリをモノレポ構成に再編: `Mu3Library_Base/` と `Mu3Library_URP/` は独立した UPM パッケージに、`UnityProject_BuiltIn/` と `UnityProject_URP/` は別個の開発プロジェクトとして分離。
- `.gitignore` のパターンに `**/` プレフィックスを追加し、モノレポ配下の全サブプロジェクトを対象に包含するよう改善。

### 修正
- `CoreBase.WaitForOtherCore`: `CoreRoot.Instance` が null のとき（例: アプリ終了時）に発生していた `NullReferenceException` を修正。
- `CoreBase.GetClassFromOtherCore`: 同様の null 安全処理を適用。
- `ContainerScope.ResolveFromCore`: 同様の null 安全処理を適用。
- ドキュメント: 全 README の `ConfigureContainer()` コード例を修正 — 誤った `ContainerScope scope` パラメーターを削除し、サービス登録に `RegisterClass<T>()` を使用するよう修正。

## [base/0.4.7] - 2026-03-15

### 追加
- `ScriptBuilder`: `ArrayBlock` 構造体（`FieldName`、`Values`）と `AppendArrayBlock` メソッドを追加。
  - `ArrayBlock` を `CodeBlock.Content` リストに `string`・`CodeBlock` と並べて配置可能。
  - インデントは `ScriptBuilder` が自動処理し、`CodeBlock` の出力と統一。

### 変更
- `AddressableGroupNameExporterDrawer`: `BuildArrayLines` ヘルパーを `ScriptBuilder.ArrayBlock` で置き換え。
  - `AllNames`・`AllAddresses`・`Labels.All` 配列の宣言が `foreach` ループから単一の `.Add()` 呼び出しに短縮。

## [base/0.4.6] - 2026-03-15

### 追加
- `AudioManager.Resource`: キーベースの `AudioClip` 登録システムを追加。
  - `RegisterAudioResource(string key, AudioClip clip)`: 単一のクリップをキーに登録。
  - `RegisterAudioResources(Dictionary<string, AudioClip> resources)`: 複数のクリップを一括登録。
- `IAudioManager` / `AudioManager`: 登録済みキーでオーディオを再生する `WithKey` オーバーロードを全チャンネルタイプに追加。
  - BGM: `PlayBgmWithKey`, `PlayBgmForceWithKey`, `TransitionBgmWithKey`
  - SFX: `PlaySfxWithKey`, `StopFirstSfxWithKey`, `FadeInSfxWithKey`, `FadeOutFirstSfxWithKey`
  - Environment: `PlayEnvironmentWithKey`, `StopFirstEnvironmentWithKey`, `FadeInEnvironmentWithKey`, `FadeOutFirstEnvironmentWithKey`

### 変更
- `IAudioManager.Bgm`, `IAudioManager.Sfx`, `IAudioManager.Environment`: インターフェース宣言をアルファベット順に並べ替え、アクション種別ごとにグループ化して可読性を向上。
- `AudioManager.Bgm`, `AudioManager.Sfx`, `AudioManager.Environment`: publicメソッドをアルファベット順に並べ替え。
- `WithKey` オーバーロードは委譲パターンを使用 — 短いオーバーロードはフル引数のオーバーロードに委譲し、`TryGetCachedAudioResource` の呼び出しはそこで一度だけ行われる。

## [base/0.4.5] - 2026-03-14

### 変更
- `AddressableGroupNameExporterDrawer`: サブアセットのクラス名が親クラス名で始まる場合、その接頭辞を除去するよう変更。
  - 例: 親 `Views`、サブアセット `ViewsDialoguePanelPrefab` → `DialoguePanelPrefab` として出力。
  - ネストされたフォルダー階層にも再帰的に適用。

## [base/0.4.4] - 2026-03-14

### 変更
- `AddressableGroupNameExporterDrawer`: フォルダーエントリーのサポートを追加。
  - `AssetDatabase.IsValidFolder()` でグループにフォルダーとして登録されたアセットを検出。
  - フォルダーエントリーの場合、`GatherAllAssets()` でサブアセットを収集し、`Assets` inner static class にネストして出力。
  - エディタープレビューでフォルダーエントリーは `[Folder]` プレフィックスで示され、サブアセットはインデントして表示。

## [base/0.4.3] - 2026-03-14

### 追加
- `AddressableGroupNameExporterDrawer`: エディター上で全 Addressable グループを読み取り、グループ名・アセット名・アドレス(key)・ラベルをネストした C# static クラスとして書き出すエディタードロワーを追加（`MU3LIBRARY_ADDRESSABLES_SUPPORT` 条件付きコンパイル）。
  - `Labels` 内部クラスにラベルごとの `const string` フィールドと、全ラベル値を格納した `static readonly string[] All` を提供。
- `UtilWindow`: ユーティリティウィンドウのドロワー一覧に `AddressableGroupNameExporter` サンプルアセットを追加。
- `Template`: Addressable グループ/アドレス定数の生成例として `AddressableGroupKeys` を追加。
- `Mu3Library.Editor.asmdef`: `Unity.Addressables` および `Unity.Addressables.Editor` のオプション参照と `MU3LIBRARY_ADDRESSABLES_SUPPORT` バージョン定義を追加。

## [base/0.4.2] - 2026-03-08

### 追加
- `LocalizationNameExporterDrawer`: Localization の string table 名と entry key を C# 定数として書き出し、事前宣言された参照に使えるエディタドロワーを追加。
- `UtilWindow`: ユーティリティウィンドウのドロワー一覧に `LocalizationNameExporter` サンプルアセットを追加。
- `Template`: Localization テーブル/キー定数の生成例として `LocalizationTableKeys` を追加。

### 変更
- `InputSystemNameExporterDrawer` と `LocalizationNameExporterDrawer`: 動作は変えずに、backing field とキャッシュ済み accessor を区別しやすいよう private serialized helper メンバー名を整理。

### 修正
- `LocalizationNameExporterDrawer`: エントリキーから正しい PascalCase クラス名を生成するよう `SanitizeIdentifier` を修正。`-` などの非識別子文字は単語境界として扱われ、省略されて次の文字が大文字化。`_` はそのまま出力され次の文字も大文字化（例: `my-key_name` → `MyKey_Name`）。

## [base/0.4.0] - 2026-03-08

### 追加
- `AudioSourceSettings`: ループ動作をインスタンスごとに制御できる `LoopCount` および `LoopInterval` プロパティを追加。
  - `LoopCount`: 再生回数（`≤0` = 無限ループ、`1` = 1回再生）。
  - `LoopInterval`: ループサイクル間の待機時間（秒）。
- `AudioSourceSettings`: よく使われる設定のための名前付きプリセットインスタンスを追加。
  - `Standard`（無限ループ、2D）、`OneShot`（1回再生、2D）
  - `BgmStandard`、`BgmStandard3D`
  - `SfxStandard`、`SfxStandard3D`
  - `EnvironmentStandard`、`EnvironmentStandard3D`
- `Audio3dSoundSettings.Standard3D`: 完全な3D空間ブレンド（`spatialBlend = 1`）を持つ新しいプリセットを追加。
- `AudioController`: `AudioSourceSettings` の `LoopCount` および `LoopInterval` によって制御されるインターバル付きループ再生機能を追加。
- `AudioController`: 完了コールバックをサポートする `FadeIn` / `FadeOut` コルーチン API を追加。

### 変更
- `FadeInFirstSfx(AudioClip, float)` を `FadeInSfx(AudioClip, float)` に改名し動作を変更: 既存の再生中インスタンスを対象とする代わりに、**新しい SFX インスタンス**をボリューム `0` から再生してフェードイン。
- `FadeInFirstEnvironment(AudioClip, float)` を `FadeInEnvironment(AudioClip, float)` に改名し、同様の動作変更を適用。
- `IAudioManager`: `SourceSettings`、`BaseSettings`、`SoundSettings` プロパティを削除（呼び出しごとの `AudioSourceSettings` パラメータで代替）。
- `AudioManager` および `IAudioManager` をカテゴリ（`Bgm`、`Sfx`、`Environment`）別の partial クラスファイルに分割。公開 API の変更なし。

## [base/0.3.3] - 2026-03-02

### 追加
- `AudioManager`: 環境音再生のための `EnvironmentController` 機能を追加。
  - 新しい `EnvironmentController` クラス: `EnvironmentVolume` をカテゴリボリュームとして音声を再生。
  - `EnvironmentInstanceCountMax` プロパティを追加（デフォルト: `3`、最大: `5`）。
  - `EnvironmentVolume`、`CalculatedEnvironmentVolume`、`ResetEnvironmentVolume()` を `AudioManager` および `IVolumeSettings` に追加。
  - `PlayEnvironment`、`StopFirstEnvironment`、`StopEnvironmentAll`、`PauseEnvironmentAll`、`UnPauseEnvironmentAll` メソッドを `AudioManager` および `IAudioManager` に追加。
  - `OnEnvironmentVolumeChanged` イベントを `IAudioManagerEventBus` に追加。
  - `Stop()`、`Pause()`、`UnPause()` が環境音も対象に含むよう更新。

## [base/0.3.2] - 2026-03-02

### 修正
- `Mu3WindowDrawer`: 派生 Drawer での `BeginChangeCheck` / `RecordObject` / `SetDirty` の定型コードを排除するため、基底クラスに `DrawWithUndo<T>(Func<T>, Action<T>, string)` ヘルパーを追加。
- `Mu3WindowDrawer`: `DrawFoldoutHeader1` および `DrawFoldoutHeader2` が明示的な `!=` 比較ではなく `EditorGUI.BeginChangeCheck` / `EndChangeCheck` パターンに統一された。
- `DependencyCheckerDrawer`、`FileFinderDrawer`、`InputSystemNameExporterDrawer`、`MVPHelperDrawer`、`ScreenCaptureDrawer`: すべてのインタラクティブフィールドが新しい `DrawWithUndo<T>` ヘルパーを通じて undo/redo 状態を正しく記録するよう修正。

## [base/0.3.1] - 2026-03-02

### 修正
- `MVPManager`: View が Load 中に素の状態（例: alpha 1）で一フレームレンダリングされる同期ズレを修正。
  - `Open()` 呼び出し時に即座に `SetActiveView(true)` していた処理を `SetActiveView(false)` に変更し、
    Load 完了後・`Open()` 開始直前に `SetActiveView(true)` を呼ぶように修正。
  - これにより、アニメーション（例: alpha 0→1）が View の初期状態と同期してから開始されるようになります。

## [base/0.3.0] - 2026-03-01

### 追加
- `InputSystemManager`: 新しい Input System モジュールを追加（`MU3LIBRARY_INPUTSYSTEM_SUPPORT` が必要）:
  - カスタム ID で `InputActionAsset` を登録; GUID ベースおよび名前ベースのアクション/マップ検索をサポート。
  - `StartInteractiveRebind(...)` による対話的リバインド; デバイスタイプフィルタリングとキャンセルコントロールをサポート。
  - エセット/アクションマップ/アクション単位でのバインディングオーバーライドの JSON 保存・適用。
  - エセット全体または個別アクションマップの有効化/無効化。
- `InputSystemNameExporterDrawer`: Input System アクション名を文字列定数としてエクスポートするエディタドロワーを追加。
- `LocalizationCharacterCollectorDrawer`: Localization ストリングテーブルから文字を収集・確認するエディタドロワーを追加。
- `PresenterBase.CloseSelf(bool forceClose = false)`: Presenterが外部の呼び出し元を必要とせず、注入された `IMVPManager` 参照を通じて自分自身を閉じることができます。

### 変更
- `PresenterBase.Initialize(View, Arguments)` および `PresenterBase.Initialize(Arguments)` が `public` から `internal` に変更されました。
  - 初期化処理は `MVPManager` が独占的に管理するようになり、外部コードから直接呼び出すことはできません。
- `LayerCanvas` が各アイテムに合わせて Layer 値を自動的に同期するようになりました。

## [base/0.2.3] - 2026-02-16
### 変更
- Audio ボリューム契約から EventBus 継承を分離:
  - `IAudioVolumeSettings` は `IAudioManagerEventBus` を継承しません。
- Observable API が外部利用向けの読み取り専用公開をサポート:
  - `Value` + `Subscribe(...)` 参照用の `IObservableValue<TValue>` を追加
  - `ObservableProperty<T>` と `ObservableDictionary<TKey, TValue>` に `ReadOnly` 公開を追加
  - 購読トークン処理を専用 `SubscriptionToken` ファイルへ分離
- MVP UI 設定とランタイム安全性を改善:
  - `OutPanelSettings` は明示的なシリアライズ済みバックフィールドを持つシリアライズ可能構造体に更新
  - `OutPanelSettings.Standard` のデフォルト dim カラーのアルファ値を `0.5f` に変更
  - `MVPManager` はフォーカス更新時に `EventSystem` の存在を検証し、欠落時に明示的なエラーログを出力

## [base/0.2.0] - 2026-02-14

### 追加
- Scene UniTask 非同期 API を追加（キャンセル対応）:
  - `ISceneLoader.LoadSingleSceneAsync`
  - `ISceneLoader.LoadAdditiveSceneAsync`
  - `ISceneLoader.UnloadAdditiveSceneAsync`

### 変更
- Addressables/Localization の初期化契約が明示的な結果状態を提供:
  - `IsInitialized`
  - `IsInitializing`
  - `InitializeError`
  - `OnInitializeResult` イベント
  - `InitializeWithResult(Action<bool, string>)` API
- WebRequest API に構造化された結果型を追加:
  - `WebRequestResult<T>` (`IsSuccess`, `StatusCode`, `ErrorMessage`, `ResponseHeaders`, `Data`)
  - コールバック API: `GetWithResult`, `PostWithResult`, `GetDownloadSizeWithResult`
  - UniTask API: `GetResultAsync`, `PostResultAsync`, `GetDownloadSizeResultAsync`
  - 結果型 API にリクエストのタイムアウト/リトライ設定を追加
- CoreBase のシリアライズ実行順序設定により Core 実行順序の決定性を強化
- Scene アンロードのライフサイクルイベントを明示化:
  - `OnAdditiveSceneUnloadStart`
  - `OnAdditiveSceneUnloadEnd`
  - `LoadingCount` が Additive アンロード処理を含むように改善
- サービスイベント契約を専用の EventBus インターフェースへ分離:
  - `IAddressablesManagerEventBus`
  - `ILocalizationManagerEventBus`
  - `ISceneLoaderEventBus`
  - `IMVPManagerEventBus`
  - `IAudioManagerEventBus`
  - 既存サービスインターフェースはこれらの `event` メンバーを直接宣言しない

## [base/0.1.11] - 2026-02-08

### 🌟 概要

**大規模なアーキテクチャの見直し** - 新しいDIコンテナシステム、強化されたMVPパターン、包括的なマネージャーシステムを含む完全なパッケージ構造の再編。このリリースは、ライブラリのコアアーキテクチャの根本的な再設計を表しています。

### ⚠️ 破壊的変更 (BREAKING CHANGES)

#### パッケージ構造
- **完全なフォルダー構造の再編成**: `Runtime/`と`Editor/`ディレクトリに分離
- **アセンブリ定義の更新**: 適切な依存関係を持つ新しいasmdefファイル
- **ネームスペースの変更**: すべてのコードが`Mu3Library`ネームスペース階層に移動
  - `Mu3Library.DI` - 依存性注入(Dependency Injection)
  - `Mu3Library.MVP` - UIパターン
  - Audio、Sceneなどのモジュール固有のネームスペース

#### API変更
- **MVPパターン**: MVPシステムの完全な書き直し
  - `Presenter<TView, TModel, TArgs>`シグネチャの変更
  - `View`ライフサイクルメソッドの構造変更
  - `MVPManager` APIの完全な再設計
  - アニメーションシステムがMVPビューに統合
- **DIコンテナ**: 新しい注入システムが手動初期化に置き換わる
  - 依存性注入のための`[Inject]`属性
  - `CoreBase`と`CoreRoot`ベースのアーキテクチャ
- **ResourceLoader**: DIベースに変更、もはや静的ではない
- **SceneLoader**: 個別の実装を持つインターフェースベース
  - Editorシーンのための`ISceneLoader.Editor`
  - Addressablesシーンのための`ISceneLoader.Addressables`

#### 削除された機能
- ❌ **InputSystemヘルパー** (`InputSystem_Actions`, `InputSystemHelper`)
- ❌ **MarchingCubesシステム** (コンピュートシェーダーシステム全体を削除)
- ❌ **PostEffect/CommandBufferエフェクト** (Blur、EdgeDetect、GrayScale、Toonシェーダー)
- ❌ **カメラビューコンポーネント** (FirstPerson、ThirdPerson、FreeViewカメラ)
- ❌ **カスタムUIコンポーネント** (DatePicker、IntSlider)
- ❌ **古いサンプルシーン** (Sample_InputAction、Sample_CustomUI、Sample_CommandBufferEffect、Sample_CameraView、Sample_MarchingCubes、Sample_RenderingPipeline)

### ✨ 主要機能

#### 🏗️ 依存性注入(DI) Container
- 3つのライフタイムスコープを持つカスタムDIコンテナ:
  - `Singleton`: コンテナごとに1つのインスタンス
  - `Transient`: リクエストごとに新しいインスタンス
  - `Scoped`: スコープごとに1つのインスタンス
- モジュール式システム設計のための`CoreBase`アーキテクチャ
- 自動依存性解決のための`[Inject]`属性
- `[Inject(typeof(OtherCore))]`によるクロスコア注入のサポート
- インターフェースベースのライフサイクル管理:
  - 初期化のための`IInitializable`
  - UpdateループのためのI`Updatable`
  - LateUpdateループのための`ILateUpdatable`
  - クリーンアップのための`IDisposable`

#### 🎨 強化されたMVPパターン
- DI統合を備えた完全に再設計されたMVPシステム
- **AnimationView**システムと設定可能なアニメーション:
  - シングルカーブアニメーションのための`OneCurveAnimation`
  - デュアルカーブアニメーションのための`TwoCurveAnimation`
  - 再利用可能な設定のための`AnimationConfig` ScriptableObject
- **MVPCanvasSettings**による細かいCanvas設定:
  - Canvasコンポーネント設定
  - CanvasScaler設定
  - GraphicRaycaster設定
  - 背景/ディミングのためのOutPanelシステム
- 適切な初期化順序を持つ強化されたビューライフサイクル
- リソースベースおよびカメラベースのビュー読み込み
- ローディング画面の統合

#### 📦 マネージャーシステム
- **AddressablesManager**: キャッシングを含む完全なAddressablesサポート
  - 参照カウントによるアセットのロード/アンロード
  - シーン読み込みのサポート
  - 進行状況の追跡
  - UniTask統合
- **LocalizationManager**: Unityローカライゼーション統合
  - 非同期初期化
  - ロケール切り替え
  - 文字列テーブルへのアクセス
  - UniTaskサポート
- **WebRequestManager**: HTTPリクエスト処理
  - GET/POSTリクエスト
  - ダウンロードサイズのクエリ
  - UniTask統合
  - コールバックベースの代替
- **AudioManager**: 強化されたオーディオシステム
  - 3D空間オーディオサポート
  - 個別のBGMとSFXコントローラー
  - `IVolumeSettings`を通じたボリューム管理
  - AudioSourceプーリング
- **SceneLoader**: 柔軟なシーン読み込み
  - エディターシーン読み込み
  - Addressablesシーン読み込み
  - 追加(Additive)シーンサポート
  - 進行状況イベント
  - シーン読み込みポリシー(重複許可/防止)
- **ResourceLoader**: 強化されたResourcesフォルダー管理
  - 型安全な読み込み
  - 参照カウントによるキャッシング
  - UniTaskサポート

#### 🔧 ユーティリティ & 拡張機能
- **Observable型**: データバインディングサポート
  - `ObservableProperty<T>`, `ObservableBool`, `ObservableInt`, `ObservableFloat`, `ObservableLong`, `ObservableString`
  - コレクション変更イベントを持つ`ObservableList<T>`
  - ディクショナリイベントを持つ`ObservableDictionary<TKey, TValue>`
- **GameObjectPool**: コンポーネントプーリングシステム
- **Extensions**: 豊富な拡張メソッド
  - `CameraExtensions`: カメラプロパティのコピー
  - `TransformExtensions`: 子を含むレイヤー管理
  - `intExtensions`: ビット演算
  - Canvas関連の拡張
- **PlayerPrefsLoader**: 型安全なPlayerPrefsアクセス

### 🎯 追加

#### コアシステム
- モジュール式アーキテクチャのための`CoreBase`と`CoreRoot`
- サービス登録と解決のための`ContainerScope`
- サービス設定のための`ServiceDescriptor`
- インターフェースを通じた自動ライフサイクル管理

#### UI/MVP
- ビューアニメーションのための`AnimationHandler`
- `AnimationConfig`, `OneCurveAnimation`, `TwoCurveAnimation` ScriptableObject
- UI背景のための`OutPanel`システム
- 細かいキャンバス制御のための`MVPCanvasSettings`
- CameraとResourceバリアントを持つ`IMVPManager`インターフェース

#### マネージャー
- 完全なCRUD操作を持つ`IAddressablesManager`
- ローカライゼーションのための`ILocalizationManager`
- ネットワークリクエストのための`IWebRequestManager`
- ボリューム制御インターフェースを持つ`IAudioManager`
- EditorとAddressables実装を持つ`ISceneLoader`
- Resources管理のための`IResourceLoader`
- PlayerPrefsのための`IPlayerPrefsLoader`

#### エディターツール
- **Mu3Window**: 統合ユーティリティウィンドウ
  - MVPHelper: MVPボイラープレートコードの生成
  - SceneList: 高速シーンナビゲーション
  - FileFinder: アセット検索と整理
  - ScreenCapture: エディター内スクリーンショット
  - DependencyChecker: パッケージ依存関係の検証
- Observable型のためのカスタムプロパティドロワー
- コード生成ヘルパー`ScriptBuilder`

#### サンプル
- **Template**: 包括的なサンプルプロジェクト
  - Sample_MVP: MVPパターンのデモ
  - Sample_Audio: オーディオシステムのショーケース
  - Sample_Audio3D: 3D空間オーディオの例
  - Sample_WebRequest: HTTPリクエストの例
  - Sample_Addressables: アセット読み込みのデモ
  - Sample_AddressablesAdditive: 追加シーン読み込み
  - Sample_Localization: 多言語サポート
  - LoadingScreenの実装
  - アニメーション付きスプラッシュ画面

#### アセット
- 基本色マテリアル(Black、White、Red、Green、Blue、Magenta)
- サンプルフォント(SDFを含むNotoSans、NotoSansJP、NotoSansKR)
- サンプルBGMトラック(3曲)
- サンプルSFXサウンド(3つのエフェクト)
- UIテクスチャアセット(影付きの円、1pxの正方形)
- サンプル用のシーンサムネイル

### 🔧 変更

#### アーキテクチャ
- パッケージ名: `com.github.doqltl179.mu3library.base`
- Unity バージョン要件: 6000.0+ (Unity 6)
- ネームスペース構造の変更: すべてのコードが`Mu3Library.*`下に
- アセンブリの分離: RuntimeとEditorアセンブリ

#### MVPシステム
- `Presenter`ライフサイクルの完全な再設計
- `View`がアニメーション統合をサポート
- Model-View-Presenterバインディングの改善
- `MVPCanvasSettings`にキャンバス管理を集中化
- ビューのインスタンス化がResourcesとCameraベースの読み込みをサポート

#### オーディオシステム
- `BgmController`と`SfxController`に分離
- きめ細かい制御のための`AudioSourceSettings`を追加
- 3Dオーディオ位置指定のサポート
- `IAudioVolumeSettings`を通じたボリューム変更イベント

#### シーン管理
- 複数の実装を持つインターフェースベースの設計
- ロード操作のための進行状況イベント
- 重複シーン読み込みポリシー
- より良い非同期操作サポート

#### Observableパターン
- 複数のプリミティブ型をサポートするように拡張
- コレクション型の追加(List、Dictionary)
- エディター統合のためのカスタムプロパティドロワー
- 値変更コールバック

#### 拡張機能
- `Overwrite`を`CopyTo`に名前変更
- コンポーネントタイプ別に整理
- レイヤー管理ヘルパーの追加
- カメラプロパティのコピー

### 🐛 修正

#### 重要な修正
- **DIコンテナのライフサイクルバグ**: サービスライフタイム管理の問題を修正
- 複数のインターフェース実装が正しく単一のインスタンスを共有するように
- コレクションの不変性: 適切な場所でコレクションを`readonly`に変更
- SceneLoaderイベントタイミング: `OnSceneLoadEnd`コールバックタイミングを修正
- コードベース全体でのnull参照処理

#### 安定性の向上
- AnimationView例外処理の強化
- LocalizationManager初期化の堅牢性
- シーン読み込み状態管理
- MVPビューライフサイクルのエッジケース

### 🗑️ 削除

#### 完全なシステムの削除
- InputSystemヘルパークラスと生成されたコード
- MarchingCubesコンピュートシェーダーシステム
- CommandBufferポストプロセッシングエフェクト
- カメラコントローラーコンポーネント
- カスタムUIコンポーネント(DatePicker、IntSlider)
- 古いサンプルシーン(6つのサンプルを削除)
- シェーダーコレクション(Toon、Blur、EdgeDetect、GrayScaleなど)

#### コードのクリーンアップ
- 未使用のユーティリティ関数の削除
- 非推奨のMVP実装の削除
- 古いプールシステムの削除(GameObjectPoolで置き換え)
- 古いシングルトン実装の削除
- レガシーObservable実装の削除

### 📦 依存関係

#### 追加
- ✅ **com.cysharp.unitask**: 非同期操作のためのUniTask
- ✅ **com.coplaydev.unity-mcp**: Unity MCP統合
- ✅ **com.unity.localization** (1.5.9): ローカライゼーションサポート
- ✅ **com.unity.addressables** (パッケージマネージャーを通じた暗黙的な依存関係)

#### 更新
- Unity 6000.0+ (Unity 6) が必要
- .NET Standard 2.1

#### 削除
- ❌ 古いUnity-MCPパッケージ(IvanMurzak)

### 📚 ドキュメント

#### 追加
- 多言語READMEファイル(英語、日本語、韓国語)
- MITライセンス
- 包括的なインラインドキュメント(XMLコメント)
- 開発支援のためのGitHub Copilotエージェントファイル
- Unity固有の指示ファイル

#### 改善
- 詳細な機能説明を含むREADME
- インストール手順(Git URLとローカルディスクメソッド)
- すべての主要機能のコード例
- サンプルシーンのドキュメント

### 🔄 マイグレーションガイド

#### v0.0.20ユーザー向けガイド

**⚠️ これは主要な破壊的変更リリースです。完全なプロジェクト更新を推奨します。**

##### ステップ1: クリーンインストール
1. プロジェクトから古いパッケージを削除
2. `Library/`内のキャッシュファイルをすべて削除
3. 新しいGit URLを使用してv0.1.11をインストール:
   ```
   https://github.com/doqltl179/Mu3Library_ForUnity.git?path=Mu3Library_Base
   ```

##### ステップ2: ネームスペースの更新
```csharp
// 旧 (0.0.20)
using Mu3LibraryAssets;

// 新 (0.1.11)
using Mu3Library;
using Mu3Library.DI;
using Mu3Library.MVP;
```

##### ステップ3: DIアーキテクチャへの移行
新しいバージョンは依存性注入を使用します。初期化コードを更新してください:

```csharp
// 旧: 手動初期化
public class GameManager : MonoBehaviour
{
    private AudioManager audioManager;
    
    void Start()
    {
        audioManager = FindObjectOfType<AudioManager>();
    }
}

// 新: DIベースのアプローチ
public class AudioCore : CoreBase
{
    protected override void ConfigureContainer(ContainerScope scope)
    {
        scope.Register<IAudioManager, AudioManager>(ServiceLifetime.Singleton);
    }
}

public class GameManager : CoreBase
{
    [Inject] private IAudioManager _audioManager;
    
    protected override void Start()
    {
        base.Start(); // 注入のために必須
        // _audioManagerを使用
    }
}
```

##### ステップ4: MVPコードの更新
古いMVPパターンを使用していた場合:

```csharp
// 旧 Presenter
public class OldPresenter : Presenter<MyView, MyModel>
{
    // 旧構造
}

// 新 Presenter
public class NewPresenter : Presenter<MyView, MyModel, MyArgs>
{
    // Argumentsクラスの定義が必須
}

public class MyArgs : Arguments { }
```

##### ステップ5: 削除された機能の置き換え
- **InputSystem**: UnityのInput Systemを直接使用
- **カメラコントローラー**: カスタム実装またはサードパーティのソリューションを使用
- **ポストエフェクト**: UnityのPost Processing StackまたはURP/HDRPボリュームシステムを使用
- **カスタムUI**: UnityのUI Toolkitを使用するか、カスタムコンポーネントを作成

##### ステップ6: リソース読み込みの更新
```csharp
// 旧: 静的呼び出し
var asset = ResourceLoader.Load<Sprite>("path");

// 新: DIベース
public class MyCore : CoreBase
{
    [Inject] private IResourceLoader _resourceLoader;
    
    void LoadAsset()
    {
        _resourceLoader.Load<Sprite>("path", (sprite) => {
            // spriteを使用
        });
    }
}
```

##### ステップ7: 徹底的なテスト
- すべてのDI注入が機能していることを確認
- MVPビューが正しく読み込まれることを確認
- オーディオ再生をテスト
- シーン遷移を検証
- 使用されている場合はAddressables読み込みを確認

### 🎉 謝辞

オープンソースコミュニティに感謝します:
- CysharpによるUniTask(async/awaitサポート)
- CoplayDevによるUnity MCP(Model Context Protocol)
- 様々なCreative Commonsソースからのサンプルオーディオアセット

---

## [base/0.0.20] - 以前のリリース

### 追加
- ObservablePropertyの実装

以前のバージョンについては、コミット履歴を参照してください。

[urp/0.1.2]: https://github.com/doqltl179/Mu3Library_ForUnity/releases/tag/urp%2Fv0.1.2
[base/0.10.0]: https://github.com/doqltl179/Mu3Library_ForUnity/compare/v0.6.0...base%2Fv0.10.0
[base/0.2.3]: https://github.com/doqltl179/Mu3Library_ForUnity/compare/v0.2.0...v0.2.3
[base/0.2.0]: https://github.com/doqltl179/Mu3Library_ForUnity/compare/v0.1.11...v0.2.0
[base/0.1.11]: https://github.com/doqltl179/Mu3Library_ForUnity/compare/v0.0.20...v0.1.11
[base/0.0.20]: https://github.com/doqltl179/Mu3Library_ForUnity/releases/tag/v0.0.20
