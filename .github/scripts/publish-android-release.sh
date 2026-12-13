#!/usr/bin/env bash
set -euo pipefail

tag="mazedly-build-$GITHUB_RUN_NUMBER-$GITHUB_RUN_ATTEMPT"
repo="repos/$GITHUB_REPOSITORY"
test -s publish/Mazedly.apk
test -s publish/SHA256SUMS
(cd publish && sha256sum -c SHA256SUMS)
version=$(python3 -c 'import xml.etree.ElementTree as E; print(E.parse("Mazedly.Android/Mazedly.Android.csproj").findtext(".//ApplicationDisplayVersion"))')
[[ "$version" =~ ^[0-9]+(\.[0-9]+)+$ ]]

# Concurrency serializes master builds. Do not let a manually re-run old
# workflow replace a newer published automated build.
gh api --paginate "$repo/releases?per_page=100" \
  --jq '.[] | select(.draft == false) | .tag_name' > published-tags.txt
while IFS= read -r previous; do
  if [[ "$previous" =~ ^mazedly-build-([0-9]+)-([0-9]+)$ ]]; then
    old_run="${BASH_REMATCH[1]}"
    old_attempt="${BASH_REMATCH[2]}"
    if (( old_run > GITHUB_RUN_NUMBER || (old_run == GITHUB_RUN_NUMBER && old_attempt >= GITHUB_RUN_ATTEMPT) )); then
      echo "Skipping replacement: $previous is already as new or newer."
      exit 0
    fi
  fi
done < published-tags.txt

# Stage a new draft while the previous working release stays available.
release_id=$(gh api --method POST "$repo/releases" \
  -f tag_name="$tag" -f target_commitish="$GITHUB_SHA" \
  -f name="Mazedly $version (build $GITHUB_RUN_NUMBER)" \
  -f body="Android ARM64 APK. Download Mazedly.apk and install directly. Minimum Android 6.0. CI test signing; updates may require uninstalling a differently signed APK. SHA256SUMS is provided. Compilation and signature verified in CI; device testing is separate." \
  -F draft=true -F prerelease=false -f make_latest=false --jq '.id')
[[ "$release_id" =~ ^[0-9]+$ ]]
mkdir -p verify-release
for asset in Mazedly.apk SHA256SUMS; do
  asset_id=$(gh api --method POST \
    -H 'Content-Type: application/octet-stream' \
    "https://uploads.github.com/$repo/releases/$release_id/assets?name=$asset" \
    --input "publish/$asset" --jq '.id')
  [[ "$asset_id" =~ ^[0-9]+$ ]]
  gh api -H 'Accept: application/octet-stream' "$repo/releases/assets/$asset_id" > "verify-release/$asset"
  cmp "publish/$asset" "verify-release/$asset"
done
test "$(gh api "$repo/releases/$release_id" --jq '.assets | length')" -eq 2
(cd verify-release && sha256sum -c SHA256SUMS)

# Promote only the exact verified draft, then verify the normal authenticated
# download route before pruning any previous automated release.
gh api --method PATCH "$repo/releases/$release_id" \
  -f tag_name="$tag" -f target_commitish="$GITHUB_SHA" \
  -F draft=false -F prerelease=false -f make_latest=true \
  --jq 'if (.draft or .prerelease) then error("Expected a published full release") else .html_url end'
latest=""
for attempt in 1 2 3 4 5; do
  latest=$(gh api "$repo/releases/latest" --jq '.tag_name') || latest=""
  [[ "$latest" == "$tag" ]] && break
  sleep 2
done
test "$latest" = "$tag"
mkdir -p published-release
gh release download "$tag" --repo "$GITHUB_REPOSITORY" --dir published-release
for asset in Mazedly.apk SHA256SUMS; do
  cmp "publish/$asset" "published-release/$asset"
done
(cd published-release && sha256sum -c SHA256SUMS)

# Only delete releases and tags belonging to this workflow. Manual releases,
# original APKs committed to the repository, and unrelated tags are preserved.
gh api --paginate "$repo/releases?per_page=100" \
  --jq '.[] | [.id,.tag_name] | @tsv' > rolling-releases.tsv
while IFS=$'\t' read -r old_id old_tag; do
  [[ "$old_tag" == "$tag" ]] && continue
  if [[ "$old_tag" =~ ^mazedly-build-[0-9]+-[0-9]+$ ]]; then
    test "$(gh api "$repo/releases/latest" --jq '.tag_name')" = "$tag"
    gh api --method DELETE "$repo/releases/$old_id"
    if gh api "$repo/git/ref/tags/$old_tag" >/dev/null 2>&1; then
      gh api --method DELETE "$repo/git/refs/tags/$old_tag"
    fi
  fi
done < rolling-releases.tsv
echo "Latest Mazedly release: https://github.com/$GITHUB_REPOSITORY/releases/latest"
