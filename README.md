# 公開求人アシスタント

アークナイツの公開求人画面をWindows側からキャプチャし、タグ候補を小型オーバーレイへ表示するためのデスクトップアプリです。

## 方針

- ゲームプロセスのメモリや通信にはアクセスしない
- ゲームファイルを変更しない
- ゲーム操作を自動化しない
- 画面取得、OCR、ローカル検索、独立ウィンドウ表示だけを行う
- ゲームの終了に合わせて補助ツールも終了する

## プロジェクト

- `RecruitmentAssistant.App`: WPF UI
- `RecruitmentAssistant.Core`: 求人検索とドメインモデル
- `RecruitmentAssistant.Capture`: 画面取得・ウィンドウ検出・プロセス監視
- `RecruitmentAssistant.Vision`: 公開求人画面判定・切り出し・OCR
- `RecruitmentAssistant.Tests`: 自動テスト
- `RecruitmentAssistant.CaptureProbe`: 開発時の実画面キャプチャ確認

## 検出対象

`RecruitmentAssistant.App/target-profiles.json` で対象を管理します。現在は
LDPlayerの `dnplayer.exe` と、`LDPlayer-1` などのウィンドウタイトルを検出します。
PC版公開後は、同ファイルの `arknights-pc` に正式なプロセス名を追加します。

## ビルド

```powershell
dotnet build RecruitmentAssistant.slnx
dotnet test RecruitmentAssistant.slnx
dotnet run --project RecruitmentAssistant.App
```
