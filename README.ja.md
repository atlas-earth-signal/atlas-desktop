# ATLAS Desktop

[English](README.md) | [日本語](README.ja.md)

[![CI](https://github.com/atlas-earth-signal/atlas-desktop/actions/workflows/ci.yml/badge.svg)](https://github.com/atlas-earth-signal/atlas-desktop/actions/workflows/ci.yml)

ATLASのデスクトップ／モバイル配布物です。Windows単体実行ファイル
（トレイ常駐・インストーラー付き）とAndroidアプリ（Capacitor）を
ビルドします。

同梱するWebコンソールの静的ファイルは、ビルド時に指定する成果物
（`console-dist/` ディレクトリ、または `ATLAS_CONSOLE_DIST` 環境変数）
から取り込みます。

## セットアップ

依存パッケージはGitHub Packagesから取得します。`npm ci` の前に、
`read:packages` 権限を持つトークンを環境変数 `NODE_AUTH_TOKEN` へ
設定してください（`.npmrc` にレジストリ設定があります）。

## Windows

```sh
npm ci
npm run build:exe
```

`dist-exe/` に実行ファイルとインストーラーが出力されます。

## Android

```sh
npm ci
npm run sync:android
npm run build:apk
```

接続先APIは初回起動時に入力します。詳細は `docs/android-app.md` と
`docs/windows-exe.md` を参照してください。

Node.js 22 以上が必要です。ライセンスは MIT です。

依存関係の更新・戻し手順は [docs/dependencies.ja.md](docs/dependencies.ja.md) を参照してください。

