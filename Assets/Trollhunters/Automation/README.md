# Trollhunters automation outputs and limitations

Unity version: **2021.3.38f1** (from `ProjectSettings/ProjectVersion.txt`).

The CI entry point is `TrollhuntersCiAutomation.RunCi`. It validates source OBJ geometry and the texture PNG, creates non-destructive visual-only starter prefabs in `Assets/Trollhunters/Automation/GeneratedPrefabs/`, and builds an Android Addressables catalog/bundle set using the SDK's `DefaultBuildPath` and `ModLoadPath` profile variables. Output is written to `BuildStaging/AddressableAssets/Android/Trollhunters`; the CI artifact is `trollhunters-android-addressables`.

## Required CI setup

- Configure the repository's `UNITY_LICENSE` Actions secret with a valid Unity license accepted by the GameCI Unity builder.
- The Unity build image needs Android Build Support, SDK, NDK, and OpenJDK modules for this editor version.
- Git LFS must contain the actual source assets; the workflow checks out LFS objects and fails if pointer text remains.
- Addressables settings must exist. If they have not been initialized in Unity, open **Window > Asset Management > Addressables > Groups**, create settings, and commit the generated settings files before running CI.

## Important boundaries

- Generated prefabs are visual starters, not finished ThunderRoad Item or Wearable prefabs.
- Armor requires valid geometry, Unity-side humanoid rigging/skinning and the correct Nomad Manikin/armor components.
- Amulet switching currently only changes GameObject visibility. Actual in-game transformations require Nomad SDK interaction/event integration.
- Weapon summoning is not implemented by prefab generation; it requires game-side input/interaction logic supported by the target SDK.
- Addressables output may not be the final Blade & Sorcery mod package. Use the SDK's required packaging/loading format and test in-game.
- CI does not test on Quest 2. A successful CI build is not proof the mod is playable.
