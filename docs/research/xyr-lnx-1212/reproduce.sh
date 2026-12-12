#!/usr/bin/env bash
set -euo pipefail
HERE="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
DEFAULT_UPSTREAM=https://github.com/Heaifan/Xuanyu-Engine.git
die(){ printf '%s\n' "$*" >&2; exit 2; }
if [[ ${1:-list} == list ]]; then cat "$HERE/variants.tsv"; exit; fi
cmd="$1"; shift
[[ $# -ge 1 ]] || die "usage: bash reproduce.sh {init|verify|checkout|test|full|probe} ISOLATED_DIR [VARIANT] [PROBE] [PROBE_ARGS...]"
ROOT="$1"; shift
if [[ $cmd == init ]]; then
  [[ ! -e "$ROOT" ]] || die 'init requires a NEW directory'
  mkdir -p -- "$ROOT"
  ROOT="$(cd -- "$ROOT" && pwd -P)"
  git clone --single-branch --branch E6 --no-tags -- "${1:-$DEFAULT_UPSTREAM}" "$ROOT/objects"
  git -C "$ROOT/objects" cat-file -e 'c9386e4d787f4536de1a39550b5b4965db1eefd5^{commit}'
  git -C "$ROOT/objects" cat-file -e '4d35e7dc56c31938e5c0bd1a214e9fae2342b422^{commit}'
  for b in "$HERE"/bundles/*.bundle; do
    git -C "$ROOT/objects" bundle verify "$b"
    while read -r sha ref; do
      [[ $ref == refs/heads/* ]] || die "Unexpected bundle ref: $ref"
      git -C "$ROOT/objects" fetch --no-tags "$b" "$ref:refs/ho01/${ref#refs/heads/}"
      [[ $(git -C "$ROOT/objects" rev-parse "refs/ho01/${ref#refs/heads/}") == "$sha" ]]
    done < <(git bundle list-heads "$b")
  done
  mkdir -p "$ROOT/work" "$ROOT/results"
  touch "$ROOT/.ho01-isolated"
  exec bash "$HERE/reproduce.sh" verify "$ROOT"
fi
[[ -f "$ROOT/.ho01-isolated" ]] || die 'Use an isolated directory first created by init'
ROOT="$(cd -- "$ROOT" && pwd -P)"
G=(git -C "$ROOT/objects")
if [[ $cmd == verify ]]; then
  (cd "$HERE"; sha256sum -c SHA256SUMS.txt)
  idx="$(mktemp -d)/index"
  trap 'rm -f -- "$idx"; rmdir -- "${idx%/*}"' EXIT
  while IFS=$'\t' read -r name target base patch; do
    "${G[@]}" cat-file -e "$target^{commit}"
    "${G[@]}" merge-base --is-ancestor "$base" "$target"
    if [[ $patch != - ]]; then
      GIT_INDEX_FILE="$idx" "${G[@]}" read-tree "$base"
      GIT_INDEX_FILE="$idx" "${G[@]}" apply --cached --check "$HERE/patches/$patch"
      GIT_INDEX_FILE="$idx" "${G[@]}" apply --cached "$HERE/patches/$patch"
      [[ $(GIT_INDEX_FILE="$idx" "${G[@]}" write-tree) == "$("${G[@]}" rev-parse "$target^{tree}")" ]] ||
        die "Patch did not reconstruct exact tree: $name"
    fi
    printf 'verified %-8s %s\n' "$name" "$target"
  done < "$HERE/variants.tsv"
  exit
fi
[[ $# -ge 1 ]] || die 'Variant is required'
name="$1"; shift
sha="$(awk -F '\t' -v var="$name" '$1==var {print $2}' "$HERE/variants.tsv")"
[[ "$sha" =~ ^[0-9a-f]{40}$ ]] || die "Unknown variant: $name"
work="$ROOT/work/$name"
if [[ ! -d "$work" ]]; then
  "${G[@]}" worktree add --detach "$work" "$sha"
fi
[[ $(git -C "$work" rev-parse HEAD) == "$sha" ]] || die "Worktree no longer at expected commit"
[[ -z $(git -C "$work" status --porcelain --untracked-files=no) ]] || die 'Tracked source has changed; use a clean isolated worktree'
[[ $cmd != checkout ]] || { printf '%s\n' "$work"; exit; }
D="${DOTNET_EXE:-dotnet}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet_flags=(-c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false)
if [[ -n ${HO01_NUGET_SOURCE:-} ]]; then dotnet_flags+=("-p:RestoreSources=$HO01_NUGET_SOURCE"); fi
result="$ROOT/results/$name"
mkdir -p "$result"
if [[ $cmd == test || $cmd == full ]]; then
  if [[ $cmd == test ]]; then
    cd "$work"
    "$D" test tests/XuanYu.Simulation.Tests/XuanYu.Simulation.Tests.csproj "${dotnet_flags[@]}" \
      --logger 'trx;LogFileName=simulation.trx' --results-directory "$result"
  else
    cd "$work"
    "$D" build XuanYuEngine.sln "${dotnet_flags[@]}"
    for p in Core Ecs Render World Simulation Integration; do
      "$D" test "tests/XuanYu.$p.Tests/XuanYu.$p.Tests.csproj" -c Release --no-build --no-restore \
        --logger "trx;LogFileName=$p.trx" --results-directory "$result"
    done
  fi
  exit
fi
[[ $cmd == probe && $# -ge 1 ]] || die "Unexpected command: $cmd"
probe="$1"; shift
case "$probe" in
  c04) project=C04;;
  c05|c09) project=C05;;
  c06|c08) project=Probe;;
  c07) project=C07;;
  native) project=R04Native;;
  oracle) project=Oracle;;
  *) die "Unknown probe: $probe";;
esac
out="$ROOT/probe-runs/$name/$probe"
mkdir -p "$out"
tar -xzf "$HERE/probes.tar.gz" -C "$out" "./$probe"
engine="$work/src/XuanYu.Runtime/bin/Release/net10.0"
source_project="$work/src/XuanYu.Runtime/XuanYu.Runtime.csproj"
(cd "$work"; "$D" build "$source_project" "${dotnet_flags[@]}") >&2
p="$out/$probe/probe"
export DOTNET_PROCESSOR_COUNT=${DOTNET_PROCESSOR_COUNT:-1} DOTNET_TieredCompilation=${DOTNET_TieredCompilation:-0}
(cd "$work"; "$D" build "$p/$project.csproj" "${dotnet_flags[@]}" -p:Engine="$engine" -p:RepoRoot="$work") >&2
runner=("$D")
if [[ -n ${BENCH_CPU:-} ]] && command -v taskset >/dev/null; then runner=(taskset -c "$BENCH_CPU" "$D"); fi
"${runner[@]}" "$p/bin/Release/net10.0/$project.dll" "$@"
