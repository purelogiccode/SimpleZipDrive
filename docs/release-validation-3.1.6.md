---
title: Release Validation 3.1.6
permalink: /release-validation-3-1-6
parent: Development
nav_order: 20
---

# Release Validation 3.1.6

- **Date:** 2026-12-09
- **Version under test:** 3.1.6
- **Release commit:** `44a0ef2` (tag `release_3.1.6`)
- **Artifacts:** published `release_3.1.6` GitHub assets

## Verification

- **CI** (`ci.yml`, run `48220693742`): Windows build with warnings as errors and the full
  **1,508-test** suite, Ubuntu/macOS builds, and the NuGet vulnerability audit - all green.
- **CodeQL** (`codeql.yml`, run `48220693670`): C# and Actions analysis completed successfully.
- **Scorecard** (`scorecard.yml`, run `48220693692`): analysis completed successfully and the
  Pinned-Dependencies code-scanning alert (#9) was closed; the repository has **0 open
  code-scanning alerts**. The alert was caused by commit `9c5e71b` dropping the exact version
  pins for three packages; all central package versions are exactly pinned again.
- **Release** (`release.yml`, run `48221034534`): the version/tag check passed, Windows built and
  tested again, all four bundle jobs (Windows, Linux x64, Linux arm64, macOS) succeeded, and the
  publish job verified the ten expected bundles, rejected any Flatpak asset, and published the
  GitHub release.
- No manual host smoke-test matrix was run for 3.1.6. The change set is limited to the file-picker
  COM-failure handling, the drive-root mount-folder fix, dependency updates, the package-pin
  restoration and the documentation/release updates above.

## Bundles and SHA256

| Bundle | Bytes | SHA256 |
|---|---:|---|
| `release_3.1.6_win-x64.zip` | 15,114,485 | `2BDE36C62262482874A9E26EDF7369EDDCEAC6EB958ECD5E4FCFFEB993881BD6` |
| `release_3.1.6_win-arm64.zip` | 14,545,104 | `146463FDFC0AED884949569AA116F68AFDDA3D7AEB784FE3B736A6BC9E1FE02F` |
| `release_3.1.6_linux-x64.tar.gz` | 13,601,152 | `71076C630D43FE789651657BE080D56083A9BC0AC99EF1BB2CF3793EA7A270B0` |
| `release_3.1.6_linux-x64.deb` | 47,522,616 | `5BDDE2539A48060C4D313E7FA244DB8652130560A03E426350694AB3108DAE79` |
| `release_3.1.6_linux-x64.AppImage` | 44,640,760 | `ECCDB857ECBAC17AB538E0A71D4EBABE1031A5E3C54DC774F712E6B658073999` |
| `release_3.1.6_linux-arm64.tar.gz` | 13,120,771 | `3F38C3ED6F1C4A3F1BE5F8D92DC9B535D6F7140E7907E8E1253282BABA3BBEA0` |
| `release_3.1.6_linux-arm64.deb` | 45,040,190 | `78C8D508F9B168B86F0D62E0BA67937D50D48B4139CC56024D2BF36F3B3BB918` |
| `release_3.1.6_linux-arm64.AppImage` | 42,101,256 | `C99C9834210EC1205981B83EDD1D6011CC03B21AA1730287CF7734A19A4F1F55` |
| `release_3.1.6_osx-x64.dmg` | 19,200,506 | `3CE31EF490EF30950520BC0C472C92EE0C1DFBE6B3FA2F201A4762F9E05155B1` |
| `release_3.1.6_osx-arm64.dmg` | 19,115,930 | `80CA4D62044C45C4AFDBAF15FF181DC790E14F47A5913AECAE95A8500606183B` |

The hashes are the SHA256 digests recorded by GitHub for the published release assets.

## Flatpak

Flatpak is not a release target and no Flatpak asset is published. The sandbox cannot mount FUSE
without forwarding the mount handshake to the host (`--talk-name=org.freedesktop.Flatpak`, which
permits arbitrary host commands). Linux releases are the `.deb`, `.AppImage` and portable
`.tar.gz`; the release workflow rejects any `*.flatpak` file before publishing.
