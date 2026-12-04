#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

SERVER_HOST="${SERVER_HOST:-45.92.93.96}"
SERVER_USER="${SERVER_USER:-root}"
SERVER_PORT="${SERVER_PORT:-22}"
TARGET_DIR="${TARGET_DIR:-/opt/web-apps/Asnaf/spa}"

cd "$REPO_ROOT"

if [ ! -d "node_modules" ]; then
  echo "==> Installing frontend dependencies..."
  npm install
fi

if [ -f "src-capacitor/package.json" ] && [ ! -d "src-capacitor/node_modules" ]; then
  echo "==> Installing src-capacitor dependencies..."
  (cd src-capacitor && npm install)
fi

echo "==> Running typecheck..."
npm run typecheck

echo "==> Building Quasar SPA..."
npm run build

if [ ! -d "dist/spa" ] || [ ! -f "dist/spa/index.html" ]; then
  echo "Build verification failed: dist/spa/index.html not found!"
  exit 1
fi

SSH_CONTROL_PATH="/tmp/asnaf-fe-ssh-$$"
SSH_OPTS="-p ${SERVER_PORT} -o StrictHostKeyChecking=no -o ConnectTimeout=30 -o ControlMaster=auto -o ControlPersist=120 -o ControlPath=${SSH_CONTROL_PATH}"
if [ -n "${SSHPASS:-}" ] && command -v sshpass >/dev/null 2>&1; then
  SSH_CMD=(sshpass -e ssh $SSH_OPTS "${SERVER_USER}@${SERVER_HOST}")
  RSYNC_SSH="sshpass -e ssh ${SSH_OPTS}"
else
  SSH_CMD=(ssh $SSH_OPTS "${SERVER_USER}@${SERVER_HOST}")
  RSYNC_SSH="ssh ${SSH_OPTS}"
fi

cleanup() {
  ssh -O exit -o ControlPath="${SSH_CONTROL_PATH}" "${SERVER_USER}@${SERVER_HOST}" >/dev/null 2>&1 || true
}
trap cleanup EXIT

TIMESTAMP="$(date +%Y%m%d_%H%M%S)"
echo "==> Backing up current SPA on ${SERVER_HOST}..."
"${SSH_CMD[@]}" "mkdir -p '${TARGET_DIR}' && cp -a '${TARGET_DIR}' '/opt/web-apps/Asnaf/spa_backup_${TIMESTAMP}'"

echo "==> Syncing dist/spa to ${SERVER_HOST}:${TARGET_DIR}..."
rsync -az --delete \
  -e "$RSYNC_SSH" \
  dist/spa/ "${SERVER_USER}@${SERVER_HOST}:${TARGET_DIR}/"

echo "==> Restarting Nginx and verifying all services..."
"${SSH_CMD[@]}" "
  nginx -t && systemctl restart nginx
  for u in asnaf-appmanagement.service asnaf-microservice.service asnaf-auth.service asnaf-gateway.service; do
    if ! systemctl is-active --quiet \"\$u\"; then
      echo \"Starting \$u...\"
      systemctl start \"\$u\"
    fi
  done
  sleep 2
  for u in nginx asnaf-appmanagement.service asnaf-microservice.service asnaf-auth.service asnaf-gateway.service; do
    printf '%s: %s\n' \"\$u\" \"\$(systemctl is-active \"\$u\")\"
    systemctl is-active --quiet \"\$u\"
  done
"

echo "==> Verifying website availability..."
HTTP_CODE="$(curl -sk -o /dev/null -w '%{http_code}' --max-time 15 https://asnaf.ailand.ai/version.json || echo '000')"
echo "https://asnaf.ailand.ai/version.json -> HTTP ${HTTP_CODE}"
if [ "${HTTP_CODE}" != "200" ]; then
  echo "Website health check failed (HTTP ${HTTP_CODE})!"
  exit 1
fi

if [ "${BUILD_ANDROID:-1}" = "1" ] && [ -d "src-capacitor/android" ]; then
  export ANDROID_SDK_ROOT="${ANDROID_SDK_ROOT:-/home/mohammad/Android/Sdk}"
  export ANDROID_HOME="${ANDROID_HOME:-${ANDROID_SDK_ROOT}}"
  if [ -d "${ANDROID_HOME}" ]; then
    echo "==> Building Android Release APK..."
    npx quasar build -m capacitor -T android
    RAW_APK="$(find dist/capacitor/android/apk/release src-capacitor/android/app/build/outputs/apk/release -name '*.apk' 2>/dev/null | head -n 1 || true)"
    if [ -n "${RAW_APK}" ] && [ -f "${RAW_APK}" ]; then
      RELEASE_APK_DIR="${REPO_ROOT}/dist/capacitor/android/apk/release"
      mkdir -p "${RELEASE_APK_DIR}"
      FINAL_APK="${RELEASE_APK_DIR}/didebaneasnaf.apk"
      if [ "$(readlink -f "${RAW_APK}")" != "$(readlink -f "${FINAL_APK}")" ]; then
        cp -f "${RAW_APK}" "${FINAL_APK}"
      fi
      echo "==> Android Release APK generated: ${FINAL_APK}"
    else
      echo "Warning: Android release build finished but no .apk file was found."
    fi
  else
    echo "==> Skipping Android APK build (Android SDK not found at ${ANDROID_HOME})."
  fi
fi

echo "==> Frontend deploy completed."
