# Export the team patient with its skeleton

These scripts prepare the supplied Blender patient for Unity. They apply body-proportion shapes and visibility masks while retaining the existing skeleton and vertex weights. The source `.blend` file is read but never saved or overwritten.

The current source references missing external textures. The export deliberately uses temporary flat materials; it cannot reconstruct the artist's missing images. Retrieve a packed source file before final material work.

## Export

Use Blender in background mode. Replace the Blender executable path with the installed version. The repository path and source file below are the current project locations. `--python-exit-code 1` makes a failed script return a nonzero exit code.

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
$project = 'C:\Users\Antho\My project'
$source = 'C:\Users\Antho\Downloads\VR Fire Tactics (Caucasion Male) (1).blend'
$output = Join-Path $project 'Builds\Patient'
& $blender --background $source --python-exit-code 1 --python "$project\Tools\Patient\export_animation_ready.py" -- --output $output
if ($LASTEXITCODE -ne 0) { throw 'Patient export failed' }
```

The output folder receives `TeamPatient_AnimationReady.glb` and `TeamPatient_AnimationReady.report.json`. Omitting `--output` uses `Builds/Patient` relative to the repository, regardless of the terminal's working directory. No files are automatically copied into Unity's `Assets` folder.

The script disables the armature while evaluating geometry, bakes other enabled modifiers and body-proportion shapes, preserves deform-group indices, restores the armature, and normalizes skin weights. The GLB keeps the strongest four influences per vertex. The report records source/evaluated geometry counts, weight ranges and skeleton information.

## Validate

Use Python 3 (or Blender's bundled Python executable):

```powershell
python "$project\Tools\Patient\validate_animation_glb.py" --folder $output
if ($LASTEXITCODE -ne 0) { throw 'Patient export validation failed' }
```

Validation requires the cleaned GLB and checks eight skinned meshes, one 160-joint skeleton, skin attributes on every primitive and no unbaked proportion morphs. If `TeamPatient.glb` or `TeamPatient_Rigged.glb` also exists in that folder, their geometry counts are printed for comparison. This script targets the supplied teammate model; a different model needs its expected mesh/joint counts reviewed.

After reviewing the export, replace `Assets/EMS/Models/TeamPatient/TeamPatient_AnimationReady.glb` while preserving its existing `.meta` file. Allow the running Editor to import, then use the Editor setup APIs. Do not start a second Editor against an open project. Existing generated mesh copies in `Assets/EMS/GroundDemo/` must also be deliberately refreshed if the source topology changes; keeping an old copied mesh does not update its geometry automatically.

`EMSGroundSetup.Apply()` calls `EMSRigSetup.Install()` to connect the rig. The setup keeps the stable patient root, applies the relaxed supine pose, disables root motion and adds restrained C# motion. Run `EMSRigVerification.Run()` in Play mode and inspect captured front/side views after an import. File validation alone cannot establish good skin deformation or anatomical contact.
