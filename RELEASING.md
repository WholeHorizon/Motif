# Motif release process

Alpha **0.12.13.0** uses assembly and manifest version **0.12.13.0**. Never redistribute changed code under a published version.

## Alpha branch policy

Keep 0.12.13 development on stabilization/0.12.13 while the 0.12.12 two-client trial runs. Reserve main for Beta or a separately approved merge. The main-branch review procedure below applies when such a merge is requested. Packaging alone does not publish a candidate.

For a separately approved Alpha branch delivery, stage the verified ZIPs and icon on alpha-feed first. Pin all three download URLs and the icon to the immutable asset revision, recompute the manifest checksum, verify the downloaded bytes and update the root repo.json last. This channel bypasses GitHub Releases download counts. The release-asset instructions below apply when using a tagged prerelease.

## Beta decision

Keep 0.12.13 on Alpha during testing. Attach the [in-game acceptance results](Motif-In-Game-Acceptance.md) to the [release record](docs/maintainers/release-record.md) with the tested source revision and package digest. Review failures, blocked cases and unresolved risks before requesting promotion. An automated pass cannot establish what an observer saw or heard.

After explicit approval, review changes against the current main branch. Agree on the Beta version and distribution channel before packaging. Repeat the Windows checks and archive verification for any newly versioned build. Retain the last verified Alpha revision and matching package for rollback.

## Source and distribution

- Review the clean source tree against a fresh checkout of WholeHorizon/Motif. Preserve the repository history, license, existing files and settings. Bring the reviewed changes in on a branch. Keep development folders, local profiles, test output and old release ZIPs out of Git.
- Leave WholeHorizon/Motif-PreAlpha and its existing subscribers on their current channel. Alpha is opt-in. Use only one Motif feed per installation. Keep the repository private until publication is approved.
- Use short-lived branches from main and pull requests. Avoid commits directly to main. For a quick rollback, revert the code in a reviewed PR, assign a fresh patch version and repeat all checks. Preserve known-good packages and matching source.

## Merge review for a single maintainer

1. Check that the PR targets `main`. Review the diff, including workflow permissions, package inputs and test scope. Record the reviewed head SHA and current base SHA. If either changes, repeat the review on the updated branch.
2. Open Actions for that revision. Require successful `test-changes`, `timing` and `relay` jobs. Stop for missing, skipped, cancelled or failed jobs. Inspect the timing artifact and record the run URL. Green PR checks alone cannot establish release coverage.
3. Record the manual review in the PR, including unrun game checks. Keep unresolved data-loss or restoration issues in draft. Merge through GitHub only after review. Avoid direct pushes, force pushes and deletion of `main`.
4. Where supported, protect only `main`. Require a pull request, the three checks from GitHub Actions and resolved conversations. Block deletion and force pushes. Set required approvals to zero while there is only one maintainer. Until GitHub confirms enforcement, apply these checks manually.

## Before opening Alpha

1. Enable a private reporting channel and test it before inviting public reports. Review [SECURITY.md](SECURITY.md).
2. Open a trial pull request with a deliberately failing timing assertion. Confirm the timing job fails. Restore it and verify all three jobs pass. Trial a missing test change as well. Confirm the jobs run without repository secrets and inspect the published timing results.
3. Verify the merge review procedure above. Confirm whether GitHub enforces it and record any manual steps. Follow the [Alpha contribution standards](CONTRIBUTING.md#alpha-contribution-standards).
4. Complete [in-game acceptance](Motif-In-Game-Acceptance.md), including recovery on private copies with permission and a two-client show. Record anonymous results. An unresolved data-loss issue or failed restore blocks release.

## Candidate checklist

- Assign the agreed version in Motif.cs and Motif.json. For Alpha 0.12.13.0 use 0.12.13.0 in the four-part manifest and assembly. Update the changelog, wiki, stage labels, distribution configuration and release notes together. Regenerate the offline guide with pwsh -File wiki.ps1.
- On a trusted Windows checkout, follow [BUILD.md](BUILD.md). Review warnings and run `pwsh -NoProfile -File ./release-check.ps1` without a tester exception. Stop on failure or missing evidence. Record the measured counts for each suite. The source-only archive is for review and does not authorize distribution.
- Inspect the candidate in a clean folder. Verify assembly and feed versions, matching source, license notices, checksums, install and update. Compare the extracted source with the reviewed commit and rebuild it. Test the public download links before changing any feed.
- After approval, tag the reviewed commit, publish matching source and binaries, then update the feed last. Record the commit, test counts, hashes and known limitations. Keep recovery instructions available for anyone upgrading.

## If an upgrade fails

Pause distribution. Preserve the original backup and the failed state separately. Reproduce on disposable copies and verify recovery before asking testers to retry. Do not assume an older build can read newer data. If needed, restore the last verified feed entry for new installs and ship a reviewed fix under a higher version for existing installs. Recheck the feed and download hashes after publication.

## Stage Alpha 0.12.13.0 on Windows

Use a fresh trusted checkout. Set the assembly and manifest to 0.12.13.0, start the changelog with 0.12.13.0 and set IconUrl to `https://raw.githubusercontent.com/WholeHorizon/Motif/2c8a90790b4b3d03c47838ac95009f2e091f1ff1/icon.png`. Review in-game labels and links. Confirm the preview contains only the intended Alpha URLs.

```powershell
pwsh -NoProfile -File ./package.ps1 -Channel Alpha -Plan
pwsh -NoProfile -File ./package.ps1 -Channel Alpha
```

Plan prints the feed without compiling or writing files. The second command runs the Windows checks and stages files locally in `dist/alpha/0.12.13.0`. It refuses to overwrite an existing staging folder. Inspect any partial output before retrying in a fresh workspace. SourceOnly cannot produce a release. Neither command publishes.

1. Verify SHA256SUMS against the plugin ZIP, source ZIP, icon and feed. Inspect both archives. Compare the embedded source with the standalone ZIP and rebuild from extracted source.
2. After approval, create the v0.12.13.0 release from the reviewed commit in WholeHorizon/Motif. Attach both ZIPs, icon.png, repo.json and SHA256SUMS. Verify anonymous download access and hashes after publication. Check all three feed download links and the icon. Stop if any link requires sign-in.
3. Publish the verified repo.json unchanged at the root of a separate `alpha-feed` branch in WholeHorizon/Motif as the last step. The proposed subscription URL is `https://raw.githubusercontent.com/WholeHorizon/Motif/alpha-feed/repo.json`. Verify the served bytes before announcing it. Retain the previous feed commit for rollback. For a first release, withdraw the feed if necessary and communicate recovery steps.

## Download tracking

For every new Alpha, publish a GitHub pre-release tagged `vX.Y.Z.W` at the reviewed commit. Attach `Motif-X.Y.Z.W.zip` and the matching source separately. Before updating alpha-feed, verify all three DownloadLink fields use the plugin asset under `https://github.com/WholeHorizon/Motif/releases/download/vX.Y.Z.W/`. Verify the anonymous download hash. Raw Git files bypass counting.

Run `node .github/downloads.cjs` from main with Node 22+ after uploading assets. Include DOWNLOADS.md and .github/downloads.svg in the release documentation PR. The README badge shows that snapshot. Check the read-only Motif download report under Actions for updated counts twice daily, on manual runs and on publication when the workflow exists on the tag. Each run also provides both snapshot files. No player telemetry or feed writes are involved.