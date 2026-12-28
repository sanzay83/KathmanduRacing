#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
: "${ANDROID_HOME:?Set ANDROID_HOME to the Android SDK}"
: "${KEYSTORE:?Set KEYSTORE to the signing keystore path}"
build_tools="$ANDROID_HOME/build-tools/35.0.0"
platform="$ANDROID_HOME/platforms/android-35/android.jar"
mkdir -p out/classes out/dex
javac --release 8 -classpath "$platform" -d out/classes src/RaceActivity.java
"$build_tools/d8" --min-api 24 --lib "$platform" --output out/dex out/classes/com/kathmanduracing/pilot/offline/*.class
"$build_tools/aapt" package -f -M AndroidManifest.xml -S res -I "$platform" -A assets -F out/base.apk
(cd out/dex && zip -q -j ../base.apk classes.dex)
"$build_tools/zipalign" -f 4 out/base.apk out/aligned.apk
"$build_tools/apksigner" sign --ks "$KEYSTORE" --out out/KathmanduRacing.apk out/aligned.apk
"$build_tools/apksigner" verify --verbose out/KathmanduRacing.apk
