#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
FRONTEND_DIR="${ROOT_DIR}/asnaf-frontend"

export ANDROID_HOME="${ANDROID_HOME:-/home/mohammad/AndroidSDK}"
export ANDROID_SDK_ROOT="${ANDROID_SDK_ROOT:-/home/mohammad/AndroidSDK}"
export PATH="${ANDROID_HOME}/cmdline-tools/latest/bin:${ANDROID_HOME}/platform-tools:${PATH}"

# Ensure production API URL is baked into the Android build
export VITE_API_BASE_URL="${PROD_API_BASE_URL:-https://asnaf-gateway.ailand.ai}"
export QCLI_API_BASE_URL="${VITE_API_BASE_URL}"

BUILD_MODE="${1:-debug}"

cd "${FRONTEND_DIR}"

echo "=========================================="
echo "==> 1. Running TypeScript Check"
echo "=========================================="
npm run typecheck

echo "=========================================="
echo "==> 2. Building Quasar Capacitor Android (${BUILD_MODE})"
echo "=========================================="
if [[ "${BUILD_MODE}" == "release" ]]; then
  npx quasar build -m capacitor -T android
else
  npx quasar build -m capacitor -T android --debug
fi

OUT_DIR="${FRONTEND_DIR}/dist/capacitor/android"
mkdir -p "${OUT_DIR}"

APK_FOUND="$(find "${FRONTEND_DIR}/dist/capacitor" "${FRONTEND_DIR}/src-capacitor/android/app/build/outputs/apk" -name "*.apk" 2>/dev/null | head -n 1 || true)"
if [[ -n "${APK_FOUND}" && -f "${APK_FOUND}" ]]; then
  cp -f "${APK_FOUND}" "${OUT_DIR}/didebaneasnaf.apk"
  echo "=========================================="
  echo "==> Android APK ready: ${OUT_DIR}/didebaneasnaf.apk"
  ls -lh "${OUT_DIR}/didebaneasnaf.apk"
  echo "=========================================="
else
  echo "WARNING: No .apk file found in build outputs."
  exit 1
fi
