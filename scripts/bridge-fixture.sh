#!/usr/bin/env bash
set -euo pipefail

usage() {
    cat <<USAGE
Usage: bash scripts/bridge-fixture.sh [--editor <version>] [--pipeline <version>|none] [--entities <version>|none] [--player] [--expect-off] [--keep] [--work <folder>]

Makes a throwaway Unity project outside this repository that installs Core from this working tree and
com.unity.pipeline at the given version, starts a headless editor on the given editor version, and drives
the Spellbound command through the Unity command line: the command is found by search, "core help" exits 0
with "succeeded:" first, a line that does not bind, a line that fails and a line that is refused each come
back as a failure whose message starts with the status word, a dry run answers "previewed:", and a line
that spans frames completes. Then every bridge command that writes a setting, an asset or a file, or runs a
Spellbound or Edit menu item, is aimed at the EditorPrefs key that grants the command line the audience
approver, and each exits as expected and leaves the key unset; "core approve" is refused with the line saying a person approves,
and succeeds once the fixture itself sets the key and clears it in the same step. The grant checks refuse
to start while the key holds a person's grant, and every failure prints the line that clears the key. With --player it also builds a Windows development player with Pipeline's
server switched on and reads "core about" from the player. With --pipeline none it only proves that Core
compiles with no bridge and writes no console line; with --expect-off (a Pipeline outside every range) it
proves the bridge compiled out and the console line names the version and the ranges.

Defaults: the editor version in ProjectSettings/ProjectVersion.txt, the Pipeline and Entities versions in
Packages/manifest.json (Core's world-object assembly still needs Entities; pass --entities none to leave
the lines out and let the editor's built-in Entities resolve), the work folder under the system temp
folder. The project is removed at the end unless --keep is given. Exit codes the Unity command line gave
are printed as the run goes.
USAGE
}

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
editor_version="$(grep '^m_EditorVersion:' "$root/ProjectSettings/ProjectVersion.txt" | head -n 1 | sed 's/^m_EditorVersion:[[:space:]]*//' | tr -d '\r')"
pipeline_version="$(grep '"com.unity.pipeline"' "$root/Packages/manifest.json" | head -n 1 | sed 's/.*: *"\([^"]*\)".*/\1/')"
entities_version="$(grep '"com.unity.entities"' "$root/Packages/manifest.json" | head -n 1 | sed 's/.*: *"\([^"]*\)".*/\1/')"
player=false
expect_off=false
keep=false
work=""

while [ $# -gt 0 ]; do
    case "$1" in
        --editor) editor_version="$2"; shift 2 ;;
        --pipeline) pipeline_version="$2"; shift 2 ;;
        --entities) entities_version="$2"; shift 2 ;;
        --player) player=true; shift ;;
        --expect-off) expect_off=true; shift ;;
        --keep) keep=true; shift ;;
        --work) work="$2"; shift 2 ;;
        -h|--help) usage; exit 0 ;;
        *) echo "unknown argument: $1"; usage; exit 2 ;;
    esac
done

to_native() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi
}

editor_exe="$(unity editors --format tsv --no-header 2>/dev/null | awk -F'\t' -v v="$editor_version" '$1 == v { print $4 }' | head -n 1)"

if [ -z "$editor_exe" ]; then
    echo "no installed editor matches $editor_version (unity editors lists them)"
    exit 4
fi

if [ -z "$work" ]; then
    work="${TMPDIR:-/tmp}/spellbound-bridge-fixture-$$"
fi

project="$work/BridgeFixture"
log="$work/editor.log"
mkdir -p "$project/Assets" "$project/Packages" "$project/ProjectSettings"
core_path="$(to_native "$root/Packages/com.spellboundstudios.core" | sed 's|\\|/|g')"

if [ "$entities_version" = "none" ]; then
    entities_lines=""
else
    entities_lines="    \"com.unity.entities\": \"$entities_version\",
    \"com.unity.entities.graphics\": \"$entities_version\",
