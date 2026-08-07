# 公開求人アシスタント

アークナイツの公開求人画面をWindows側から取得し、認識したタグと求人結果を表示するデスクトップアプリです。

本ツールは非公式のファンメイドツールであり、HypergryphおよびYostarとは関係ありません。

## ダウンロード

現在のバージョン：v0.9.1

- [インストーラー版](https://github.com/Dusk586/arknights-recruitment-assistant/releases/latest/download/RecruitmentAssistant-Setup-win-x64.exe)
- [ZIP版](https://github.com/Dusk586/arknights-recruitment-assistant/releases/latest/download/RecruitmentAssistant-win-x64.zip)

## 最終更新

公開求人データの最終更新日：2026年7月16日

追加オペレーター：

- ★6 カーネリアン
- ★5 キララ
- ★4 インディゴ

[これまでのオペレーター更新履歴を見る](OPERATOR_UPDATE_HISTORY.md)

## 主な機能

- 背面にある対象アプリから公開求人画面を取得し、タグを自動認識
- 星4以上の確定結果を優先して表示
- 一定間隔で画面を確認する自動監視オーバーレイ
- 認識タグの選択切り替えとグローバルホットキーによる解析
- ライト・ダーク・Windows準拠の表示テーマ
- 文字サイズ、ウィンドウ位置、ホットキー、対象アプリなどの設定を保存
- スタートアップ登録と、対象アプリの終了に合わせた自動終了
- 起動時の更新確認と、更新後の主な変更点を表示

## 使い方

### 導入する

次のどちらか一方を使用します。機能は同じです。

- ZIP版：展開後、フォルダ内の `RecruitmentAssistant.App.exe` を起動します。不要になった場合はフォルダごと削除します。
- インストーラー版：Setupを実行し、スタートメニューから起動します。設定画面からアンインストールできます。

### 初回設定

1. 公開求人アシスタントと、解析対象にするアプリを起動します。
2. 公開求人アシスタントの歯車ボタンから設定画面を開きます。
3. 「解析する対象アプリ」から、アークナイツを表示しているウィンドウを選択して保存します。

選択した対象アプリは保存され、次回起動時にも使用されます。

### 画面を解析する

1. 対象アプリで公開求人画面を開きます。
2. 公開求人アシスタントの「解析」を押すか、設定したグローバルホットキーを押します。
3. 認識されたタグと検索結果を確認します。
4. 不要なタグは、認識タグ欄のボタンを押して検索対象から外せます。

### 自動監視を使用する

1. 通常画面の「自動監視」を押します。
2. 公開求人画面で5個のタグが認識されると、星4以上の確定結果をオーバーレイに表示します。
3. オーバーレイはドラッグで移動でき、位置と大きさが保存されます。
4. 終了する場合は、オーバーレイの「自動監視を終了」を押します。

公開求人画面を一定時間認識できない場合は、自動的に通常画面へ戻ります。

### 設定を変更する

歯車ボタンから表示テーマ、文字サイズ、自動監視の表示時間、ホットキー、対象アプリを変更できます。
更新情報の確認、スタートアップへの登録・解除、配置先を開く操作も設定画面から行えます。

変更後に設定画面を閉じると、保存するか確認します。

## 注意点

- 現在はWindows専用です。WPFおよびWindows固有の機能を使用しているため、macOS・Linuxへの対応予定は未定です。
- 星4以上の確定表示は、募集時間を9時間に設定し、選択したタグが維持された場合を想定しています。
- 自動監視は画面を一定間隔で取得するため、通常の手動解析より処理回数が増えます。
- 画面の表示倍率や解像度、演出の重なりによっては、タグを正しく認識できない場合があります。
- ZIP版はZIPの中から直接起動せず、先に展開してください。
- ZIP版とインストーラー版は、同じユーザー設定を引き継ぎます。
- アンインストール後もユーザー設定は残るため、再インストール時に以前の設定を使用できます。
- ゲームプロセスのメモリや通信にはアクセスしません。
- ゲームファイルの変更やゲーム操作の自動化は行いません。
- 画面取得、文字認識、端末内での求人検索、独立したウィンドウ表示だけを行います。

## ライセンス

本プロジェクトで独自に作成したプログラムコードは、[MIT License](LICENSE)で公開しています。

ただし、オペレーターデータ、ゲーム内の名称・用語、およびアークナイツに由来する
素材・意匠はMIT Licenseの対象外です。これらに関する権利は、それぞれの
権利者に帰属します。

利用している第三者ソフトウェアについては、
[第三者ソフトウェアに関する通知](THIRD_PARTY_NOTICES.md)を確認してください。

<details>
<summary>補足情報</summary>

### プロジェクト構成

- `RecruitmentAssistant.App`：WPFによる画面表示と設定管理
- `RecruitmentAssistant.Core`：求人検索と基礎データ
- `RecruitmentAssistant.Capture`：画面取得、ウィンドウ検出、プロセス監視
- `RecruitmentAssistant.Vision`：公開求人画面の判定、切り出し、文字認識
- `RecruitmentAssistant.Tests`：自動テスト
- `RecruitmentAssistant.CaptureProbe`：開発時の実画面取得確認

### ビルドと起動

```powershell
dotnet build RecruitmentAssistant.slnx
dotnet test RecruitmentAssistant.slnx
dotnet run --project RecruitmentAssistant.App
```

### 配布ファイルの作成

Windows x64向けのZIP版、インストーラー版、SHA-256一覧は、
次のスクリプトでまとめて作成します。
事前にInno Setup 6をインストールしてください。

```powershell
.\scripts\Build-Release.ps1
```

生成先：

```text
artifacts\release\RecruitmentAssistant-0.9.1-win-x64.zip
artifacts\release\RecruitmentAssistant-Setup-0.9.1-win-x64.exe
artifacts\release\SHA256SUMS-0.9.1.txt
```

インストール後は、スタートメニューまたは次のPowerShellコマンドから起動できます。

```powershell
& "$env:LOCALAPPDATA\Programs\RecruitmentAssistant\RecruitmentAssistant.App.exe"
```

### 将来追加されるオペレーター

公開求人データの `addDay` は、日本時間16時の解放日時として扱います。
将来の日付で事前登録したオペレーターは、それまでは検索対象に含まれず、
指定日時以降の解析から自動的に検索対象へ加わります。

</details>
