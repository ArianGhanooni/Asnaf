#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

SERVER_HOST="${SERVER_HOST:-45.92.93.96}"
SERVER_USER="${SERVER_USER:-root}"
SERVER_PORT="${SERVER_PORT:-22}"
REMOTE_BASE="${REMOTE_BASE:-/opt/apps/asnaf}"

SERVICES_TO_BUILD=("${@:-Asnaf Gateway}")
if [ "$#" -gt 0 ]; then
  SERVICES_TO_BUILD=("$@")
else
  SERVICES_TO_BUILD=(AppManagement Asnaf Authentication Gateway)
fi

PUBLISH_ROOT="${REPO_ROOT}/publish"
COMMON_ARGS=(
  -c Release
  -r linux-x64
  --self-contained true
  -p:DebugType=None
  -p:DebugSymbols=false
  "-p:SatelliteResourceLanguages=en%3Bfa"
)

cd "$REPO_ROOT"

declare -A CSPROJ_MAP=(
  ["AppManagement"]="Cloudland.APM.Microservices.AppManagement/Cloudland.APM.Microservices.AppManagement.csproj"
  ["Asnaf"]="Cloudland.Asnaf.Microservice/Cloudland.Asnaf.Microservice.csproj"
  ["Authentication"]="Cloudland.APM.Microservices.Authentication/Cloudland.APM.Microservices.Authentication.csproj"
  ["Gateway"]="Cloudland.APM.Microservices.Gateway/Cloudland.APM.Microservices.Gateway.csproj"
)

declare -A SERVICE_UNIT_MAP=(
  ["AppManagement"]="asnaf-appmanagement.service"
  ["Asnaf"]="asnaf-microservice.service"
  ["Authentication"]="asnaf-auth.service"
  ["Gateway"]="asnaf-gateway.service"
)

declare -A EXE_NAME_MAP=(
  ["AppManagement"]="Cloudland.APM.Microservices.AppManagement"
  ["Asnaf"]="Cloudland.Asnaf.Microservice"
  ["Authentication"]="Cloudland.APM.Microservices.Authentication"
  ["Gateway"]="Cloudland.APM.Microservices.Gateway"
)

for name in "${SERVICES_TO_BUILD[@]}"; do
  csproj="${CSPROJ_MAP[$name]:-}"
  if [ -z "$csproj" ]; then
    echo "Unknown service: $name (valid: AppManagement, Asnaf, Authentication, Gateway)"
    exit 1
  fi
  echo "==> Publishing ${name}..."
  rm -rf "${PUBLISH_ROOT}/${name}"
  dotnet publish "$csproj" "${COMMON_ARGS[@]}" -o "${PUBLISH_ROOT}/${name}"
done

SSH_CONTROL_PATH="/tmp/asnaf-be-ssh-$$"
SSH_OPTS="-p ${SERVER_PORT} -o StrictHostKeyChecking=no -o ConnectTimeout=30 -o ControlMaster=auto -o ControlPersist=120 -o ControlPath=${SSH_CONTROL_PATH}"
if [ -n "${SSHPASS:-}" ] && command -v sshpass >/dev/null 2>&1; then
  SSH_CMD=(sshpass -e ssh $SSH_OPTS "${SERVER_USER}@${SERVER_HOST}")
  RSYNC_SSH="sshpass -e ssh ${SSH_OPTS}"
else
  SSH_CMD=(ssh $SSH_OPTS "${SERVER_USER}@${SERVER_HOST}")
  RSYNC_SSH="ssh ${SSH_OPTS}"
fi

ALL_UNITS=(
  "asnaf-appmanagement.service"
  "asnaf-microservice.service"
  "asnaf-auth.service"
  "asnaf-gateway.service"
)

cleanup() {
  "${SSH_CMD[@]}" "systemctl start ${ALL_UNITS[*]} >/dev/null 2>&1 || true" >/dev/null 2>&1 || true
  ssh -O exit -o ControlPath="${SSH_CONTROL_PATH}" "${SERVER_USER}@${SERVER_HOST}" >/dev/null 2>&1 || true
}
trap cleanup EXIT

for name in "${SERVICES_TO_BUILD[@]}"; do
  unit="${SERVICE_UNIT_MAP[$name]}"
  exe="${EXE_NAME_MAP[$name]}"
  echo "==> Deploying ${name} (${unit})..."
  "${SSH_CMD[@]}" "systemctl stop ${unit}"
  rsync -az --delete \
    --exclude='.env' \
    --exclude='DataProtectionKeys' \
    --exclude='DataProtectionKeys/**' \
    --exclude='Logs' \
    --exclude='Logs/**' \
    --exclude='logs' \
    --exclude='logs/**' \
    --exclude='*.log' \
    -e "$RSYNC_SSH" \
    "${PUBLISH_ROOT}/${name}/" "${SERVER_USER}@${SERVER_HOST}:${REMOTE_BASE}/${name}/"
  "${SSH_CMD[@]}" "chmod +x ${REMOTE_BASE}/${name}/${exe} && systemctl start ${unit}"
done

echo "==> Ensuring all Asnaf backend services and Nginx are active..."
"${SSH_CMD[@]}" "
  for u in ${ALL_UNITS[*]}; do
    if ! systemctl is-active --quiet \"\$u\"; then
      echo \"Starting \$u...\"
      systemctl start \"\$u\"
    fi
  done
  if ! systemctl is-active --quiet nginx; then
    nginx -t && systemctl restart nginx
  fi
  sleep 2
  for u in ${ALL_UNITS[*]} nginx; do
    printf '%s: %s\n' \"\$u\" \"\$(systemctl is-active \"\$u\")\"
    systemctl is-active --quiet \"\$u\"
  done
"

echo "==> Verifying website availability..."
HTTP_CODE="$(curl -sk -o /dev/null -w '%{http_code}' --max-time 15 https://asnaf.ailand.ai/version.json || echo '000')"
echo "https://asnaf.ailand.ai/version.json -> HTTP ${HTTP_CODE}"
if [ "${HTTP_CODE}" != "200" ]; then
  echo "Warning: Website health check returned HTTP ${HTTP_CODE}"
  exit 1
fi

echo "==> Backend deploy completed."
