#!/usr/bin/env bash
#
# Writes a CycloneDX software bill of materials for the packed PinataLabs.BlazorPdf package, next to it:
#
#   <packages-dir>/PinataLabs.BlazorPdf.<version>.cdx.json
#
# The version is read from the .nupkg in <packages-dir>, so the bill of materials cannot name a version
# that was not packed. NuGet components come from the project's restored project.assets.json, so run
# this after the build. The package also ships pdf.js inside wwwroot, bundled from the client's npm
# dependencies, so those are added from the installed node_modules, which hold the bundled versions.
#
# Run `dotnet tool restore` first; the CycloneDX tool is pinned in .config/dotnet-tools.json.
#
# Usage: eng/generate-sbom.sh [packages-dir]    (defaults to ./packages)

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
packages="$(cd "${1:-"$root/packages"}" && pwd)"
id=PinataLabs.BlazorPdf
client="$root/src/BlazorPdf/Client"

nupkg=("$packages/$id".[0-9]*.nupkg)
if [[ ${#nupkg[@]} -ne 1 || ! -f ${nupkg[0]} ]]; then
  echo "::error::Expected one $id package in $packages" >&2
  exit 1
fi
version=$(basename "${nupkg[0]}" .nupkg)
version=${version#"$id".}
bom="$packages/$id.$version.cdx.json"

dotnet tool run dotnet-CycloneDX "$root/src/BlazorPdf/BlazorPdf.csproj" \
  --disable-package-restore \
  --set-nuget-purl \
  --set-name "$id" \
  --set-version "$version" \
  --set-type Library \
  --output-format Json \
  --output "$packages" \
  --filename "$(basename "$bom")"

npm_components='[]'
for name in $(jq -r '.dependencies // {} | keys[]' "$client/package.json"); do
  manifest="$client/node_modules/$name/package.json"
  if [[ ! -f $manifest ]]; then
    echo "::error::$name is not installed in $client/node_modules. Build the project first." >&2
    exit 1
  fi
  npm_components=$(jq --argjson list "$npm_components" '
    ("pkg:npm/" + (.name | sub("^@"; "%40")) + "@" + .version) as $purl
    | $list + [{
        type: "library",
        "bom-ref": $purl,
        name: .name,
        version: .version,
        purl: $purl,
        scope: "required",
        licenses: (if .license then [{license: {id: .license}}] else [] end)
      }]' "$manifest")
done

jq --argjson npm "$npm_components" '
  .components = ((.components // []) + $npm)
  | .dependencies = ((.dependencies // []) | map(
      if (.ref | startswith("pkg:nuget/PinataLabs.BlazorPdf@")) then .dependsOn = ((.dependsOn // []) + ($npm | map(."bom-ref"))) else . end))
' "$bom" > "$bom.tmp"
mv "$bom.tmp" "$bom"

jq -r '"\(.metadata.component.name) \(.metadata.component.version): \(.components | length) components (" + ([.components[] | select(.purl | startswith("pkg:npm/")) | "\(.name)@\(.version)"] | join(", ")) + ")"' "$bom"
