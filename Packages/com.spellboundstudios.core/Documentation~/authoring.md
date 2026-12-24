# The authoring contract, drafts and checks

The authoring contract lets a definition that a designer or an agent authors say what is wrong with it, in one report the inspector, a save and the command line all show the same way. Drafts let new or revised definitions wait in one folder until a person approves them into the project.

The type to reach first is `IAuthoredDefinition`, in `Spellbound.Core.Authoring`, which writes its findings into a `ValidationReport`. The editor side, in `Spellbound.Core.Authoring.Editor`, runs the checks and moves the drafts.

## Make a definition check itself

A definition is a ScriptableObject that implements `IAuthoredDefinition`. `Validate` adds one finding per problem with `Error`, `Warning` or `Information`, each with a code spelled `<package>.<kebab-name>`, a message, the field it is about and, optionally, a hint that says what to do.

```csharp
public sealed class ColorPalette : StableIdAsset, IAuthoredDefinition {
    public Color[] colors = new Color[0];

    public void Validate(ValidationReport report) {
        if (colors.Length == 0) {
            report.Error("mygame.empty-palette", "A palette needs at least one colour.", "colors");
        }
    }
}
```

The editor runs it in the inspector, which shows the report with a Run checks button, when the asset is saved, and through `core validate`.

## Read a report in code

A report knows whether it holds an error. `Summary` counts the findings by severity, and `ToText` writes one finding per line, errors first, code first. The report `core validate` prints adds a status line and a `checks:` line naming what ran.

```csharp
var report = new ValidationReport(palette.name);
palette.Validate(report);

if (report.HasErrors) {
    Log.Error(report.ToText(), palette);
}
```

## Add a check to someone else's definition

Another package adds a check to your type, with no change to it, by implementing `IDefinitionCheck<T>` in its own editor assembly and marking the class `[RegisteredDefinitionCheck(name)]`. Set `RunsWhileEditing` to true for a check fast enough to run while a person types. `PreviewLines` adds lines to the definition's preview.

```csharp
[RegisteredDefinitionCheck("mygame.palette-size")]
public sealed class PaletteSizeCheck : IDefinitionCheck<ColorPalette> {
    public void Check(ColorPalette definition, ValidationReport report) {
        if (definition.colors.Length > 16) {
            report.Warning("mygame.palette-size", "A palette holds at most 16 colours.", "colors");
        }
    }
}
```

A `DefinitionPreviewer<T>` in the same editor assembly draws the summary that `core preview` and the inspector show.

## Validate many definitions at once

`core validate` takes one asset, a folder, a package folder or the drafts folder, or everything when given nothing, and writes the one report. `--timings` adds how long each check took.

```csharp
var validation = CoreKit.Operations.Run("core validate --path Assets/Palettes",
    OperationCaller.Development(), ObservationContext.Discard);
```

## Approve a draft

A draft waits in the drafts folder, Assets/Drafts unless `OperationSettings` names another. `core drafts` lists the drafts with the state of their report. `core approve` moves a draft into the project, keeping its GUID, and needs the audience `approver`; it is refused while the draft has an error finding. `core revise` copies an approved definition back into the drafts folder, and approving the revision writes it over the original.

```csharp
var lead = new OperationCaller("art lead", OperationAudiences.Developer, OperationAudiences.Approver);
var approval = CoreKit.Operations.Run("core approve --target asset:Warm --to Assets/Palettes", lead,
    ObservationContext.Discard);
```

The Unity command line holds `developer` only, unless a person on that machine grants `approver` in the EditorPrefs key "Spellbound.Core.Bridge.Audiences".

## Limits

- `core revise` copies the definition and its owned `StableIdAsset` sub-assets. Each part must have a distinct stable ID. Other sub-assets are refused. A referenced definition stored in another file is revised separately.
- For another file's part, revise its owning definition by path. If the container is not a definition, the output identifies the part without suggesting a revision command. For a package reference, make a project copy with a unique name and point the field to that copy before revising it.
- Revision instructions identify the source part by local file identifier and name. Link to the other definition's original part. Approval refuses Unity references and stable identifiers pointing into another labelled revision, even if it moved outside Drafts. Approving that revision deletes the temporary objects and their identities. For a new part, approve its definition first, then link to the saved part.
- Before deleting a revision, approval checks for incoming links from other labelled revisions and new definitions in the configured drafts folder. Repoint the field to the original, or clear it until the new part is approved. Save the referring file before approving the target. Otherwise discarding the correction could restore a link to a deleted revision. Approval does not save other drafts for you.
- Before approval, Core checks stored fields on every draft part, including additions without `IAuthoredDefinition`. A new draft is checked again at its destination. A destination-only check cannot run there during preview. If it rejects the move, Core returns the file to Drafts. If Unity blocks that return, the refusal names both paths.
- A revision has independent parts. You can rename, reorder and add parts. Approval updates existing parts in place so their Unity references and stable IDs survive. Removing or replacing an original part is refused. To cancel, delete the draft. If the original or one of its parts has unsaved changes, save or revert those changes before revising.
- Duplicating a definition assigns fresh identities. References stored as `StableId` fields that point to parts inside the asset follow their copies. References to other files stay external.
- Row identities are local to the asset that owns the rows. Keep them when copying a definition if other parts refer to them. If your `OnDuplicated` override renews rows, update every link to those rows in the same operation. Core cannot distinguish a row identifier from an unrelated value in another part.
- Approve the main definition. Full validation, draft listing and approval check the owner and each owned part that implements `IAuthoredDefinition`. The report counts the file once.
- Keep the revision's asset labels. They identify the original and record which draft part identities belong to it. Reusing a local file identifier with a new stable identity counts as replacing a part.
- A revision preview runs registered checks on the saved draft. It compares `Validate` errors on temporary copies before and after resolving links. If temporary validation cannot verify redirected references, preview says so. Approval runs all checks on the saved result before deleting the draft. If a link becomes invalid or deletion fails, Core restores the original, clears its cached report and keeps the draft for correction. A failed destination check identifies the part in the surviving draft.
- `core validate --timings` identifies each checked part by name and local file identifier. Editing keeps separate measurements for sibling parts.
- **Run checks** on an owned part refreshes the whole file's report. Editing the owner also checks its authored parts using the Inspector's editing schedule.
- A part's findings show its name and local file identifier. Select that part before clicking a finding to focus its field. **Run checks** and `core validate` also report authored siblings in an ordinary ScriptableObject container. Editing drops carried findings and timings for removed parts.
- A stored key the type no longer has is reported as `core.unknown-key`; a renamed field is authored again under its new name.
- Revision checks stored keys on the original and its parts before copying. If it reports an unknown key, recover the stored value and re-author it under the correct field before saving and retrying.
- While a person edits, the inspector waits until the definition is still, then runs only the checks that run while editing. A check slower than the check budget moves to the save for the rest of the editor session.
- Every path an authoring operation writes is under Assets or Library/Spellbound.
- You can inspect definitions in packages. To revise one, first make a project copy under Assets. Moving an original into a package after creating a revision prevents approval.
- Revision and approval require readable stored fields. Use Force Text serialization and check that the saved file contains each object's section. Changing the project setting alone does not convert existing binary files. Recover any obsolete values before saving. Ordinary validation reports an unavailable serialization mode as information.

## Where the settings live

`OperationSettings`, assigned under Edit > Project Settings > Spellbound, names the drafts folder and sets `stillnessDelayMilliseconds` and `checkBudgetMilliseconds`, the wait and the budget of the inspector's checks.
