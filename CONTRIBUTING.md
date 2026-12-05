# Contributing

Start with the [project README](README.md), then follow the [Quest setup guide](Quest/README.md#open-the-unity-project) or use the iPhone Unity source ZIP linked on the project home page.

For AI-assisted continuation, use the [AI project handoff](docs/AI-HANDOFF.md) to restore the version context, evidence, and review roles.

## Pick up a change

1. Check [Issues](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/issues) and [pull requests](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/pulls) for related work. Agree on the target build or commit so the team can reproduce the same result.
2. Create a branch for one change. Keep Unity `.meta` files with their assets, respect the Git LFS rules, and preserve the package lock unless the change needs a dependency update. Keep generated Unity folders, APKs, and signing material out of commits.
3. Run the [relevant verification script](Quest/README.md#run-verification) or describe the exact manual steps you used. Record the headset or phone model and build version for device tests. Keep in-Editor checks and device results distinct.
4. Open a pull request with the user-facing change, why it matters, and the results. Link affected [scenario docs](Quest/Docs/README.md) and add attribution and license information for new assets.

Before sharing a new APK or IPA, attach it to its release and update the [published builds table](README.md#published-builds) with the matching source commit or archive. Record the outcome and any pending device or clinical checks in the team’s Obsidian decision log.

## Report a bug

[Open an issue](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/issues/new) and include the information below.

- Build version or commit, hardware, and scene. For Quest, include the selected role and whether you used controllers or hand tracking.
- Steps to reproduce, what you expected, what actually happened, and whether retrying changed the result.
- A screenshot, short clip, or relevant log when available. Remove patient information or private team details from public reports.
