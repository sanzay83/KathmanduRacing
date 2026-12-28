# Kathmandu Racing Android 0.8

The Android launcher opens bundled race assets in a hardware-accelerated WebView. It has no network permission. The game uses the Unity 0.7 pilot geography and car dimensions, with arcade handling from the browser trial. A WebGL chase view and a Canvas overhead view share one time trial. Credits and licence notices are accessible in the game and under assets.

Build with JDK 17+, Android SDK platform 35, Build Tools 35.0.0, zip and your signing keystore. Set ANDROID_HOME and KEYSTORE and run ./build.sh. The installed application can receive in-place updates signed with the same key. The distributed source omits signing credentials.

The packaged index.html contains the course, touch controls and race state. chase.js renders meshes from world.js, with Three.js bundled locally. All game assets needed by the APK are included. build_assets.py can regenerate world.js when run from the original workspace containing the v0.7 Unity source at release/KathmanduRacing.

Verified with the Android SDK signature and package tools and with the extracted APK assets in a mobile-sized Chromium test. Physical device testing is pending.
