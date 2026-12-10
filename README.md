# Pack Up!

Pack Up! is a mobile post office game made for CMP5402 Mobile Development. Players pack customer orders, earn coins and upgrade their stations.

## Project details

- Unity: 6000.3.27f2
- Language: C#
- Platform: Android (landscape)
- Release candidate: v1.0-rc1

## How to play

Drag a box onto the worktable, select protection, swipe to apply tape and select the required postage and labels. Complete customer orders before the timer runs out and spend coins on upgrades between days. The game includes automatic saving, pause/resume and optional vibration.

## Setup and build

1. Clone or download this repository.
2. Install Unity 6000.3.27f2 with Android Build Support, SDK & NDK Tools and OpenJDK through Unity Hub.
3. Add the project folder in Unity Hub and open it. Allow Unity to import the packages.
4. Open mainMenu to play in the Editor.
5. Go to File > Build Profiles and switch to Android. Enable mainMenu and gameScene in that order.
6. Disable Build App Bundle and select Build to create an APK.

## Installation

Download the APK from the [GitHub Releases page](https://github.com/chopperpng/Mobile-Game-Development/releases) once published. Open it on an Android device, allow installation from that source if prompted, install and launch Pack Up!.

## Testing and limitations

Tested on a Samsung Galaxy Tab S6 Lite (SM-P620), Android 16. See the mobile testing log for results and fixes.

An unfinished parcel restarts after the app is fully closed. iOS has not been tested. Further device testing, advertising and visual polish are planned.
