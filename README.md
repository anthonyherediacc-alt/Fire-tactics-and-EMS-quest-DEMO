# Fire Tactics and EMS Quest Demo

A Unity training prototype for a joint Fire and EMS response. The Station 3 exercise follows a gas station crash through fire suppression, rescue, triage, and transport handoff. Play Fire, EMS, or both on Meta Quest 3 or 3S.

## Start here

| If you want to… | Go here |
| --- | --- |
| Play on Quest | [Download the Quest APK](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/quest-v0.17.0/EMS-Quest-Preview-v0.17.0.apk) and follow the [headset setup](Quest/README.md#install-and-play). |
| Work in Unity | [Set up the Quest project](Quest/README.md#open-the-unity-project). The Unity project root is [`Quest/`](Quest/). |
| Understand or change the scenario | Start with the [Station 3 role guide](Quest/Docs/Station-3-dual-role.md), then see the [design and reference index](Quest/Docs/README.md). |
| Continue in a new AI chat | Open the [AI project handoff and subagent prompt](docs/AI-HANDOFF.md). |
| Contribute or report a problem | Read the [contribution guide](CONTRIBUTING.md) or [open an issue](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/issues/new). |

## Published builds

| Build | Downloads and source |
| --- | --- |
| **Quest Preview v0.17.0** | [Release notes](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/tag/quest-v0.17.0) · [APK](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/quest-v0.17.0/EMS-Quest-Preview-v0.17.0.apk) · [Unity source at the release commit](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/tree/725b3263182396aa090f8412123ab7e02f8288ad/Quest) |
| **iPhone AR Preview v0.6.3 (build 8)** | [Release notes](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/tag/ems-ar-preview-0.6.3-inputs-20261103) · [IPA](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/ems-ar-preview-0.6.3-inputs-20261103/EMS-AR-Preview-v0.6.3-build8.1-f142654.ipa) · [Matching Unity source ZIP](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/ems-ar-preview-0.6.3-inputs-20261103/EMS-AR-Preview-Unity-source.zip) · [Xcode export ZIP](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/ems-ar-preview-0.6.3-inputs-20261103/EMS-AR-Preview-iOS-Xcode.zip) |

[Browse all releases](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases). The iPhone preview is a separate project. Open the matching Unity source ZIP for iOS changes. The IPA requires device provisioning and signing.

Ask the project maintainer for a team copy of the **standalone Station 3 Response** build or the **Obsidian research vault**. The published Quest Preview APK above is the original training app with the Station 3 exercise inside it.

## Source map

| Path | Contents |
| --- | --- |
| [`Quest/Assets/EMS/Scripts/`](Quest/Assets/EMS/Scripts/) | Scenario state, player interactions, and patient presentation |
| [`Quest/Assets/EMS/Resources/`](Quest/Assets/EMS/Resources/) | Scenario data and runtime assets |
| [`Quest/Tools/`](Quest/Tools/) | Blender authoring files, local tooling, and Unity verification scripts |
| [`Quest/Docs/`](Quest/Docs/) | Scenario guides, release history, and design references |
| [`Quest/Assets/StreamingAssets/`](Quest/Assets/StreamingAssets/) | Asset credits, source notes, and third-party notices |

The scenarios use simulated findings and outcomes. Unity Editor test results and headset observations are tracked separately. Clinical validation is pending.
