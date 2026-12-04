#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BACKEND_DIR="${ROOT_DIR}/asnaf-backend"
FRONTEND_DIR="${ROOT_DIR}/asnaf-frontend"

SERVER_HOST="${SERVER_HOST:-45.92.93.96}"
SERVER_USER="${SERVER_USER:-root}"
SERVER_PORT="${SERVER_PORT:-22}"
SERVER_PASS="${SERVER_PASS:-kabinet95##}"

BACKEND_REMOTE_DIR="${BACKEND_REMOTE_DIR:-/opt/apps/asnaf}"
FRONTEND_REMOTE_DIR="${FRONTEND_REMOTE_DIR:-/opt/web-apps/Asnaf}"
FRONTEND_SPA_DIR="${FRONTEND_REMOTE_DIR}/spa"

TARGET="${1:-all}"
if [[ "$TARGET" != "all" && "$TARGET" != "backend" && "$TARGET" != "frontend" && "$TARGET" != "android" ]]; then
  echo "Usage: $0 [all|backend|frontend|android]"
  exit 1
fi

SSH_OPTS=(
  -p "${SERVER_PORT}"
  -o StrictHostKeyChecking=no
  -o UserKnownHostsFile=/dev/null
  -o ConnectTimeout=30
  -o ServerAliveInterval=15
  -o ServerAliveCountMax=4
  -o TCPKeepAlive=yes
)

ASKPASS_SCRIPT=""
cleanup() {
  if [[ -n "${ASKPASS_SCRIPT}" && -f "${ASKPASS_SCRIPT}" ]]; then
    rm -f "${ASKPASS_SCRIPT}"
  fi
}
trap cleanup EXIT

if command -v sshpass >/dev/null 2>&1; then
  export SSHPASS="${SERVER_PASS}"
  run_ssh() {
    sshpass -e ssh "${SSH_OPTS[@]}" "${SERVER_USER}@${SERVER_HOST}" "$@"
  }
  RSYNC_RSH="sshpass -e ssh ${SSH_OPTS[*]}"
else
  ASKPASS_SCRIPT="$(mktemp)"
  cat > "${ASKPASS_SCRIPT}" <<EOF
#!/usr/bin/env bash
printf '%s\n' '${SERVER_PASS}'
EOF
  chmod 700 "${ASKPASS_SCRIPT}"
  export SSH_ASKPASS="${ASKPASS_SCRIPT}"
  export SSH_ASKPASS_REQUIRE="force"
  export DISPLAY="${DISPLAY:-:0}"
  run_ssh() {
    setsid -w ssh "${SSH_OPTS[@]}" "${SERVER_USER}@${SERVER_HOST}" "$@"
  }
  RSYNC_RSH="setsid -w ssh ${SSH_OPTS[*]}"
fi

publish_backend() {
  echo "=========================================="
  echo "==> 1. Publishing Backend (.NET 10)"
  echo "=========================================="
  cd "${BACKEND_DIR}"

  local publish_root="${BACKEND_DIR}/publish"
  rm -rf "${publish_root}"
  mkdir -p "${publish_root}"

  local common_args=(
    -c Release
    -r linux-x64
    --self-contained true
    -p:DebugType=None
    -p:DebugSymbols=false
    "-p:SatelliteResourceLanguages=en%3Bfa"
  )

  dotnet publish Cloudland.APM.Microservices.AppManagement/Cloudland.APM.Microservices.AppManagement.csproj "${common_args[@]}" -o "${publish_root}/AppManagement"
  dotnet publish Cloudland.Asnaf.Microservice/Cloudland.Asnaf.Microservice.csproj "${common_args[@]}" -o "${publish_root}/Asnaf"
  dotnet publish Cloudland.APM.Microservices.Authentication/Cloudland.APM.Microservices.Authentication.csproj "${common_args[@]}" -o "${publish_root}/Authentication"
  dotnet publish Cloudland.APM.Microservices.Gateway/Cloudland.APM.Microservices.Gateway.csproj "${common_args[@]}" -o "${publish_root}/Gateway"

  echo "==> Syncing backend artifacts to staging on ${SERVER_HOST} (preserving .env files)..."
  run_ssh "mkdir -p '${BACKEND_REMOTE_DIR}/.deploy-staging'"

  local dirs=(AppManagement Asnaf Authentication Gateway)
  for dir in "${dirs[@]}"; do
    echo "--> Uploading ${dir}..."
    rsync -rlptz --delete --compress-level=6 --timeout=120 \
      --exclude='.env' \
      --exclude='.env.*' \
      -e "${RSYNC_RSH}" \
      "${publish_root}/${dir}/" \
      "${SERVER_USER}@${SERVER_HOST}:${BACKEND_REMOTE_DIR}/.deploy-staging/${dir}/"
  done

  echo "==> Swapping backend binaries & restarting systemd services..."
  run_ssh bash -s -- "${BACKEND_REMOTE_DIR}" <<'EOF'
    set -euo pipefail
    REMOTE_DIR="$1"
    STAGING_DIR="${REMOTE_DIR}/.deploy-staging"
    DIRS=(AppManagement Asnaf Authentication Gateway)
    SERVICES=(
      asnaf-gateway.service
      asnaf-appmanagement.service
      asnaf-auth.service
      asnaf-microservice.service
    )

    systemctl stop "${SERVICES[@]}" || true

    for dir in "${DIRS[@]}"; do
      mkdir -p "${REMOTE_DIR}/${dir}"
      rsync -a --delete \
        --exclude='.env' \
        --exclude='.env.*' \
        --exclude='DataProtectionKeys' \
        --exclude='DataProtectionKeys/**' \
        --exclude='Logs' \
        --exclude='Logs/**' \
        --exclude='logs' \
        --exclude='logs/**' \
        --exclude='*.log' \
        "${STAGING_DIR}/${dir}/" "${REMOTE_DIR}/${dir}/"
    done

    chmod +x \
      "${REMOTE_DIR}/AppManagement/Cloudland.APM.Microservices.AppManagement" \
      "${REMOTE_DIR}/Asnaf/Cloudland.Asnaf.Microservice" \
      "${REMOTE_DIR}/Authentication/Cloudland.APM.Microservices.Authentication" \
      "${REMOTE_DIR}/Gateway/Cloudland.APM.Microservices.Gateway"

    rm -rf "${STAGING_DIR}"

    systemctl start asnaf-auth.service asnaf-appmanagement.service asnaf-microservice.service
    systemctl start asnaf-gateway.service

    for attempt in 1 2 3 4 5; do
      sleep 2
      all_active=1
      for svc in "${SERVICES[@]}"; do
        status=$(systemctl is-active "$svc" || true)
        if [ "$status" != "active" ]; then
          all_active=0
        fi
      done
      if [ "$all_active" -eq 1 ]; then
        break
      fi
    done

    for svc in "${SERVICES[@]}"; do
      status=$(systemctl is-active "$svc" || true)
      echo "$svc: $status"
      if [ "$status" != "active" ]; then
        journalctl -u "$svc" -n 40 --no-pager
        exit 1
      fi
    done
EOF
  echo "==> Backend publish & deploy complete."
}

