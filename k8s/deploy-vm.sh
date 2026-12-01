#!/usr/bin/env bash
set -euo pipefail
set +x

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
NAMESPACE="fundoo"

command -v kubectl >/dev/null || { echo "kubectl is required." >&2; exit 1; }
command -v openssl >/dev/null || { echo "openssl is required." >&2; exit 1; }

kubectl apply -f "${SCRIPT_DIR}/namespace.yaml"

if ! kubectl get secret fundoo-app-secrets -n "${NAMESPACE}" >/dev/null 2>&1; then
  POSTGRES_PASSWORD="$(openssl rand -hex 24)"
  JWT_SIGNING_KEY="$(openssl rand -hex 32)"
  kubectl create secret generic fundoo-app-secrets \
    --namespace "${NAMESPACE}" \
    --from-literal="postgres-password=${POSTGRES_PASSWORD}" \
    --from-literal="user-db-connection=Host=fundoo-postgres;Port=5432;Database=fundoo_user;Username=fundoo;Password=${POSTGRES_PASSWORD}" \
    --from-literal="notes-db-connection=Host=fundoo-postgres;Port=5432;Database=fundoo_notes;Username=fundoo;Password=${POSTGRES_PASSWORD}" \
    --from-literal="jwt-signing-key=${JWT_SIGNING_KEY}" \
    --from-literal="jwt-issuer=fundoo-user-api" \
    --from-literal="jwt-audience=fundoo-clients"
  unset POSTGRES_PASSWORD JWT_SIGNING_KEY
fi

if [[ -n "${DOCKERHUB_USERNAME:-}" && -n "${DOCKERHUB_TOKEN:-}" ]]; then
  kubectl create secret docker-registry dockerhub-pull \
    --namespace "${NAMESPACE}" \
    --docker-server=https://index.docker.io/v1/ \
    --docker-username="${DOCKERHUB_USERNAME}" \
    --docker-password="${DOCKERHUB_TOKEN}" \
    --dry-run=client -o yaml | kubectl apply -f -
  kubectl patch serviceaccount default -n "${NAMESPACE}" --type=merge \
    -p '{"imagePullSecrets":[{"name":"dockerhub-pull"}]}'
fi

kubectl apply -k "${SCRIPT_DIR}"
kubectl rollout status statefulset/fundoo-postgres -n "${NAMESPACE}" --timeout=240s
kubectl rollout status deployment/fundoo-kafka -n "${NAMESPACE}" --timeout=240s
kubectl get pods -n "${NAMESPACE}"
echo "Fundoo deployed. Gateway: http://<VM_IP>:30080"