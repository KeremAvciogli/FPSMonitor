# Code signing policy

> **Status: nothing is signed yet.** No FPSMonitor release has been code-signed so far; this policy describes how
> signing will work once the project is accepted by SignPath Foundation. Until then Windows SmartScreen may warn
> on first run.
>
> **Durum: henüz hiçbir şey imzalanmadı.** Şu ana kadar hiçbir FPSMonitor sürümü imzalanmadı; bu sayfa, proje
> SignPath Foundation tarafından kabul edildiğinde imzalamanın nasıl yapılacağını anlatır.

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

## Scope

| File | Signature |
|---|---|
| `FPSMonitor.exe` | SignPath Foundation certificate. It is a single-file build, so the bundled .NET runtime and libraries (see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)) are inside it. |
| `FPSMonitor-Setup-<version>.exe` (installer) | SignPath Foundation certificate. |
| `Assets\PresentMon.exe` | Already signed by Intel. Shipped unchanged, not re-signed. |

The PawnIO driver is not part of the package: setup installs it with winget from its own signed package.

## Builds

- Every signed file is built from the source in this repository by GitHub Actions, never on a personal computer.
- A `v*` tag starts [.github/workflows/release.yml](.github/workflows/release.yml). It runs the tests and builds with
  [build.ps1](build.ps1), the same script used for local builds, and uploads the installer and its SHA256 to a
  draft GitHub release.
- The workflow never publishes a release. The draft is installed and checked with `tools\release-check.ps1 -Tag <tag>`
  and then published by hand.
- Product name is `FPSMonitor` in every file; the version comes from `src/FPSMonitor/FPSMonitor.csproj`.

## Approval

Every signing request needs the manual approval of the project owner. Nothing is signed automatically.

## Team roles

- Committers and reviewers: [KeremAvciogli](https://github.com/KeremAvciogli)
- Approvers: [KeremAvciogli](https://github.com/KeremAvciogli) (project owner)

Team members must use multi-factor authentication for GitHub and SignPath.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the
user or the person installing or operating it.

FPSMonitor reads FPS and sensor values on the local computer and sends nothing over the network. The only network
use is installing or updating the PawnIO driver with winget, during setup or when the user clicks the PawnIO button
in the app; if that fails, the app opens https://pawnio.eu in the browser.
