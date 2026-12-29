#!/usr/bin/env bash
set -euo pipefail

usage() {
  echo "Usage: $0 android|ios" >&2
}

if [ "$#" -ne 1 ]; then
  usage
  exit 2
fi

platform="$1"
repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
project_id="${FIREBASE_PROJECT_ID:-demo-pluginfirebase-integrationtests}"
emulators="${FIREBASE_EMULATORS:-auth,firestore,functions,storage}"
cloud_functions_dir="${repo_root}/tests/cloud-functions"
integration_project="${repo_root}/tests/Plugin.Firebase.IntegrationTests/Plugin.Firebase.IntegrationTests.csproj"

# Cold Functions discovery on macOS CI can take more than 30 seconds.
export FUNCTIONS_DISCOVERY_TIMEOUT="${FUNCTIONS_DISCOVERY_TIMEOUT:-120}"

quote() {
  printf '%q' "$1"
}

if [ "${SKIP_INTEGRATION_PREFLIGHT:-0}" != "1" ]; then
  "${repo_root}/scripts/check-integration-environment.sh" "${platform}"
fi

case "${platform}" in
  android)
    results_root="${ANDROID_TEST_RESULTS_DIR:-${repo_root}/artifacts/test-results/android}"
    ;;
  ios)
    if [ -z "${DEVICE_ID:-}" ]; then
      echo "DEVICE_ID must be set to an available iOS simulator UDID." >&2
      exit 1
    fi
    results_root="${IOS_TEST_RESULTS_DIR:-${repo_root}/artifacts/test-results/ios}"
    ;;
  *)
    usage
    exit 2
    ;;
esac

cd "${cloud_functions_dir}"
if [[ "${results_root}" != /* ]]; then
  results_root="${PWD}/${results_root}"
fi

# A previous run's TRX must never satisfy this run's check.
mkdir -p "${results_root}"
output_dir="$(mktemp -d "${results_root}/run.XXXXXXXX")"
echo "Device test results: ${output_dir}"

command="node scripts/seed-auth-emulator.js && "
command+="dotnet test $(quote "${integration_project}") "
command+="-c Debug -f net11.0-${platform} "
command+="-p:TargetFrameworks=net11.0-${platform} "
command+="--logger trx "
command+="--results-directory $(quote "${output_dir}") "
command+="-p:DeviceRunnersConnectionTimeout=600 "
command+="-p:DeviceRunnersDataTimeout=600"
if [ "${platform}" = "ios" ]; then
  command+=" -p:RuntimeIdentifier=iossimulator-arm64"
  command+=" -p:EnableCodeSigning=false"
  command+=" -p:DeviceRunnersDevice=$(quote "${DEVICE_ID}")"
elif [ -n "${ANDROID_DEVICE_ID:-}" ]; then
  command+=" -p:Device=$(quote "${ANDROID_DEVICE_ID}")"
  command+=" -p:DeviceRunnersDevice=$(quote "${ANDROID_DEVICE_ID}")"
fi

firebase emulators:exec --project "${project_id}" --only "${emulators}" "${command}"
ruby "${repo_root}/scripts/check-integration-results.rb" "${output_dir}/test-results.trx"
