# 公開求人アシスタント

アークナイツの公開求人画面をWindows側から取得し、認識したタグと求人結果を表示するデスクトップアプリです。

## 方針

- ゲームプロセスのメモリや通信にはアクセスしない
- ゲームファイルを変更しない
- ゲーム操作を自動化しない
- 画面取得、文字認識、端末内での求人検索、独立したウィンドウ表示だけを行う

## 主な機能

- 対象として指定したアプリが背面にある状態でも公開求人画面を取得
- 公開求人タグを自動で切り出して文字認識
- 星4以上の確定結果を優先表示
- 認識したタグをクリックして検索対象を切り替え
- グローバルホットキーによる画面解析
- 小型オーバーレイによる結果表示
- 文字サイズ、ウィンドウ位置、ホットキーなどの設定保存

## プロジェクト

- `RecruitmentAssistant.App`：WPFによる画面表示と設定管理
- `RecruitmentAssistant.Core`：求人検索と基礎データ
- `RecruitmentAssistant.Capture`：画面取得、ウィンドウ検出、プロセス監視
- `RecruitmentAssistant.Vision`：公開求人画面の判定、切り出し、文字認識
- `RecruitmentAssistant.Tests`：自動テスト
- `RecruitmentAssistant.CaptureProbe`：開発時の実画面取得確認

## 検出対象

対象アプリは`RecruitmentAssistant.App/target-profiles.json`で管理します。現在は
LDPlayerの`dnplayer.exe`と、`LDPlayer-1`などのウィンドウタイトルを検出します。
PC版の公開後は、同ファイルの`arknights-pc`へ正式なプロセス名を追加します。

## ビルド

```powershell
dotnet build RecruitmentAssistant.slnx
dotnet test RecruitmentAssistant.slnx
dotnet run --project RecruitmentAssistant.App
```

## 操作方法

1. LDPlayerでアークナイツの公開求人画面を開きます。
2. 「画面を解析」を押すか、設定したグローバルホットキーを入力します。
3. 認識タグと検索結果を確認します。
4. 不要なタグは、認識タグ欄のボタンを押して検索対象から外せます。

星4以上の確定表示は、募集時間を9時間に設定し、選択したタグが維持された場合を想定しています。
