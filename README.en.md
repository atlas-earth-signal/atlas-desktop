# ATLAS Desktop

[日本語](README.md) | [English](README.en.md)

[![CI](https://github.com/atlas-earth-signal/atlas-desktop/actions/workflows/ci.yml/badge.svg)](https://github.com/atlas-earth-signal/atlas-desktop/actions/workflows/ci.yml)

Desktop and mobile builds of ATLAS. Builds a standalone Windows
executable (tray-resident, with installer) and an Android app
(Capacitor).

The bundled web console static files are taken at build time from a
specified artifact (the `console-dist/` directory, or the
`ATLAS_CONSOLE_DIST` environment variable).

## Setup

Dependencies are fetched from GitHub Packages. Before `npm ci`, set a
token with the `read:packages` permission in the `NODE_AUTH_TOKEN`
environment variable (registry settings are in `.npmrc`).

## Windows

```sh
npm ci
npm run build:exe
```

The executable and installer are output to `dist-exe/`.

## Android

```sh
npm ci
npm run sync:android
npm run build:apk
```

The API endpoint is entered on first launch. See `docs/android-app.md`
and `docs/windows-exe.md` for details (in Japanese).

Node.js 22 or later is required.

Dependency updates and rollback: see [docs/dependencies.md](docs/dependencies.en.md).

## License

MIT License (see `LICENSE`).