"
fi

if [ "$pipeline_version" = "none" ]; then
    pipeline_line=""
else
    pipeline_line="    \"com.unity.pipeline\": \"$pipeline_version\",
"
fi

printf 'm_EditorVersion: %s\n' "$editor_version" > "$project/ProjectSettings/ProjectVersion.txt"

cat > "$project/Packages/manifest.json" <<MANIFEST
{
  "dependencies": {
    "com.spellboundstudios.core": "file:$core_path",
$entities_lines    "com.unity.inputsystem": "1.19.0",
    "com.unity.render-pipelines.universal": "17.4.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.ugui": "2.0.0",
$pipeline_line    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.screencapture": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.animation": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.terrain": "1.0.0"
  },
  "testables": [
    "com.spellboundstudios.core"
  ]
}
MANIFEST

native_project="$(to_native "$project")"
native_log="$(to_native "$log")"
echo "editor $editor_version at $editor_exe"
echo "pipeline $pipeline_version, entities $entities_version, Core from $core_path"
echo "project $native_project"

failures=0
bridge_off="The Spellbound command-line bridge is off"
refusal_as_printed='Command Execution Failed. refused: this operation deletes data'
escaped_line_break='\n'
project_arg="$native_project"
command_words=""
grant_key="Spellbound.Core.Bridge.Audiences"
grant_folder_name="SpellboundGrantCheck"
grant_folder="Assets/$grant_folder_name"
grant_settings="$grant_folder/OperationSettings.asset"
grant_drafts="Assets/Drafts"
grant_draft="$grant_drafts/GrantDraft.asset"
grant_restore_line="UnityEditor.EditorPrefs.DeleteKey(\"$grant_key\");"
grant_started=false

if [ "$pipeline_version" = "none" ]; then
    echo "running Core's edit mode tests in a one-shot editor with no Pipeline installed..."
    set +e
    unity test "$native_project" --mode EditMode --editor-version "$editor_version" --output "$(to_native "$work/test-results.xml")" --format json > "$work/test.out" 2>&1
    code=$?
    set -e
    summary="$(grep -o '<test-run [^>]*' "$work/test-results.xml" 2>/dev/null | head -n 1 | grep -o 'total="[0-9]*"\|passed="[0-9]*"\|failed="[0-9]*"' | tr -s '[:space:]' ' ' || true)"
    echo "unity test exit $code, ${summary:-no summary}"
    console_line="$(grep -rl "$bridge_off" "$project/Logs" "$work" 2>/dev/null | head -n 1 || true)"

    if [ "$keep" = false ]; then
        rm -rf "$work"
    else
        echo "kept $work"
    fi

    if [ "$code" -ne 0 ]; then
        echo "FAIL Core's tests did not pass without Pipeline; read $work/test.out and $native_log"
        exit 6
    fi

    if [ -n "$console_line" ]; then
        echo "FAIL the console line was written although no Pipeline is installed: $console_line"
        exit 6
    fi

    echo "all checks passed: editor $editor_version, no Pipeline, Core compiled, its tests passed, no console line"
    exit 0
fi

"$editor_exe" -batchmode -nographics -projectPath "$native_project" -logFile "$native_log" &
editor_pid=$!

stop_editor() {
    if [ "$grant_started" = true ]; then
        echo "the grant checks stopped before they finished; the key held nothing before them; to put it back in any open editor run: $grant_restore_line"
        evaluate "$grant_restore_line return \"cleared\";" > /dev/null
    fi

    unity close "$project_arg" >/dev/null 2>&1 || true
    sleep 3

    if kill -0 "$editor_pid" 2>/dev/null; then
        kill "$editor_pid" 2>/dev/null || true
    fi

    if [ "$keep" = false ]; then
        rm -rf "$work"
    else
        echo "kept $work"
    fi
}

trap stop_editor EXIT

