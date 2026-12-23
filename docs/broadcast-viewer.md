# ATLAS 配信画面ビューア（Windows）

ATLASの配信画面だけを表示する単体ソフトです。サーバー本体は含まず、
既に動いているATLASへ接続して `#/broadcast` の画面をウィンドウ全面に
表示します。アドレスバーや管理画面への導線はありません。

> **非公式 — 避難判断には使えません。** ATLAS は非公式の情報集約です。
> 必ず気象庁・自治体などの公式発表を確認してください。

## 起動と初回設定

`ATLAS-Broadcast.exe` をダブルクリックします。初回だけ接続先URLの
入力ダイアログが出るので、配信画面のURLを入力してください。

```text
http://ホスト名:8787/#/broadcast
```

入力したURLは `%LOCALAPPDATA%\ATLAS Broadcast\config.json` に保存され、
次回からはそのまま表示されます。画面指定（`#/broadcast`）を省略して
ホストだけを入力した場合は自動で補います。

`voice`・`sound`・`demo` などのURLパラメータは、接続先URLに含めて
指定できます。

```text
http://ホスト名:8787/#/broadcast?voice=1&sound=1
```

## 操作

| キー | 動作 |
| --- | --- |
| F11 | 全画面の切替 |
| Esc | 全画面の解除 |
| F5 | 再読み込み |
| Ctrl+,（カンマ） | 接続先URLの変更 |
| Ctrl+Q | 終了 |

既定は通常ウィンドウ表示で、OBSのウィンドウキャプチャに使えます。
接続できない間はその旨を表示し、5秒ごとに自動で再接続します。
読み上げ・警報音は、WebView2の自動再生制限を緩和して有効化して
います（配信画面側の設定にも従います）。

## 上書き指定

保存設定より優先される指定方法です。

```powershell
.\ATLAS-Broadcast.exe --url "http://ホスト名:8787/#/broadcast?demo=eew"
$env:ATLAS_BROADCAST_URL = "http://ホスト名:8787/#/broadcast"
.\ATLAS-Broadcast.exe
```

## 動作環境とビルド

Windows 10 / 11（64bit）と Microsoft Edge WebView2 ランタイムが
必要です（通常はOSに同梱されています）。未署名のため、初回起動時に
SmartScreen の警告が出る場合があります（「詳細情報」→「実行」）。

ビルドは GitHub Actions の「Broadcast viewer exe」ワークフロー、または
.NET 8 SDK で次を実行します。

```powershell
dotnet publish platform/windows/broadcast-viewer/AtlasBroadcastViewer.csproj `
  -c Release -r win-x64 --self-contained true -o dist-broadcast
```