publish_frontend() {
  echo "=========================================="
  echo "==> 2. Publishing Frontend (Quasar SPA)"
  echo "=========================================="
  cd "${FRONTEND_DIR}"

  # Ensure production API URL is baked into the SPA build (do not let local .env localhost leak)
  export VITE_API_BASE_URL="${PROD_API_BASE_URL:-https://asnaf-gateway.ailand.ai}"
  export QCLI_API_BASE_URL="${VITE_API_BASE_URL}"

  npm run typecheck
  npm run build

  if [[ ! -d "${FRONTEND_DIR}/dist/spa" || ! -f "${FRONTEND_DIR}/dist/spa/index.html" ]]; then
    echo "ERROR: dist/spa or dist/spa/index.html not found!"
    exit 1
  fi

  echo "==> Backing up current SPA on server (keeping last 5)..."
  run_ssh bash -s -- "${FRONTEND_SPA_DIR}" <<'EOF'
    set -euo pipefail
    SPA_DIR="$1"
    mkdir -p "${SPA_DIR}"
    if [ -f "${SPA_DIR}/index.html" ]; then
      BACKUP_PATH="${SPA_DIR}_backup_$(date +%Y%m%d_%H%M%S)"
      cp -r "${SPA_DIR}" "${BACKUP_PATH}"
      BACKUP_BASE="$(dirname "${SPA_DIR}")"
      APP_NAME="$(basename "${SPA_DIR}")"
      ls -dt "${BACKUP_BASE}/${APP_NAME}_backup_"* 2>/dev/null | tail -n +6 | xargs -r rm -rf
    fi
EOF

  echo "==> Syncing dist/spa/ to ${FRONTEND_SPA_DIR}/ (preserving .env files)..."
  rsync -avz --delete \
    --exclude='.env' \
    --exclude='.env.*' \
    -e "${RSYNC_RSH}" \
    "${FRONTEND_DIR}/dist/spa/" \
    "${SERVER_USER}@${SERVER_HOST}:${FRONTEND_SPA_DIR}/"

  echo "==> Testing and reloading Nginx..."
  run_ssh "nginx -t && systemctl reload nginx"
  echo "==> Frontend publish & deploy complete."
}

publish_android() {
  echo "=========================================="
  echo "==> 3. Building Android APK (didebaneasnaf)"
  echo "=========================================="
  "${ROOT_DIR}/build-android.sh" "${ANDROID_BUILD_MODE:-debug}"
}

if [[ "$TARGET" == "backend" || "$TARGET" == "all" ]]; then
  publish_backend
fi

if [[ "$TARGET" == "frontend" || "$TARGET" == "all" ]]; then
  publish_frontend
fi

if [[ "$TARGET" == "android" || "$TARGET" == "all" ]]; then
  publish_android
fi

echo "=========================================="
echo "ALL DONE (${TARGET})!"
echo "=========================================="
