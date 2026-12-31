# Changelog

## [Unreleased]

- ドキュメントを日本語正本へ統一した: `docs/dependencies.md` は日本語版を正本ファイル名、英語版を `.en.md` とし、言語切替・参照リンクを更新した（旧 `.ja.md` は廃止）

### Changed

- 📌 READMEを日本語正本に統一した（日本語を `README.md`、英語を `README.en.md` とし、相互リンクと参照を更新）。

- Pin dependencies with `package-lock.json`, switch CI/Windows exe
  workflows to `npm ci`, add Dependabot (weekly, minor/patch grouped;
  npm, Android npm/Gradle, NuGet, GitHub Actions) and CI dependency
  audit guarded by lockfile-size checks, plus dependency
  update/rollback docs.

## 0.1.0

- Initial release.
