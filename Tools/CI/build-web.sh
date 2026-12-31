#!/usr/bin/env bash
set -euo pipefail

base=https://build-automation.services.api.unity.com/v2
project=orgs/15669469815188/projects/f5e13c88-621f-444d-a266-ae8a2a79e669
builds="$base/$project/buildtargets/webgl-main/builds"

unity_api() {
  curl -fsS --max-time 60 -u "$UNITY_SERVICE_ACCOUNT_KEY_ID:$UNITY_SERVICE_ACCOUNT_SECRET_KEY" "$@"
}

number=${BUILD_NUMBER:-}
if [[ -z "$number" ]]; then
  number=$(unity_api "$builds" --json "$(jq -nc --arg commit "$GITHUB_SHA" '{commit:$commit}')" |
    jq -er '.[0].build | numbers')
fi
[[ "$number" =~ ^[0-9]+$ ]]
echo "Unity build #$number"
while true; do
  build=$(unity_api --retry 3 "$builds/$number")
  status=$(jq -er '.buildStatus' <<< "$build")
  echo "$status"
  case "$status" in
    success) break ;;
    created|queued|assignedToBuilder|sentToBuilder|started|restarted) sleep 30 ;;
    *) echo "Unity build #$number ended with status $status" >&2; exit 1 ;;
  esac
done

archive=$(unity_api --retry 3 "$builds/$number/artifacts" |
  jq -er '[.[] | select(.primary) | .files[] | select(.filename | endswith(".zip")) | .href] |
    if length == 1 then .[0] else error("Expected one WebGL archive") end')
cd "$RUNNER_TEMP"
[[ "$archive" == "$builds/$number/download/"* ]]
signed_url=$(unity_api --retry 3 "$archive" | jq -er .)
curl -fsSL --proto '=https' --retry 3 "$signed_url" -o web.zip
unzip -q web.zip -d web
root=web/webgl-main
[[ -d "$root/Build" ]]
mkdir site
cp -R "$root/index.html" "$root/Build" "$root/TemplateData" site/
if [[ -d "$root/StreamingAssets" ]]; then
  cp -R "$root/StreamingAssets" site/
fi
du -ah site