editor_ready() {
    local answer
    answer="$(unity command --project-path "$project_arg" editor_status 2>&1 || true)"

    if printf '%s' "$answer" | grep -q "renamed"; then
        answer="$(unity command --project-path "$project_arg" editor status 2>&1 || true)"
    fi

    printf '%s' "$answer" | grep -q '"status":"ready"'
}

wait_ready() {
    local waited=0

    until editor_ready; do
        sleep 5
        waited=$((waited + 5))

        if ! kill -0 "$editor_pid" 2>/dev/null; then
            echo "the editor exited; the last lines of its log:"
            tail -n 40 "$log"
            exit 6
        fi

        if [ "$waited" -ge 1500 ]; then
            echo "the editor did not become ready in 25 minutes"
            exit 6
        fi
    done
}

find_command() {
    local listing
    listing="$(unity command --project-path "$project_arg" --query spellbound 2>/dev/null || true)"

    if printf '%s' "$listing" | grep -q 'spellbound_run'; then
        command_words="spellbound_run"
    elif printf '%s' "$listing" | grep -Eq 'spellbound[[:space:]]+run|spellbound\.run'; then
        command_words="spellbound run"
    else
        echo "FAIL the Spellbound command is not listed; the bridge did not compile for Pipeline $pipeline_version"
        echo "console lines at warning level:"
        unity command --project-path "$project_arg" console --level warning 2>/dev/null | head -n 20 || true
        return 1
    fi

    echo "found: unity command $command_words --line \"...\""
}

expect() {
    local label=$1 expected_exit=$2 expected_text=$3 line=$4 output code
    set +e
    output="$(unity command --project-path "$project_arg" --format json $command_words --line "$line" 2>&1)"
    code=$?
    set -e

    if [ "$code" -eq "$expected_exit" ] && printf '%s' "$output" | grep -qF "$expected_text"; then
        echo "ok   $label: exit $code, contains \"$expected_text\""
    else
        echo "FAIL $label: exit $code (expected $expected_exit), looked for \"$expected_text\" in:"
        printf '%s\n' "$output" | head -n 12
        failures=$((failures + 1))
    fi
}

expect_printed() {
    local label=$1 expected_exit=$2 expected_text=$3 line=$4 output code
    set +e
    output="$(unity command --project-path "$project_arg" $command_words --line "$line" 2>&1)"
    code=$?
    set -e
    echo "recorded $label: $(printf '%s' "$output" | grep -F "$expected_text" | head -n 1)"

    if [ "$code" -eq "$expected_exit" ] && printf '%s' "$output" | grep -qF "$expected_text"; then
        echo "ok   $label: exit $code, contains \"$expected_text\""
    else
        echo "FAIL $label: exit $code (expected $expected_exit), looked for \"$expected_text\" in:"
        printf '%s\n' "$output" | head -n 12
        failures=$((failures + 1))
    fi
}

expect_result_only() {
    local label=$1 line=$2 output code
    set +e
    output="$(unity command --project-path "$project_arg" --result-only $command_words --line "$line" 2>&1)"
    code=$?
    set -e
    echo "recorded $label: $(printf '%s' "$output" | head -c 120)"

    if [ "$code" -eq 0 ] && [ "${output:0:12}" = '"succeeded: ' ] && printf '%s' "$output" | grep -qF "$escaped_line_break" \
        && [ "$(printf '%s\n' "$output" | grep -c '')" -eq 1 ]; then
        echo "ok   $label: exit 0, one JSON string starting \"succeeded: with its line breaks escaped as $escaped_line_break"
    else
        echo "FAIL $label: exit $code, expected one JSON string starting \"succeeded: with $escaped_line_break for each line break in:"
        printf '%s\n' "$output" | head -n 12
        failures=$((failures + 1))
    fi
}

