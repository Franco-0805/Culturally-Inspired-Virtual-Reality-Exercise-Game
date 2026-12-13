# Quest 3S development build

The main project keeps its editor settings. Use a separate, clean checkout of this revision for Android. Install Unity 2022.3.62f3 with Android Build Support, the Android SDK and NDK, and OpenJDK.

Run these commands from the checkout root before opening Unity. The patch selects ARM64, IL2CPP, the Quest OpenXR features, and the application ID `com.yuechen.vrgame`. The build script uses the enabled scenes from the Unity build settings.

```sh
git lfs pull
git apply --check Tools/Quest3S/settings.patch
git apply Tools/Quest3S/settings.patch
cp Tools/Quest3S/Quest3STestBuild.cs Tools/Quest3S/Quest3STestBuild.cs.meta Assets/Editor/
mkdir -p Builds
export CULTURAL_PARK_QUEST_APK="$PWD/Builds/CulturalPark-Quest3S.apk"
"/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod Quest3STestBuild.Run -logFile "$PWD/Builds/Quest3S.log"
```

Check `Builds/Quest3S.log` for a successful build. Signing credentials are local to the build machine. An in-place update requires the same signing certificate as the installed app.
