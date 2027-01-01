# Kathmandu Racing

[Download the signed Android pilot APK](https://github.com/sanzay83/KathmanduRacing/raw/refs/heads/main/downloads/KathmanduRacing-0.8.apk) · [Android source](android-pilot/)

The repository root contains the Unity 0.7 project. The offline Android 0.8 pilot uses the same geography with a WebView chase renderer. The signed APK is the original WebView pilot, not a Unity-built APK. Its SHA-256 is `e56782965fa69ac8daf1e097e3bf84adb6a445b1060c82c01793ea0850d51b8d`. Physical Android and Unity editor testing are still pending.

Geodata and elevation notices are in [Data/NOTICE.txt](Data/NOTICE.txt); source map XML and elevation crop are included. See the included [Copernicus DEM licence](Data/COPDEM-30-license.pdf). © OpenStreetMap contributors (ODbL 1.0); derived terrain produced using Copernicus WorldDEM-30, subject to the included licence.

## Valley GT and open world

Choose **Open world** for untimed driving across the 16 bundled terrain tiles. The Yatra beta 43 Valley GT is the player car in both modes. Tap the north-up map to expand it. Cream roads show mapped streets, dark areas are outside coverage. At the edge the car returns to a saved road position.

Use W or ↑ to accelerate, S or ↓ to reverse, A/D or ←/→ to steer, Space to brake, M to expand the map, R to recover and Esc for the menu. Touch controls are available in landscape. The race uses automatic acceleration. The separate Android 0.8 download predates these Unity features.

The model importer reads the player SUV from Yatra's models26.js. Run `python Tools/import_valley_gt.py /path/to/models26.js` to regenerate the packed geometry. After changing the street network, regenerate the minimap with `python Tools/roam_map.py` using Pillow.

## Drive the pilot

1. Extract the ZIP and add the **KathmanduRacing** folder to Unity Hub. Choose the folder containing Assets, Packages and ProjectSettings.
2. Open it with Unity **2022.3.62f1**. Allow the first package restore to finish. The project uses URP 14.0.12. The editor setup creates the mobile pipeline asset and renderer, applies the Android settings and registers the included race scene.
3. Open **Assets/Scenes/NagPokhari.unity** and press **Play**, then **Start race**. No map download, prefab assignment or Python setup is required for the included course.

Drive the 451 m Nag Pokhari Sadak time trial through the gold markers. Throttle is automatic. Use A/D or the left/right arrow keys for steering. Space or down arrow brakes. R or Recover returns the car to the last checkpoint with a two-second penalty. Separate touch targets support steering and braking together. The finish screen saves your personal best locally and offers another race.

## Build for Android

In Unity Hub, install **Android Build Support**, **Android SDK & NDK Tools** and **OpenJDK** for the same editor. An activated Unity Editor is required. Open **File → Build Settings**, select Android and switch platform. Choose **Kathmandu Racing → Build Android APK**. The build writes **Builds/Android/KathmanduRacing.apk**. Settings target ARM64, Android API 24 or newer, IL2CPP and landscape. Default Unity debug signing is suitable for local installation. Store distribution requires your release signing configuration.

For a command-line build, substitute your installed Unity executable and the extracted project folder:
    
    Unity -batchmode -quit -projectPath "/path/to/KathmanduRacing" -buildTarget Android -executeMethod KathmanduBuild.Android -logFile "/absolute/path/android-build.log"

## Verify in Unity

Open **Window → General → Test Runner → PlayMode → Run All**. The included test loads the real scene, checks for road and terrain meshes, checks wheel contact, then applies torque and checks forward movement. The command-line equivalent is:

    Unity -batchmode -projectPath "/path/to/KathmanduRacing" -runTests -testPlatform PlayMode -testResults "/absolute/path/pilot-results.xml" -logFile "/absolute/path/playmode.log"

The first import requires internet access for Unity packages. The bundled course runs offline after import. Use **Kathmandu Racing → Configure project** to restore the pilot build configuration. Further map import and export instructions are in MAP-PIPELINE.md.

## Coverage and assumptions

The Unity pilot uses the v0.6 Kathmandu map and terrain tiles. Its Valley GT is a prototype with WheelCollider suspension, an arcade torque curve and a chase camera. Measured road widths are used where provided. The preview fallback is four metres. The Unity race uses procedural shopfronts and 6.5–13.5 m preview heights for buildings with missing heights. The surface model includes structures and vegetation, so local grades can differ from pavement surveys. Rendering and performance on Android need device testing. Credits appear in the game menu and in Data/NOTICE.txt. The earlier browser trial remains available as KathmanduRacing-Trial.html.

## Procedural street

Open NagPokhari and press Play. Frontages are generated from mapped footprints, with stable variation per OSM ID. A road-facing wall on eligible buildings within 26 m of a road gets shop details. These designs and shop uses are estimates. Each occupied 64 m block shares one visual mesh and material. Collision uses only the building shells.

To regenerate the Unity catalogue, download the additional XML extract listed in Data/NOTICE.txt and run `python Tools/plan_shops.py north.osm` with the map pipeline dependencies. The packaged offline Android pilot has a separate renderer.

## Yatra house collection

The Unity Nag Pokhari scene streams 11 house designs from Yatra 4.13.0 beta 43. The mobile meshes and facade atlas come from the three Kathmandu Houses and Nepal Homes collections. Sites.json selects 421 mapped lots where a road-facing model fits. The other 272 footprints use procedural geometry. Model identity and appearance are visual approximations.

The models share a material, texture and four mesh detail levels. To regenerate the resources from the Yatra source, run `python Tools/import_homes.py /path/to/beta5/assets` followed by `python Tools/place_homes.py`. Rerun the placement step after regenerating Frontages.json. Run `python -m unittest discover -s Tools` to verify the data.