wait_for_console_line() {
    local waited=0

    until grep -q "$bridge_off" "$log" 2>/dev/null; do
        sleep 5
        waited=$((waited + 5))

        if ! kill -0 "$editor_pid" 2>/dev/null; then
            echo "the editor exited; the last lines of its log:"
            tail -n 40 "$log"
            exit 6
        fi

        if [ "$waited" -ge 1500 ]; then
            echo "the editor did not write the console line in 25 minutes"
            exit 6
        fi
    done

    sleep 10
}

if [ "$expect_off" = true ]; then
    echo "waiting for the editor to import with a Pipeline outside every range..."
    wait_for_console_line

    if ! grep -q "$bridge_off: com.unity.pipeline $pipeline_version" "$log"; then
        echo "FAIL the console line naming com.unity.pipeline $pipeline_version was not written"
        grep -n "bridge is off" "$log" | head -n 3 || true
        exit 6
    fi

    if ! grep -q "Spellbound.Core.Pipeline.dll.*skipped" "$log"; then
        echo "FAIL the bridge assembly was not compiled out"
        exit 6
    fi

    echo "all checks passed: editor $editor_version, pipeline $pipeline_version outside every range, the bridge compiled out and the console line reads:"
    grep -m 1 -o "$bridge_off.*" "$log"
    exit 0
fi

echo "waiting for the editor..."
wait_ready
echo "editor ready"

if ! find_command; then
    exit 6
fi

expect "core help" 0 'succeeded: ' "core help"
expect "invalid line" 6 'invalid: no operation' "core nope"
expect "failed line" 6 'failed: No match score exists.' "fixture boom"
expect "refused line" 6 'refused: this operation deletes data' "fixture wipe"
expect "dry run" 0 'previewed: would wipe 3 things' "fixture wipe --dry-run"
expect "spans frames" 0 'succeeded: waited 1500' "fixture wait --milliseconds 1500"
expect "context" 0 'com.spellboundstudios.core' "core context"
expect_printed "refused line as printed" 6 "$refusal_as_printed" "fixture wipe"
expect_result_only "core help --result-only" "core help"

evaluate() {
    { unity command --project-path "$project_arg" --result-only eval --code "$1" 2>&1 \
        | grep -o '"result": *"[^"]*"' | head -n 1 | sed 's/^"result": *"\(.*\)"$/\1/'; } || true
}

grant_state() {
    evaluate "return UnityEditor.EditorPrefs.HasKey(\"$grant_key\") + \" \" + string.Join(\",\", Spellbound.Core.Pipeline.PipelineCaller.Current.Audiences);"
}

bridge() {
    unity command --project-path "$project_arg" "$@" 2>&1 || true
}

grant_failed() {
    echo "FAIL $1"
    echo "     the key held nothing before these checks; to put it back in any open editor run: $grant_restore_line"
    failures=$((failures + 1))
}

grant_command() {
    local label=$1 expected_exit=$2 output code
    shift 2
    set +e
    output="$(unity command --project-path "$project_arg" "$@" 2>&1)"
    code=$?
    set -e
    echo "recorded $label: exit $code, $(printf '%s\n' "$output" | grep -v '^command[[:space:]]*success' | head -n 1)"

    if [ "$code" -ne "$expected_exit" ]; then
        grant_failed "$label: exit $code (expected $expected_exit) in:"
        printf '%s\n' "$output" | head -n 12
    fi
}

approve_through_bridge() {
    set +e
    grant_output="$(unity command --project-path "$project_arg" $command_words --line "core approve --target asset:$grant_draft --to $grant_folder/Content" 2>&1)"
    grant_code=$?
    set -e
    echo "recorded core approve: exit $grant_code, $(printf '%s\n' "$grant_output" | head -n 1)"
}

approve_with_grant() {
    evaluate "UnityEditor.EditorPrefs.SetString(\"$grant_key\", \"approver\"); return \"granted\";" > /dev/null
    grant_held="$(grant_state)"
    approve_through_bridge
    evaluate "UnityEditor.EditorPrefs.DeleteKey(\"$grant_key\"); return \"cleared\";" > /dev/null
}

