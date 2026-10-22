#!/bin/bash
set -euo pipefail
APP="$1"
test -d "$APP"
# Normalize metadata before sealing nested bundles. Sideloadly replaces these
# ad-hoc signatures with the user's provisioning identity during installation.
find "$APP" -name Info.plist -type f -exec plutil -convert xml1 {} \;
# Keep the version authored by Unity; the artifact name is read from this same plist.
/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$APP/Info.plist"
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion ${GITHUB_RUN_NUMBER:-1}" "$APP/Info.plist"
xattr -cr "$APP"
while IFS= read -r -d '' LIB; do
  codesign --force --sign - --timestamp=none "$LIB"
  codesign --verify --strict --verbose=2 "$LIB"
done < <(find "$APP" -type f -name '*.dylib' -print0)
while IFS= read -r -d '' BUNDLE; do
  EXE=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$BUNDLE/Info.plist")
  chmod +x "$BUNDLE/$EXE"
  codesign --force --sign - --timestamp=none "$BUNDLE"
  codesign --verify --strict --verbose=2 "$BUNDLE"
done < <(find "$APP" -depth -type d \( -name '*.framework' -o -name '*.appex' \) -print0)
codesign --force --sign - --timestamp=none "$APP"
codesign --verify --deep --strict --verbose=2 "$APP"
