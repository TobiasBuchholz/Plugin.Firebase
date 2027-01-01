#!/usr/bin/env bash
set -euo pipefail

scripts_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work_dir="$(mktemp -d)"
trap 'rm -rf "${work_dir}"' EXIT

# Keep relative results directories inside the temporary project.
mkdir -p "${work_dir}/scripts" "${work_dir}/tests/cloud-functions"
cp "${scripts_dir}/run-integration-emulators.sh" "${scripts_dir}/check-integration-results.rb" "${work_dir}/scripts/"
runner="${work_dir}/scripts/run-integration-emulators.sh"

# Run the wrapper's actual command with stand-ins for Firebase, Auth seeding and the device.
cat > "${work_dir}/firebase" <<'EOF'
#!/usr/bin/env bash
exec bash -c "${!#}"
EOF
cat > "${work_dir}/node" <<'EOF'
#!/usr/bin/env bash
exit 0
EOF
cat > "${work_dir}/dotnet" <<'EOF'
#!/usr/bin/env bash
set -eu
while [ "$1" != "--results-directory" ]; do shift; done
mkdir -p "$2"
trx="$2/test-results.trx"
case "${scenario}" in
  failure) exit 37 ;;
  missing) exit 0 ;;
  malformed) echo '<TestRun>' > "${trx}"; exit 0 ;;
  passed) counters='total="1" passed="1"' ;;
  empty) counters='total="0" passed="0"' ;;
  skipped) counters='total="1" passed="0" notExecuted="1"' ;;
  no-counter) counters='total="1"' ;;
  invalid-counter) counters='total="1" passed="1x"' ;;
esac
cat > "${trx}" <<XML
<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <ResultSummary><Counters ${counters} /></ResultSummary>
</TestRun>
XML
EOF
chmod +x "${work_dir}"/{firebase,node,dotnet}
export PATH="${work_dir}:${PATH}" SKIP_INTEGRATION_PREFLIGHT=1 DEVICE_ID=test-simulator
export ANDROID_TEST_RESULTS_DIR="${work_dir}/android results" IOS_TEST_RESULTS_DIR="${work_dir}/ios results"

check_run() {
  local status=0 output
  output="$(scenario="$1" "${runner}" "${platform}" 2>&1)" || status=$?
  if [ "${status}" -ne "$2" ] || [[ "${output}" != *"$3"* ]]; then
    echo "${platform} $1: expected exit $2 and '$3', got ${status}" >&2
    echo "${output}" >&2
    exit 1
  fi
}

for platform in android ios; do
  # Reuse the same results root so the passing file could mask later empty runs.
  check_run passed 0 "${work_dir}/${platform} results/"
  check_run missing 1 "No TRX"
  check_run empty 1 "No tests passed"
  check_run skipped 1 "No tests passed"
  check_run no-counter 1 "Invalid passed counter"
  check_run invalid-counter 1 "Invalid passed counter"
  check_run malformed 1 "Invalid TRX"
  check_run failure 37 ""

  (
    export ANDROID_TEST_RESULTS_DIR="android results" IOS_TEST_RESULTS_DIR="ios results"
    expected_root="${work_dir}/tests/cloud-functions/${platform} results"
    check_run passed 0 "Device test results: ${expected_root}/"
    check_run missing 1 "No TRX file was produced at ${expected_root}/"
  )
  echo "${platform} result checks passed."
done