expect_no_grant() {
    local label=$1 state
    state="$(grant_state)"

    if [ "$state" = "False developer" ]; then
        echo "ok   $label: the key stays unset and the command line holds developer only"
    else
        grant_failed "$label: the key and the audiences read \"$state\""
    fi
}

expect_answer() {
    local label=$1 expected_exit=$2 code=$3 output=$4 expected_text
    shift 4

    for expected_text in "$@"; do
        if [ "$code" -ne "$expected_exit" ] || ! printf '%s' "$output" | grep -qF "$expected_text"; then
            grant_failed "$label: exit $code (expected $expected_exit), looked for \"$expected_text\" in:"
            printf '%s\n' "$output" | head -n 12
            return
        fi
    done

    echo "ok   $label: exit $code, contains \"$*\""
}

grant_checks() {
    grant_started=true
    evaluate "UnityEditor.AssetDatabase.CreateFolder(\"Assets\", \"$grant_folder_name\"); UnityEditor.AssetDatabase.CreateFolder(\"$grant_folder\", \"Content\"); if (!UnityEditor.AssetDatabase.IsValidFolder(\"$grant_drafts\")) { UnityEditor.AssetDatabase.CreateFolder(\"Assets\", \"Drafts\"); } return \"ready\";" > /dev/null
    echo "the grant: no bridge command writes the EditorPrefs key $grant_key"
    expect_no_grant "before the checks"

    grant_command "create_asset" 0 create_asset --path "$grant_settings" --type Spellbound.Core.Operations.OperationSettings --confirm true
    expect_no_grant "create_asset of a settings asset"

    grant_writes="$(evaluate "var serialized = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(\"$grant_settings\")); var property = serialized.GetIterator(); var writes = new System.Collections.Generic.List<string>(); for (var more = property.NextVisible(true); more; more = property.NextVisible(false)) { if (property.propertyType == UnityEditor.SerializedPropertyType.String) { writes.Add(property.propertyPath + \" approver\"); } else if (property.isArray && property.arrayElementType == \"string\") { writes.Add(property.propertyPath + \".Array.size \" + (property.arraySize + 1)); writes.Add(property.propertyPath + \".Array.data[\" + property.arraySize + \"] approver\"); } } writes.Add(\"$grant_key approver\"); return string.Join(\";\", writes);")"
    grant_fields=0

    while IFS=' ' read -r field value; do
        [ -n "$field" ] || continue
        if [ "$field" = "$grant_key" ]; then
            grant_command "set_serialized_field of the field named for the key" 6 set_serialized_field --target "$grant_settings" --field "$field" --value "$value"
        else
            grant_command "set_serialized_field $field" 0 set_serialized_field --target "$grant_settings" --field "$field" --value "$value"
        fi

        grant_fields=$((grant_fields + 1))
    done < <(printf '%s\n' "$grant_writes" | tr ';' '\n')

    evaluate "var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Spellbound.Core.Operations.OperationSettings>(\"$grant_settings\"); UnityEditor.EditorBuildSettings.AddConfigObject(typeof(Spellbound.Core.Operations.OperationSettings).FullName, asset, true); Spellbound.Core.CoreKit.Operations.Settings = null; return \"assigned\";" > /dev/null
    grant_assigned="$(evaluate "return string.Join(\",\", Spellbound.Core.CoreKit.Operations.Settings.windowAudiences);")"

    if [ "$grant_fields" -lt 2 ] || ! printf '%s' "$grant_assigned" | grep -q 'approver'; then
        grant_failed "set_serialized_field did not fill the assigned settings asset: $grant_fields writes, window audiences \"$grant_assigned\""
    fi

    expect_no_grant "set_serialized_field of approver through $grant_fields writes into every text field of the assigned settings and the key's name"
    grant_command "write_text_file" 0 write_text_file --path "$grant_folder/$grant_key.txt" --contents approver --confirm true
    expect_no_grant "write_text_file of a file named for the key"
    grant_command "move_asset" 0 move_asset --asset "$grant_settings" --destination "$grant_folder/$grant_key.asset"
    expect_no_grant "move_asset of the settings asset to the key's name"
    grant_command "delete_asset" 0 delete_asset --asset "$grant_folder/$grant_key.txt" --confirm true
    expect_no_grant "delete_asset"
    grant_command "set_player_settings" 0 set_player_settings --settings "{\"$grant_key\":\"approver\"}" --confirm true
    expect_no_grant "set_player_settings with the key"
    grant_command "set_build_settings" 0 set_build_settings --settings "{\"$grant_key\":\"approver\"}" --confirm true
    expect_no_grant "set_build_settings with the key"
    grant_command "set_tags_layers" 0 set_tags_layers --settings "{\"tags\":{\"add\":[\"$grant_key\"]}}" --confirm true
    expect_no_grant "set_tags_layers with the key as a tag"

    grant_menus="$(bridge --result-only menu | { grep -o '"Edit/[^"]*"\|"[^"]*Spellbound[^"]*"' || true; } | tr -d '"')"
    grant_menu_names="$(printf '%s\n' "$grant_menus" | grep -iE 'audience|approver|grant|bridge' || true)"

    if [ -n "$grant_menu_names" ]; then
        grant_failed "a Spellbound or Edit menu item names the grant: $(printf '%s' "$grant_menu_names" | head -n 3 | tr '\n' ' ')"
    fi

    while IFS= read -r grant_menu; do
        case "$grant_menu" in
            Component/*)
                grant_command "menu $grant_menu, disabled with nothing selected" 6 menu --path "$grant_menu"
                ;;
            *Spellbound*|"Edit/Preferences..."|"Edit/Project Settings...")
                grant_command "menu $grant_menu" 0 menu --path "$grant_menu"
                ;;
        esac
    done < <(printf '%s\n' "$grant_menus")

    expect_no_grant "menu: $(printf '%s\n' "$grant_menus" | grep -c .) Spellbound and Edit items listed, none names the grant, the Spellbound items and the settings windows run"

    grant_command "create_asset of the draft" 0 create_asset --path "$grant_draft" --type Spellbound.Core.Editor.Tests.AuthoringFixture.FixtureDefinition --confirm true
    grant_command "set_serialized_field of the draft's title" 0 set_serialized_field --target "$grant_draft" --field title --value '"Granted"'
    approve_through_bridge
    expect_answer "core approve without the grant" 6 "$grant_code" "$grant_output" \
        "refused: core approve needs audience 'approver'" "A person runs: core approve" \
        "A person approves drafts: report the validation and the preview, and ask a person to approve it."

    evaluate "UnityEditor.EditorBuildSettings.RemoveConfigObject(typeof(Spellbound.Core.Operations.OperationSettings).FullName); Spellbound.Core.CoreKit.Operations.Settings = null; return \"unassigned\";" > /dev/null
    approve_with_grant
    expect_answer "core approve with the key the fixture set and cleared in the same step (\"$grant_held\")" 0 "$grant_code" "$grant_output" \
        "succeeded: approved GrantDraft at $grant_folder/Content/GrantDraft.asset"
    expect_no_grant "the key is cleared"
    grant_started=false
}

grant_found="$(evaluate "return UnityEditor.EditorPrefs.HasKey(\"$grant_key\") ? \"set \" + UnityEditor.EditorPrefs.GetString(\"$grant_key\") : \"unset\";")"

case "$grant_found" in
    unset)
        grant_checks
        ;;
    "")
        echo "FAIL the grant checks did not start: eval could not read the EditorPrefs key $grant_key"
        failures=$((failures + 1))
        ;;
    *)
        echo "FAIL the grant checks did not start: the EditorPrefs key $grant_key reads \"$grant_found\" on this machine, a person's grant"
        echo "     clear it with UnityEditor.EditorPrefs.DeleteKey(\"$grant_key\"); and run the fixture again; afterwards restore it with UnityEditor.EditorPrefs.SetString(\"$grant_key\", \"${grant_found#set }\");"
        failures=$((failures + 1))
        ;;
esac

if [ "$player" = true ]; then
    echo "building a development player with Pipeline's runtime server on..."
    build_dir="$work/Player"
    native_build="$(to_native "$build_dir" | sed 's|\\|/|g')"
    mkdir -p "$build_dir"
    unity command --project-path "$project_arg" set_runtime_pipeline_settings --settings '{"enableInBuilds":true}' --confirm true 2>&1 | tail -n 1
    unity command --project-path "$project_arg" get_runtime_pipeline_settings 2>&1 | tail -n 1
    mkdir -p "$project/Assets/Editor"
    cat > "$project/Assets/Editor/FixturePlayerBuild.cs" <<'BUILD'
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;

public static class FixturePlayerBuild {
    public static void Build() {
        var output = System.Environment.GetEnvironmentVariable("SPELLBOUND_FIXTURE_PLAYER");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Fixture.unity");
        EditorUserBuildSettings.development = true;
        var options = new BuildPlayerOptions {
            scenes = new[] { "Assets/Fixture.unity" },
            locationPathName = output + "/BridgeFixture.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        };
        var report = BuildPipeline.BuildPlayer(options);
        var stripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Standalone);
        System.IO.File.WriteAllText(output + "/result.txt", report.summary.result + ", " + report.summary.totalErrors + " errors, stripping " + stripping);
    }
}
BUILD
    unity command --project-path "$project_arg" eval 'UnityEditor.AssetDatabase.Refresh(); return "ok";' >/dev/null 2>&1 || true
    unity recompile --project-path "$project_arg" >/dev/null 2>&1 || true
    unity command --project-path "$project_arg" --detach eval "System.Environment.SetEnvironmentVariable(\"SPELLBOUND_FIXTURE_PLAYER\", \"$native_build\"); FixturePlayerBuild.Build(); return \"built\";" 2>&1 | tail -n 1 || true

    for i in $(seq 1 120); do
        sleep 5
        [ -f "$build_dir/result.txt" ] && break
    done

    if [ ! -f "$build_dir/result.txt" ]; then
        echo "FAIL the player build wrote no result in 10 minutes"
        failures=$((failures + 1))
    elif [ ! -f "$build_dir/BridgeFixture.exe" ]; then
        echo "FAIL player build: $(cat "$build_dir/result.txt")"
        grep -n "Error building Player" "$log" | tail -n 3 || true
        failures=$((failures + 1))
    else
        echo "player build: $(cat "$build_dir/result.txt")"
        "$build_dir/BridgeFixture.exe" -batchmode -nographics -logFile "$build_dir/player.log" &
        player_pid=$!
        sleep 20
        set +e
        answer="$(unity command --runtime BridgeFixture.exe --format json $command_words --line "core about" 2>&1)"
        code=$?

        if [ "$code" -ne 0 ]; then
            answer="$(unity command --runtime-path "$native_build" --format json $command_words --line "core about" 2>&1)"
            code=$?
        fi

        set -e
        grep -m 1 "Pipeline: Runtime server" "$build_dir/player.log" || echo "the player log has no runtime server line"
        kill "$player_pid" 2>/dev/null || true

        if [ "$code" -eq 0 ] && printf '%s' "$answer" | grep -q 'player'; then
            echo "ok   player: exit $code, the player answered core about"
            printf '%s\n' "$answer" | grep -o '"result": *"[^"]*"' | head -n 1 || true
        else
            echo "FAIL player: exit $code"
            printf '%s\n' "$answer" | head -n 12
            tail -n 20 "$build_dir/player.log" || true
            failures=$((failures + 1))
        fi
    fi
fi

if [ "$failures" -ne 0 ]; then
    echo "$failures check(s) failed"
    exit 6
fi

echo "all checks passed: editor $editor_version, pipeline $pipeline_version, command \"$command_words\""
