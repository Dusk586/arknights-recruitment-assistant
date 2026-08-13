# 第三者ソフトウェアに関する通知

公開求人アシスタントは、以下の第三者ソフトウェアやプラットフォームを利用して
開発・配布されています。各ソフトウェアには、それぞれのライセンスが適用されます。

## 利用者向け配布物に含まれるもの

### .NETおよびWPF

- 提供者：Microsoftおよび.NET Foundation
- .NETライセンス情報：https://github.com/dotnet/core/blob/main/license-information.md
- .NET Runtime：https://github.com/dotnet/runtime
- WPF：https://github.com/dotnet/wpf

本アプリはWindows向けの自己完結型.NETアプリとして配布されるため、配布物には
.NET RuntimeおよびWPFのバイナリが含まれます。これらにはMicrosoftが定める
ライセンスおよび第三者通知が適用されます。

### Vortice.Windows

- 提供者：Amer Koleciおよびコントリビューター
- ライセンス：MIT License
- ソースコード：https://github.com/amerkoleci/Vortice.Windows

Windows Graphics Captureで取得したDirect3D画像を処理するため、Vortice.Direct3D11と
Vortice.DXGIを利用しています。

## 開発・テスト時に利用するもの

以下は自動テストなどで利用しており、通常の利用者向け配布物には含まれません。

- xUnit.net（Apache License 2.0）：https://github.com/xunit/xunit
- Coverlet（MIT License）：https://github.com/coverlet-coverage/coverlet
- Microsoft.NET.Test.Sdk：https://www.nuget.org/packages/Microsoft.NET.Test.Sdk

## インストーラーの作成に利用するもの

- Inno Setup：https://jrsoftware.org/isinfo.php

Inno Setupはインストーラーの作成時に使用します。コンパイラー本体は本アプリの
配布物には含まれません。
