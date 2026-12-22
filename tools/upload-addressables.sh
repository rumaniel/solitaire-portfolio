#!/usr/bin/env bash
# Uploads ServerData/<target> to the R2 bucket with per-type Cache-Control.
# Single source of truth for upload ordering — CI's addressables-upload
# composite action calls this same script.
#
# Usage:
#   R2_ACCOUNT_ID=... R2_ACCESS_KEY_ID=... R2_SECRET_ACCESS_KEY=... \
#     tools/upload-addressables.sh <BuildTarget>
#   <BuildTarget>: Android | WebGL | StandaloneWindows64 (editor test)
#   RUN_TAG (optional): archive key for the previous catalogs; defaults to a timestamp.
set -euo pipefail
# Anchor to the repo root so ServerData/ resolves regardless of caller cwd.
cd "$(CDPATH= cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"

TARGET="${1:?usage: upload-addressables.sh <BuildTarget>  (Android|WebGL|StandaloneWindows64)}"
: "${R2_ACCOUNT_ID:?R2_ACCOUNT_ID not set}"
: "${R2_ACCESS_KEY_ID:?R2_ACCESS_KEY_ID not set}"
: "${R2_SECRET_ACCESS_KEY:?R2_SECRET_ACCESS_KEY not set}"

if ! command -v aws >/dev/null 2>&1; then
  echo "ERROR: aws CLI not found. Install: winget install Amazon.AWSCLI (Windows) / brew install awscli (mac)" >&2
  exit 1
fi

# Ambient AWS session state (SSO/assume-role) would corrupt the R2 signature;
# AWS_REGION outranks AWS_DEFAULT_REGION in CLI v2.
unset AWS_SESSION_TOKEN AWS_PROFILE
export AWS_ACCESS_KEY_ID="$R2_ACCESS_KEY_ID"
export AWS_SECRET_ACCESS_KEY="$R2_SECRET_ACCESS_KEY"
export AWS_DEFAULT_REGION=auto
export AWS_REGION=auto

ENDPOINT="https://${R2_ACCOUNT_ID}.r2.cloudflarestorage.com"
SRC="ServerData/${TARGET}"
# Bucket name redacted in this public mirror. The "solitaire/" key prefix is the per-project partition.
DST="s3://<redacted-bucket>/solitaire/${TARGET}"
RUN_TAG="${RUN_TAG:-local-$(date +%Y%m%d-%H%M%S)}"

if [ ! -d "$SRC" ]; then
  echo "ERROR: $SRC not found — run the Addressables build first (CIBuilder.BuildAddressables)." >&2
  exit 1
fi

# 1) Archive the currently-served catalogs for rollback (docs §4.3).
#    sync is a no-op on the very first upload when no catalogs exist yet.
#    "catalog_*" cannot match "history/..." keys, so history never self-copies.
aws s3 sync "${DST}/" "${DST}/history/${RUN_TAG}/" \
  --endpoint-url "$ENDPOINT" \
  --exclude "*" --include "catalog_*"

# 2) Bundles first: hashed filenames -> new content is always a new key,
#    so uploading them before the catalog switch is safe and atomic-ish.
aws s3 sync "$SRC/" "$DST/" \
  --endpoint-url "$ENDPOINT" \
  --exclude "*" --include "*.bundle" \
  --cache-control "public, max-age=31536000, immutable"

# 3) Catalog .bin before .hash: clients poll the .hash and fetch the
#    .bin it names — if the new .hash landed first, a client could
#    cache the OLD catalog under the NEW hash and never update.
aws s3 sync "$SRC/" "$DST/" \
  --endpoint-url "$ENDPOINT" \
  --exclude "*" --include "catalog_*.bin" \
  --cache-control "no-cache"

# 4) .hash last: this is the pointer flip clients see on next launch.
aws s3 sync "$SRC/" "$DST/" \
  --endpoint-url "$ENDPOINT" \
  --exclude "*" --include "catalog_*.hash" \
  --cache-control "no-cache"

echo "Uploaded $(find "$SRC" -type f | wc -l | tr -d ' ') file(s) from $SRC to $DST (archive: history/${RUN_TAG}/)"
