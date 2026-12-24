## [3.5.0] - 2026-12-24

### Features

* **authoring:** preserve owned definition assets through revision and duplication ([#368](https://github.com/Spellbound-Studios/Core/issues/368)) ([d1a07ac](https://github.com/Spellbound-Studios/Core/commit/d1a07ac165433a982a4b7617653c852c210ddeac))

## [3.4.2] - 2026-12-20

### Fixes

* **core:** move Overview into the shared Window/Spellbound folder ([504d23b](https://github.com/Spellbound-Studios/Core/commit/504d23b115c3251ec8df90fbb7074d580a621245))

## [3.4.1] - 2026-12-20

### Fixes

* **operations:** enforce shared group budgets across hosts and registrations ([45f7754](https://github.com/Spellbound-Studios/Core/commit/45f77540fb54801117c451d7dfd472f68efd6d06))

## [3.4.0] - 2026-12-20

### Features

* **operations:** allow operation groups to declare a duration budget ([4a8ba59](https://github.com/Spellbound-Studios/Core/commit/4a8ba59f1ad480e89bf96ac7bebc4e501d76f588))

## [3.3.0] - 2026-12-19

### Features

* **sampling:** support seeded weighted selection with and without replacement ([#363](https://github.com/Spellbound-Studios/Core/issues/363)) ([9b13b80](https://github.com/Spellbound-Studios/Core/commit/9b13b80510b15da7ea27df40df9b66f1b7b78c1e))

## [3.2.0] - 2026-12-17

### Features

* **operations:** a package can keep its operation classes internal and Core still lists their operations ([#362](https://github.com/Spellbound-Studios/Core/issues/362)) ([e822c0f](https://github.com/Spellbound-Studios/Core/commit/e822c0f825008ef2d5fc58b29294c055195f7fa7))

## [3.1.2] - 2026-12-16

### Fixes

* **authoring:** recognize nested Unity metadata and keep draft writes confined to verified targets ([#358](https://github.com/Spellbound-Studios/Core/issues/358)) ([2417df7](https://github.com/Spellbound-Studios/Core/commit/2417df713a5b204d688a91b07e3b759892fd6b7f))

## [3.1.1] - 2026-12-13

### Fixes

* **packing:** the fingerprint covers a section that packs a Dictionary or a HashSet ([#355](https://github.com/Spellbound-Studios/Core/issues/355)) ([55e0869](https://github.com/Spellbound-Studios/Core/commit/55e086916a8a67f6fa70e360134190ed1a78b09a))

## [3.1.0] - 2026-12-13

### Features

* **operations:** listing operations page, the package check is answered and the readme says how ([#354](https://github.com/Spellbound-Studios/Core/issues/354)) ([625bc74](https://github.com/Spellbound-Studios/Core/commit/625bc74046ed0e6480ebfb307547a0aac92f4fbf))

## [3.0.0] - 2026-12-13

### ⚠ BREAKING CHANGES

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed (#341)

### Features

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed ([#341](https://github.com/Spellbound-Studios/Core/issues/341)) ([fd59929](https://github.com/Spellbound-Studios/Core/commit/fd59929d054384a2b2d1566eaff8060c9f4cb54f))

### Fixes

* **registries:** an asset from before 3.0 has its id written to its file on the first open ([#350](https://github.com/Spellbound-Studios/Core/issues/350)) ([2e884c9](https://github.com/Spellbound-Studios/Core/commit/2e884c995f149c1c48b626c65208b2e2d8770439))

## [3.0.0-rc.1] - 2026-12-13

### ⚠ BREAKING CHANGES

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed (#341)

### Features

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed ([#341](https://github.com/Spellbound-Studios/Core/issues/341)) ([fd59929](https://github.com/Spellbound-Studios/Core/commit/fd59929d054384a2b2d1566eaff8060c9f4cb54f))

### Fixes

* **registries:** an asset from before 3.0 has its id written to its file on the first open ([#350](https://github.com/Spellbound-Studios/Core/issues/350)) ([2e884c9](https://github.com/Spellbound-Studios/Core/commit/2e884c995f149c1c48b626c65208b2e2d8770439))

## [3.0.0-beta.2] - 2026-12-13

### Fixes

* **registries:** an asset from before 3.0 has its id written to its file on the first open ([#350](https://github.com/Spellbound-Studios/Core/issues/350)) ([2e884c9](https://github.com/Spellbound-Studios/Core/commit/2e884c995f149c1c48b626c65208b2e2d8770439))

## [3.0.0-beta.1] - 2026-12-13

### ⚠ BREAKING CHANGES

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed (#341)

### Features

* **registries:** one 64-bit StableId for every authored thing, written once and never recomputed ([#341](https://github.com/Spellbound-Studios/Core/issues/341)) ([fd59929](https://github.com/Spellbound-Studios/Core/commit/fd59929d054384a2b2d1566eaff8060c9f4cb54f))

## Unreleased

### Removed

- `Spellbound.Core.Registries.HashedScriptableObject` with its members `HashedScriptableObject.Guid`, `HashedScriptableObject.Hash` and `HashedScriptableObject.OnValidateAsset`; a definition derives from `StableIdAsset` instead.
- `Spellbound.Core.Registries.HashedAssetTools` and its menu Tools > Spellbound > Restamp All Hashed Assets.
- `AssetRegistry<TEntry>.GetHash(string)`, `AssetRegistry<TEntry>.TryGetHash(string, out uint)` and the `uint` forms of `AssetRegistry<TEntry>.Get`, `AssetRegistry<TEntry>.TryGet`, `AssetRegistry<TEntry>.Contains`, `AssetRegistry<TEntry>.GetName` and `AssetRegistry<TEntry>.TryGetName`.
- `package.json` lists no Unity package: `com.unity.entities`, `com.unity.entities.graphics`, `com.unity.mathematics`, `com.unity.burst` and `com.unity.collections` are no longer dependencies, and Core depends on the Unity engine alone.

### Changed

- `AssetRegistry<TEntry>` is keyed by `StableId`: `AssetRegistry<TEntry>.GetId(string)` and `AssetRegistry<TEntry>.TryGetId(string, out StableId)` replace `GetHash` and `TryGetHash`, and `Get`, `TryGet`, `Contains`, `GetName` and `TryGetName` take a `StableId`. It implements `IStableIdRegistry<TEntry>` and is no longer an `IRegistry<TEntry>`.
- `RegistryPacker` writes an `IStableIdEntry` as its 8-byte id where 2.0 wrote a 4-byte hash, so data saved through `RegistryPacker` with 2.0 does not load.
- `Spellbound.Core.Tooling.ImmutableDrawer` moves from the `Spellbound.Core` assembly to the `Spellbound.Core.Editor` assembly in the same namespace, gains `ImmutableDrawer.CreatePropertyGUI(SerializedProperty)` and shows a `StableId` field as 16 hexadecimal digits that can be selected and copied but not edited.

### Added

- `Spellbound.Core.StableIds.StableId`: `StableId.None`, `StableId.Mint()`, `StableId.TryParse(string, out StableId)`, `StableId.Value`, `StableId.IsNone`, `StableId.new(ulong)`, equality, comparison and `ToString()` as 16 upper case hexadecimal digits; `TryParse` takes either case.
- `Spellbound.Core.StableIds.IStableIdEntry` with `IStableIdEntry.Id`.
- `Spellbound.Core.StableIds.StableIdPacker`: `Write(ref Span<byte>, StableId)`, `Read(ref ReadOnlySpan<byte>)` and `TryRead(ref ReadOnlySpan<byte>, out StableId)`, 8 bytes per id.
- `Spellbound.Core.StableIds.StableIdRows`: `EnsureUnique<TRow>` and `TryFindDuplicate<TRow>`.
- `Spellbound.Core.Registries.StableIdAsset`: `StableIdAsset.Id`, `StableIdAsset.Create<TAsset>(StableId)` and the overrides `StableIdAsset.OnValidateAsset()` and `StableIdAsset.OnDuplicated()`; the editor mints an asset's id when it is first saved and gives a duplicate a new id.
- `Spellbound.Core.Registries.IStableIdRegistry<TEntry>` with `All`, `Count`, `Contains(StableId)`, `Get(StableId)` and `TryGet(StableId, out TEntry)`.
- `RegistryPacker.Write(ref Span<byte>, IStableIdEntry)` and `RegistryPacker.Read<TEntry>(ref ReadOnlySpan<byte>, IStableIdRegistry<TEntry>)`.

## [2.0.0] - 2026-12-08

### ⚠ BREAKING CHANGES

* **core:** ViewpointRegistry and a logger ready before its settings arrive (#326)
* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 (#322)
* **core:** the package passes Unity's layout and store rules and takes its technical folder name (#297)
* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements (#294)
* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note (#293)
* **core:** the uGUI console, its output and both prefabs leave the package (#291)
* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) (#233)
* **core:** move the package to Packages/Core
* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console

* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console ([23509f1](https://github.com/Spellbound-Studios/Core/commit/23509f1f901bb6363207552a7d06f4c7b8665f4b))
* **core:** move the package to Packages/Core ([a29c347](https://github.com/Spellbound-Studios/Core/commit/a29c34737c8d63ed3d573c3a9bbe4bd63a2887e9))

### Features

* **core:** assembly listing behind a Unity define, play mode twice without reload (UN8-2, UN8-5, step 16) ([#248](https://github.com/Spellbound-Studios/Core/issues/248)) ([ba640f6](https://github.com/Spellbound-Studios/Core/commit/ba640f603c0eb8acf479eeb570a027d568b11c7f))
* **core:** caller-owned and pooled packing, decode limits, the bit writer and the pure delta (PK, step 20) ([#179](https://github.com/Spellbound-Studios/Core/issues/179)) ([61f9b66](https://github.com/Spellbound-Studios/Core/commit/61f9b6655b929f17dc12f4d02999f52166a7c870))
* **core:** Core adopts the bar, fixture groups unlisted, dry runs write nothing (L3c-1, step 19) ([#234](https://github.com/Spellbound-Studios/Core/issues/234)) ([0f3d4ec](https://github.com/Spellbound-Studios/Core/commit/0f3d4eca9bdf335b76049f8fcf6bbd5370819d2e))
* **core:** core writes and checks its own agent context blocks ([#298](https://github.com/Spellbound-Studios/Core/issues/298)) ([1c09215](https://github.com/Spellbound-Studios/Core/commit/1c092155bb473059512428bd082235a674a43332))
* **core:** operation replay, the target marker, the router seam and TickClock.Ticked ([#253](https://github.com/Spellbound-Studios/Core/issues/253)) ([1325cd2](https://github.com/Spellbound-Studios/Core/commit/1325cd2dca7c0d5831a6d7d1273efd13186f8f50))
* **core:** OperationRun can be created and completed outside Core ([#254](https://github.com/Spellbound-Studios/Core/issues/254)) ([5bd62b7](https://github.com/Spellbound-Studios/Core/commit/5bd62b75993ea223193984373519d2e552fb33ce))
* **core:** operations in Core, the reflection check first (CL1 stories 1 to 10) ([e944426](https://github.com/Spellbound-Studios/Core/commit/e944426d686463b509c03eaff81f84701275ce8a))
* **core:** section attribute, ground vocabulary, reference frame noun and the packing layout description ([1abdead](https://github.com/Spellbound-Studios/Core/commit/1abdead8d21992e1798060cd29ea990cae71a9d1))
* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 ([#322](https://github.com/Spellbound-Studios/Core/issues/322)) ([8653ee3](https://github.com/Spellbound-Studios/Core/commit/8653ee3074503299bc333900fd815f17b7787342))
* **core:** the agent route: the Pipeline bridge, spellbound_run and the shipped agent context (CL2, CL5) ([#116](https://github.com/Spellbound-Studios/Core/issues/116)) ([79b072c](https://github.com/Spellbound-Studios/Core/commit/79b072c143371b414abf1f15cf9f468e64917fd9))
* **core:** the authored-key scan, revise and the banner path (CL4b, step 33) ([#218](https://github.com/Spellbound-Studios/Core/issues/218)) ([8b5fb4c](https://github.com/Spellbound-Studios/Core/commit/8b5fb4c34f4f8ebb1c5b245e4becc9169a54fd1d))
* **core:** the authoring contract, the check seam, drafts and approve (CL4 stories 1 to 9) ([#126](https://github.com/Spellbound-Studios/Core/issues/126)) ([92ba4ed](https://github.com/Spellbound-Studios/Core/commit/92ba4ed927e1abcdca4bf950206f94978d215bd6))
* **core:** the generated operations block names its package without the version ([#150](https://github.com/Spellbound-Studios/Core/issues/150)) ([0b212b2](https://github.com/Spellbound-Studios/Core/commit/0b212b2425c8133036fe736f2d47d8fab21c6c1b))
* **core:** the host checks authority, help reads plainly, duplicates refused, history written out ([#292](https://github.com/Spellbound-Studios/Core/issues/292)) ([4583850](https://github.com/Spellbound-Studios/Core/commit/4583850161915ed9f837519d6aa04e70129c7078))
* **core:** the intent key, the actor, the sequence and the ledger (R1k, step 21) ([#187](https://github.com/Spellbound-Studios/Core/issues/187)) ([8b1cb0d](https://github.com/Spellbound-Studios/Core/commit/8b1cb0d5c852c681e0f84904e19881fcab0aedb2))
* **core:** the look hook, header states and a page header and footer for the editor look (step 15.1) ([#165](https://github.com/Spellbound-Studios/Core/issues/165)) ([fc4d288](https://github.com/Spellbound-Studios/Core/commit/fc4d28887553ea552d5ec10aa6950a77c913d4b5))
* **core:** the observation model and the per-world context, every reporting door takes it (R1a, step 17) ([#171](https://github.com/Spellbound-Studios/Core/issues/171)) ([70f6b4e](https://github.com/Spellbound-Studios/Core/commit/70f6b4e0655993d0581447c1179394f8907eaff4))
* **core:** the package identity, the Spellbound window shell and two inspectors in UI Toolkit (LV2, UI7c) ([#149](https://github.com/Spellbound-Studios/Core/issues/149)) ([18e2120](https://github.com/Spellbound-Studios/Core/commit/18e21203a98744d00f8c809072d973a540e29bfb))
* **core:** the package passes Unity's layout and store rules and takes its technical folder name ([#297](https://github.com/Spellbound-Studios/Core/issues/297)) ([d4f07e2](https://github.com/Spellbound-Studios/Core/commit/d4f07e2fbcd3a1627063eacd16ed8d5e86aef5d1))
* **core:** the review fixes of steps 13 and 14 (Core[#151](https://github.com/Spellbound-Studios/Core/issues/151) to [#155](https://github.com/Spellbound-Studios/Core/issues/155)) ([#158](https://github.com/Spellbound-Studios/Core/issues/158)) ([c90f77f](https://github.com/Spellbound-Studios/Core/commit/c90f77fd326be88ec492f74f1ca4eb1bfb63b141))
* **core:** the simulation vocabulary, the editor controls and the Unity ledger (R0, UI7a, UN1a) ([#144](https://github.com/Spellbound-Studios/Core/issues/144)) ([9e7fc0c](https://github.com/Spellbound-Studios/Core/commit/9e7fc0cddf12bffed400d0312e5497ddcb44a257))
* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note ([#293](https://github.com/Spellbound-Studios/Core/issues/293)) ([9e78661](https://github.com/Spellbound-Studios/Core/commit/9e7866160c8dcd75d6c3ed88d13cd8698ea821ae))
* **core:** the uGUI console, its output and both prefabs leave the package ([#291](https://github.com/Spellbound-Studios/Core/issues/291)) ([2a159c3](https://github.com/Spellbound-Studios/Core/commit/2a159c3cfa4a99b3ab797d537849d628b992de17))
* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements ([#294](https://github.com/Spellbound-Studios/Core/issues/294)) ([4629c46](https://github.com/Spellbound-Studios/Core/commit/4629c46af8085253cd6fb6c0f198358a8aa89d4f))
* **core:** ViewpointRegistry and a logger ready before its settings arrive ([#326](https://github.com/Spellbound-Studios/Core/issues/326)) ([537dde8](https://github.com/Spellbound-Studios/Core/commit/537dde81c14713ffe3777d98259e447a377b3fc3))
* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) ([#233](https://github.com/Spellbound-Studios/Core/issues/233)) ([ec06b16](https://github.com/Spellbound-Studios/Core/commit/ec06b16f9eb453c69bb9eb6f76dff984f42d28dd))
* **observations:** guards, flight recorder, settings checks, native queue and measurements (R1b) ([#251](https://github.com/Spellbound-Studios/Core/issues/251)) ([0ea31e5](https://github.com/Spellbound-Studios/Core/commit/0ea31e5a60d712a023f09a0d1be9fdf6d9d824cc))

### Fixes

* **core:** every static resets on a play session and the tests run with domain reload off ([#295](https://github.com/Spellbound-Studios/Core/issues/295)) ([ef80e57](https://github.com/Spellbound-Studios/Core/commit/ef80e5756a81e452311e66e6ee64d67dbbe5f75f))
* **core:** the bridge under Pipeline 0.10 reports into a world, a dry run that cannot preview is refused (FX1) ([#225](https://github.com/Spellbound-Studios/Core/issues/225)) ([63265e2](https://github.com/Spellbound-Studios/Core/commit/63265e2d3adfabf369d256e11d6aa71f0c571e11))
* **core:** the package passes the structure check and reads as a package ([#288](https://github.com/Spellbound-Studios/Core/issues/288)) ([e8fc4c7](https://github.com/Spellbound-Studios/Core/commit/e8fc4c77dfadb1d4d5067148029b44cbd885d111))
* **core:** the repository says how to report a vulnerability ([#287](https://github.com/Spellbound-Studios/Core/issues/287)) ([16b2733](https://github.com/Spellbound-Studios/Core/commit/16b273337e97a172049b8b12edfa9d09d6368377))
* **rules:** studio rules replaces the line ([#290](https://github.com/Spellbound-Studios/Core/issues/290)) ([f3597e3](https://github.com/Spellbound-Studios/Core/commit/f3597e3b04e27c3ace2541c5801bb10e402aabdb))

## [2.0.0-rc.1] - 2026-12-08

### ⚠ BREAKING CHANGES

* **core:** ViewpointRegistry and a logger ready before its settings arrive (#326)
* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 (#322)
* **core:** the package passes Unity's layout and store rules and takes its technical folder name (#297)
* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements (#294)
* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note (#293)
* **core:** the uGUI console, its output and both prefabs leave the package (#291)
* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) (#233)
* **core:** move the package to Packages/Core
* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console

* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console ([23509f1](https://github.com/Spellbound-Studios/Core/commit/23509f1f901bb6363207552a7d06f4c7b8665f4b))
* **core:** move the package to Packages/Core ([a29c347](https://github.com/Spellbound-Studios/Core/commit/a29c34737c8d63ed3d573c3a9bbe4bd63a2887e9))

### Features

* **core:** assembly listing behind a Unity define, play mode twice without reload (UN8-2, UN8-5, step 16) ([#248](https://github.com/Spellbound-Studios/Core/issues/248)) ([ba640f6](https://github.com/Spellbound-Studios/Core/commit/ba640f603c0eb8acf479eeb570a027d568b11c7f))
* **core:** caller-owned and pooled packing, decode limits, the bit writer and the pure delta (PK, step 20) ([#179](https://github.com/Spellbound-Studios/Core/issues/179)) ([61f9b66](https://github.com/Spellbound-Studios/Core/commit/61f9b6655b929f17dc12f4d02999f52166a7c870))
* **core:** Core adopts the bar, fixture groups unlisted, dry runs write nothing (L3c-1, step 19) ([#234](https://github.com/Spellbound-Studios/Core/issues/234)) ([0f3d4ec](https://github.com/Spellbound-Studios/Core/commit/0f3d4eca9bdf335b76049f8fcf6bbd5370819d2e))
* **core:** core writes and checks its own agent context blocks ([#298](https://github.com/Spellbound-Studios/Core/issues/298)) ([1c09215](https://github.com/Spellbound-Studios/Core/commit/1c092155bb473059512428bd082235a674a43332))
* **core:** operation replay, the target marker, the router seam and TickClock.Ticked ([#253](https://github.com/Spellbound-Studios/Core/issues/253)) ([1325cd2](https://github.com/Spellbound-Studios/Core/commit/1325cd2dca7c0d5831a6d7d1273efd13186f8f50))
* **core:** OperationRun can be created and completed outside Core ([#254](https://github.com/Spellbound-Studios/Core/issues/254)) ([5bd62b7](https://github.com/Spellbound-Studios/Core/commit/5bd62b75993ea223193984373519d2e552fb33ce))
* **core:** operations in Core, the reflection check first (CL1 stories 1 to 10) ([e944426](https://github.com/Spellbound-Studios/Core/commit/e944426d686463b509c03eaff81f84701275ce8a))
* **core:** section attribute, ground vocabulary, reference frame noun and the packing layout description ([1abdead](https://github.com/Spellbound-Studios/Core/commit/1abdead8d21992e1798060cd29ea990cae71a9d1))
* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 ([#322](https://github.com/Spellbound-Studios/Core/issues/322)) ([8653ee3](https://github.com/Spellbound-Studios/Core/commit/8653ee3074503299bc333900fd815f17b7787342))
* **core:** the agent route: the Pipeline bridge, spellbound_run and the shipped agent context (CL2, CL5) ([#116](https://github.com/Spellbound-Studios/Core/issues/116)) ([79b072c](https://github.com/Spellbound-Studios/Core/commit/79b072c143371b414abf1f15cf9f468e64917fd9))
* **core:** the authored-key scan, revise and the banner path (CL4b, step 33) ([#218](https://github.com/Spellbound-Studios/Core/issues/218)) ([8b5fb4c](https://github.com/Spellbound-Studios/Core/commit/8b5fb4c34f4f8ebb1c5b245e4becc9169a54fd1d))
* **core:** the authoring contract, the check seam, drafts and approve (CL4 stories 1 to 9) ([#126](https://github.com/Spellbound-Studios/Core/issues/126)) ([92ba4ed](https://github.com/Spellbound-Studios/Core/commit/92ba4ed927e1abcdca4bf950206f94978d215bd6))
* **core:** the generated operations block names its package without the version ([#150](https://github.com/Spellbound-Studios/Core/issues/150)) ([0b212b2](https://github.com/Spellbound-Studios/Core/commit/0b212b2425c8133036fe736f2d47d8fab21c6c1b))
* **core:** the host checks authority, help reads plainly, duplicates refused, history written out ([#292](https://github.com/Spellbound-Studios/Core/issues/292)) ([4583850](https://github.com/Spellbound-Studios/Core/commit/4583850161915ed9f837519d6aa04e70129c7078))
* **core:** the intent key, the actor, the sequence and the ledger (R1k, step 21) ([#187](https://github.com/Spellbound-Studios/Core/issues/187)) ([8b1cb0d](https://github.com/Spellbound-Studios/Core/commit/8b1cb0d5c852c681e0f84904e19881fcab0aedb2))
* **core:** the look hook, header states and a page header and footer for the editor look (step 15.1) ([#165](https://github.com/Spellbound-Studios/Core/issues/165)) ([fc4d288](https://github.com/Spellbound-Studios/Core/commit/fc4d28887553ea552d5ec10aa6950a77c913d4b5))
* **core:** the observation model and the per-world context, every reporting door takes it (R1a, step 17) ([#171](https://github.com/Spellbound-Studios/Core/issues/171)) ([70f6b4e](https://github.com/Spellbound-Studios/Core/commit/70f6b4e0655993d0581447c1179394f8907eaff4))
* **core:** the package identity, the Spellbound window shell and two inspectors in UI Toolkit (LV2, UI7c) ([#149](https://github.com/Spellbound-Studios/Core/issues/149)) ([18e2120](https://github.com/Spellbound-Studios/Core/commit/18e21203a98744d00f8c809072d973a540e29bfb))
* **core:** the package passes Unity's layout and store rules and takes its technical folder name ([#297](https://github.com/Spellbound-Studios/Core/issues/297)) ([d4f07e2](https://github.com/Spellbound-Studios/Core/commit/d4f07e2fbcd3a1627063eacd16ed8d5e86aef5d1))
* **core:** the review fixes of steps 13 and 14 (Core[#151](https://github.com/Spellbound-Studios/Core/issues/151) to [#155](https://github.com/Spellbound-Studios/Core/issues/155)) ([#158](https://github.com/Spellbound-Studios/Core/issues/158)) ([c90f77f](https://github.com/Spellbound-Studios/Core/commit/c90f77fd326be88ec492f74f1ca4eb1bfb63b141))
* **core:** the simulation vocabulary, the editor controls and the Unity ledger (R0, UI7a, UN1a) ([#144](https://github.com/Spellbound-Studios/Core/issues/144)) ([9e7fc0c](https://github.com/Spellbound-Studios/Core/commit/9e7fc0cddf12bffed400d0312e5497ddcb44a257))
* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note ([#293](https://github.com/Spellbound-Studios/Core/issues/293)) ([9e78661](https://github.com/Spellbound-Studios/Core/commit/9e7866160c8dcd75d6c3ed88d13cd8698ea821ae))
* **core:** the uGUI console, its output and both prefabs leave the package ([#291](https://github.com/Spellbound-Studios/Core/issues/291)) ([2a159c3](https://github.com/Spellbound-Studios/Core/commit/2a159c3cfa4a99b3ab797d537849d628b992de17))
* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements ([#294](https://github.com/Spellbound-Studios/Core/issues/294)) ([4629c46](https://github.com/Spellbound-Studios/Core/commit/4629c46af8085253cd6fb6c0f198358a8aa89d4f))
* **core:** ViewpointRegistry and a logger ready before its settings arrive ([#326](https://github.com/Spellbound-Studios/Core/issues/326)) ([537dde8](https://github.com/Spellbound-Studios/Core/commit/537dde81c14713ffe3777d98259e447a377b3fc3))
* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) ([#233](https://github.com/Spellbound-Studios/Core/issues/233)) ([ec06b16](https://github.com/Spellbound-Studios/Core/commit/ec06b16f9eb453c69bb9eb6f76dff984f42d28dd))
* **observations:** guards, flight recorder, settings checks, native queue and measurements (R1b) ([#251](https://github.com/Spellbound-Studios/Core/issues/251)) ([0ea31e5](https://github.com/Spellbound-Studios/Core/commit/0ea31e5a60d712a023f09a0d1be9fdf6d9d824cc))

### Fixes

* **core:** every static resets on a play session and the tests run with domain reload off ([#295](https://github.com/Spellbound-Studios/Core/issues/295)) ([ef80e57](https://github.com/Spellbound-Studios/Core/commit/ef80e5756a81e452311e66e6ee64d67dbbe5f75f))
* **core:** the bridge under Pipeline 0.10 reports into a world, a dry run that cannot preview is refused (FX1) ([#225](https://github.com/Spellbound-Studios/Core/issues/225)) ([63265e2](https://github.com/Spellbound-Studios/Core/commit/63265e2d3adfabf369d256e11d6aa71f0c571e11))
* **core:** the package passes the structure check and reads as a package ([#288](https://github.com/Spellbound-Studios/Core/issues/288)) ([e8fc4c7](https://github.com/Spellbound-Studios/Core/commit/e8fc4c77dfadb1d4d5067148029b44cbd885d111))
* **core:** the repository says how to report a vulnerability ([#287](https://github.com/Spellbound-Studios/Core/issues/287)) ([16b2733](https://github.com/Spellbound-Studios/Core/commit/16b273337e97a172049b8b12edfa9d09d6368377))
* **rules:** studio rules replaces the line ([#290](https://github.com/Spellbound-Studios/Core/issues/290)) ([f3597e3](https://github.com/Spellbound-Studios/Core/commit/f3597e3b04e27c3ace2541c5801bb10e402aabdb))

## [2.0.0-beta.13] - 2026-12-08

### ⚠ BREAKING CHANGES

* **core:** ViewpointRegistry and a logger ready before its settings arrive (#326)

### Features

* **core:** ViewpointRegistry and a logger ready before its settings arrive ([#326](https://github.com/Spellbound-Studios/Core/issues/326)) ([537dde8](https://github.com/Spellbound-Studios/Core/commit/537dde81c14713ffe3777d98259e447a377b3fc3))

### Changed

- The viewpoint registry type `Viewpoints` is now `ViewpointRegistry` in the same namespace `Spellbound.Core.Viewpoints`; its members `Viewpoints.Add`, `Viewpoints.Move`, `Viewpoints.Update`, `Viewpoints.Remove`, `Viewpoints.Read`, `Viewpoints.All`, `Viewpoints.Count`, `Viewpoints.DefaultCapacity`, `Viewpoints.Added`, `Viewpoints.Moved`, `Viewpoints.Removed` and both constructors `Viewpoints.new` are unchanged on `ViewpointRegistry`.
- Core's logger is ready from the first moment: with no sink registered and no log settings applied, `Log` writes Warning and Error lines to Unity's console and drops lower levels; the three settings and registry notices (SettingsLookup, AssetRegistry, UnlistedDefinitionsBuildStep) now go through `Log.Emit` at Warning and their rule C4 waiver is removed. With no log settings assigned, the console sink registered at start now filters at Warning, where it filtered at Error, so the two defaults agree.

## [2.0.0-beta.12] - 2026-12-08

### ⚠ BREAKING CHANGES

* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 (#322)

### Features

* **core:** settings lookup, operations page, participant id, exact ledgers and packing for 2.0 ([#322](https://github.com/Spellbound-Studios/Core/issues/322)) ([8653ee3](https://github.com/Spellbound-Studios/Core/commit/8653ee3074503299bc333900fd815f17b7787342))

### Added

- `CoreKit.Settings`: `Get<T>()`, `TryGet<T>(out T)`, `Override<T>(T)` and the event `Changed`.
- `CoreKit.Packing`: `Fingerprint(Type)`, `Fingerprint(Type, out bool)` and `FromBytes<T>(ReadOnlySpan<byte>, in PackingLimits)`.
- `SettingsAsset`, the base of every settings asset.
- `SettingsManifest`, the asset a player build carries its assigned settings assets in.
- `RegistryEntries<TEntry>`: `Entries` and `Excluded`.
- `AssetRegistry<TEntry>`: its constructor, `FromEntriesAsset<TEntries>(nameSelector, validateEntry)` and `Dispose`.
- `PoolExtensions.Prewarm<T>(IObjectPool<T>, int)`.
- `ParticipantId`: `Value`, `None`, `IsNone`, its constructor, equality and `ToString`.
- `IntentLedger`: `Rejoin(participant)` and `NextSequence(participant)`.
- `ObservationReport`: `Accepted`, `Discarded` and `WorldClosed`.
- `ObservationContextKind`: `World`, `Editor` and `Discard`; `ObservationContext.Kind`.
- `CoreObservations.LogDroppedLines`.
- `LedgerVerdict.Decided`.
- `LedgerSources`: `Package(InstalledPackageDescription, ICollection<string>)` and `SourceNames(InstalledPackageDescription)`.
- `DefinitionBanner`: its constructor, `Asset` and `AssetPath`.
- `DefinitionInspectorBanner.InspectedAsset(EditorWindow)`.
- `PayloadLimitException`: its constructor, `PayloadType` and `MaximumPayloadBytes`.
- `PackedLayoutFingerprint`: `Of(Type)` and `Of(Type, out bool)`.
- `TypeNames.Readable(Type)`.
- `Packer`: `EnsureRoom(ref Span<byte>, int)` and the overloads taking `in PackingLimits` of `FromBytes<T>`, `TryUnpack<T>`, `UnpackListFromBytes<T>`, `UnpackArrayFromBytes<T>`, `TrySmartUnpack<T>` and `SmartListFromBytes<T>`; `SmartPackerExtensions.SmartUnpack(byte[], in PackingLimits)`.
- `OperationsPage`, the Spellbound window's Operations page.
- `OperationLineFormatter.Format(operation, values, parsers, confirmed, dryRun)`.
- `IArgumentFormatter.Format(object)`.
- `OperationSettings`: `windowAudiences` and `Validate(ValidationReport)`.
- `OperationDescription.CanPreview`.
- `PipelineCaller.GrantKey`.
- `ContextInstaller`: `InstalledCoreVersion()` and `Review(projectRoot)`.
- `LogBootstrap`: `LogFilePath`, `ProcessName`, `RegisterEditModeSink(ILogSink)` and `UnregisterEditModeSink(ILogSink)`.
- `LogConfig`: `processName`, `fileQueueLimit`, `maximumFileBytes` and `Validate(ValidationReport)`.
- `RecordedLogEntry.World`.
- `Log.Verbose`, `Debug`, `Info`, `Warn`, `Error` and `Emit`, each in a form taking an `ObservationContext` first.
- `EditorLookSettings.Validate(ValidationReport)`.

### Changed

- `LogConfig` is a settings asset: it derives from `SettingsAsset` and is assigned under Project Settings > Spellbound, in any folder under any name. A player build carries each assigned settings asset in the new `SettingsManifest`, which Core's build step makes for that build, preloads with each asset listed under its settings type, and deletes afterwards. A `LogConfig` file in a `Resources` folder is no longer read. The logger reads the assigned asset through `CoreKit.Settings` once assemblies and preloaded assets are loaded, where it started at subsystem registration, and in edit mode, and takes a newly assigned asset's levels at once. With none assigned, the log runs at Error to the Unity console and one console line reads "No log settings assigned. Using defaults. Assign one under Project Settings > Spellbound.", naming the one log settings asset under Assets in the editor when there is exactly one. `LogConfig`'s members `globalLevel`, `captureUnityLog` and `sinks` and its Create menu are unchanged.
- Reason names are kept across play sessions, so a receipt made from a static reason keeps its name. An intent receipt is exactly eight bytes, a reason id and a count: `IntentReceipt`'s field `Reason` is replaced by the field `ReasonId` (the reason's `uint` id), and `IntentReceipt.Reason` is now a read-only property that finds the reason's name from that id. `IntentReceipt.new(ObservationReason, uint)`, `Count`, `Equals`, `GetHashCode`, `ToString`, `None`, `op_Equality` and `op_Inequality` are unchanged.
- `IntentLedger.Bytes` and the gauge `core.intent.ledger_bytes` are the bytes the intent windows' arrays hold, the free windows kept for reuse included, with an entry size measured from the receipt; they no longer count the actors held times the window size times twelve.
- A report to a closed observation world returns a refusal and logs one line, the first report after the world closed only; later reports return the same refusal without a line. `Counter.Add` (all four forms), `Occurrence.Record` (all three forms), `Gauge.Set` and `Cost.Record` now return the new `ObservationReport` (`Accepted`, `Discarded` or `WorldClosed`) where they returned nothing, `NativeObservationQueue.Drain` counts only the entries the world took, and `Guard.Check` in a closed world writes no guard state and answers `Hold`.
- An observation context has a kind, the new `ObservationContext.Kind` of the new `ObservationContextKind` (`World`, `Editor` or `Discard`); `ObservationContext.IsDiscard` is unchanged. The definition banner's context is an editor context: `ObservationContexts.All`, the "Live worlds:" line and the one-world default of `core observations` no longer count it, and `core observations --world` still reaches it when it names the context exactly.
- The Unity ledger has the verdict `Decided`, the new `LedgerVerdict.Decided`, for a move decided and not yet made; a Decided row's type is checked like a Moved row's type. Rows under a table header the check does not recognise fail the check, naming the file, the header's line and the expected header. A Decided row whose type sits in an assembly not loaded here is always wrong. A Moved row whose type sits in an assembly not loaded here is wrong unless its Evidence holds an entry that reads "now lives at" followed by a type that resolves here, such as ``now lives at `Spellbound.Core.Logging.Editor.LogSettingsInspector` ``.
- `core unity-ledger --package <id>` checks one installed package's ledger alone, fails a package with no Ledger section and refuses a name that is not a Spellbound package installed here. `LedgerOperations.UnityLedger` takes the new parameter `package`; `LedgerSources.Package(InstalledPackageDescription, ICollection<string>)` and `LedgerSources.SourceNames(InstalledPackageDescription)` are new.
- Viewers are viewpoints. The namespace `Spellbound.Core.Viewers` is now `Spellbound.Core.Viewpoints`, `Viewer` is now `Viewpoint`, `ViewerId` is now `ViewpointId`, `ViewerRegistry` is now `Viewpoints` and `ViewerHandler` is now `ViewpointHandler`. `Viewer`'s members `Viewer.CollisionRadius`, `Viewer.DetailRadius`, `Viewer.Id`, `Viewer.Position` and `Viewer.new` are unchanged on `Viewpoint`. `ViewerId`'s members `ViewerId.Equals`, `ViewerId.GetHashCode`, `ViewerId.IsNone`, `ViewerId.None`, `ViewerId.ToString`, `ViewerId.Value`, `ViewerId.new`, `ViewerId.op_Equality` and `ViewerId.op_Inequality` are unchanged on `ViewpointId`. `ViewerHandler`'s member `ViewerHandler.Invoke` is unchanged on `ViewpointHandler`. `ViewerRegistry`'s members `ViewerRegistry.Add`, `ViewerRegistry.Added`, `ViewerRegistry.Count`, `ViewerRegistry.DefaultCapacity`, `ViewerRegistry.Move`, `ViewerRegistry.Moved`, `ViewerRegistry.Read`, `ViewerRegistry.Remove`, `ViewerRegistry.Removed`, `ViewerRegistry.Update`, `ViewerRegistry.Viewers` and `ViewerRegistry.new` are unchanged on `Viewpoints`, except that `Viewers` is now `All`. In WorldObjects, `Runtime/Worlds/WorldInstance.cs`, `Runtime/Worlds/WorldReader.cs`, `Runtime/Worlds/IWorldReader.cs` and `Runtime/Collision/AwakePass.cs` change; in Networking, `Runtime/PurrNet/Regions/RegionStreamer.cs` and `Runtime/PurrNet/WorldNetworkingServices.cs` change.
- A definition check over a type that does not implement `IAuthoredDefinition` is refused when it registers: `DefinitionCheckDescription.From` and the `DefinitionCheckDescription` constructor throw an `ArgumentException` reading "A check for ColorPalette is refused: a check runs over a type that implements IAuthoredDefinition, and ColorPalette does not." and the check registry does not list it.
- `OperationSettings` and `EditorLookSettings` implement `IAuthoredDefinition`, so `core validate`, the authored-key scan and the definition banner check them like any authored definition; an `OperationSettings` whose `maximumLineLength` is under 1 is an error at `maximumLineLength`, and one whose `draftsFolder` is outside Assets is an error at `draftsFolder`. `OperationSettings.Validate` and `EditorLookSettings.Validate` are new. `LogConfig` joins the contract too, with `LogConfig.Validate`.
- The authored-key scan reads Unity's own serialized keys `serializedVersion`, `m_Bits` and `Hash` as known beneath a field whose type comes from a Unity engine assembly, so a layer mask, a colour, a gradient, a curve, a rect or a hash scans with no false finding; beneath a game's own serializable class they stay unknown keys.
- The definition banner reads the asset its own Inspector shows, a locked Inspector included, follows that asset when it is moved, approved or renamed, and refreshes only for that asset; its fold line folds and unfolds the finding list, each finding row reads "at <field>", and clicking the row selects that field in the Inspector, unfolding the lists and foldouts above it. When the Inspector's editor tracker cannot be read, the banner shows the selected asset and logs one warning a session naming the Unity version. `DefinitionInspectorBanner.Build` is removed; use `new DefinitionBanner(asset)`, whose public members are its constructor, `DefinitionBanner.Asset` and `DefinitionBanner.AssetPath`. `DefinitionInspectorBanner.InspectedAsset` is new. `PackageIdentityInspector` draws its faults through the definition banner and builds no report of its own: `PackageIdentityInspector.ReportName` and `PackageIdentityInspector.ReportClassName` are removed; the faults show in the banner named `DefinitionInspectorBanner.ElementName`.
- Packing grows its buffer without throwing: every `Packer` write checks the room left and moves the pack into a larger rented array before it writes, so a payload larger than the starting buffer packs each item once and gives the same bytes from any starting size. `Packer.EnsureRoom(ref buffer, byteCount)` is new, for a packer that writes into the span directly. A span kept from earlier bytes is stale once a write grows the buffer: its writes no longer reach the payload, and it never points into an array returned to the pool, because every outgrown array is kept until the pack finishes. So a reserved length slot filled in after its block, or a block measured by the span's length before and after, is broken once the payload grows past the starting buffer; pack the block with a nested `Packer.ToBytes` or `Packer.BuildPayload` and write it with `Packer.WriteBytes`, which writes its length first. The starting buffer and every grown array are cleared before use, so a stale write leaves zeros, never an earlier payload's bytes. A packer that writes into the span directly, with `CopyTo`, an encoder or an index, calls `Packer.EnsureRoom(ref buffer, byteCount)` before it writes; without it, a write past the end throws inside the pack, which catches it and restarts the whole pack in a rented array of twice the size, once per growth, as before. `Packer.TryPack` never grows: it answers false when the destination is short, even inside a growing pack. A primitive write into a span too short for it, outside a growing pack, throws `ArgumentOutOfRangeException` where it threw `IndexOutOfRangeException`.
- A payload over its largest allowed size throws the new `PayloadLimitException`, with `PayloadType` and `MaximumPayloadBytes` and the message "List<InventoryStack> is over the largest allowed payload of 4100 bytes", in place of `InvalidOperationException`. Every pack that knows its payload names that type (`SmartPack` names the packer's own type, and a value packed through an interface or an abstract type names its own type); only the raw `PackWriter` overloads of `BuildPayload` and `PackPooled` name `PackWriter`. Every unpack entry refuses bytes over the limit the same way, the `Try` entries included, which throw `PayloadLimitException` rather than answer false, and takes the limits as a new last argument, applying `PackingLimits.Default` without it: `Packer.FromBytes<T>`, `TryUnpack<T>`, `UnpackListFromBytes<T>`, `UnpackArrayFromBytes<T>`, `TrySmartUnpack<T>`, `SmartListFromBytes<T>` and `SmartUnpack`.
- `PooledPackedBytes` is now a readonly struct over the rented array and its length, so a pooled pack allocates nothing after warm-up; its members `Array`, `Length`, `Bytes` and `Dispose` are unchanged. Dispose it once: disposing it, or a copy of it, a second time returns the array to the pool a second time.
- `PayloadDelta.LargestDeltaBytes(length)` is the bytes that can change plus the fixed header, 1,206 for 1,200 where it was 2,406, and `PayloadDelta.Pack` keeps every delta within it.
- `PackedLayoutFingerprint.Of(type)` is new: one fingerprint over a layout's field types, element types, field order and packing encoding, never its field names, so a rename keeps it and a change to the bytes does not. `PackedLayoutFingerprint.Of(type, out coversEncoding)` is new beside it: `coversEncoding` is false when no sample of the type could be built and packed, and the fingerprint then covers the shape alone, so two layouts that differ only in how they pack share it. Persistence, and any store that keys saved bytes by the fingerprint, refuses a fingerprint whose `coversEncoding` is false.
- `OperationSettings` is a settings asset assigned under Project Settings > Spellbound: `OperationSettings.Load()` reads the assigned asset through `CoreKit.Settings`, and with none assigned it returns one kept default with the class's own values. An asset named OperationSettings in a Resources folder is no longer read. `OperationSettings.ResourceName` is removed; use `OperationSettings.AssetName`.
- Core has one participant id, the new `ParticipantId` in `Spellbound.Core.Participants`, an opaque value over one `ulong` that is never a connection or a platform type, with `ParticipantId.None` and `ParticipantId.IsNone`. The intent ledger and its keys take it where they took `IntentActor` and call it the participant: `IntentKey.Actor` is removed; use `IntentKey.Participant`. `IntentSequence.Actor` is removed; use `IntentSequence.Participant`. `IntentLedger.ActorCount` is removed; use `IntentLedger.ParticipantCount`. `IntentKey.new(ParticipantId, uint)`, `IntentSequence.new(ParticipantId)`, `IntentSequence.new(ParticipantId, uint)`, `IntentLedger.Depart(ParticipantId, Tick)`, `IntentLedger.Return(ParticipantId)` and `CoreKit.Intents.Sequence(ParticipantId)` take the participant; the stored layout of `Spellbound.Core.Intents.IntentKey` packs the same twelve bytes. `OperationCaller.Participant` is new and is `ParticipantId.None` unless the caller is made with the new `OperationCaller.new(string, ParticipantId, params string[])`: a networking integration passes the sender's `ParticipantId` there, and only the console and the Pipeline bridge pass none.
- A participant that rejoins and counts from 1 again is neither refused as stale nor answered as a repeat: the game calls the new `IntentLedger.Rejoin(ParticipantId)` when a reconnecting client says it counts from 1 (the networking integration decides when), before that participant's first key after the reconnect; keys that arrive before the call are judged against the old window. A second call before any key is recorded changes nothing. `Rejoin` ends the departure as `Return` does, so `Expire` never drops a rejoined participant's window. The first key recorded after it, whatever its sequence, is `Unseen` and starts the participant's window again; the mark ends with that record or when `Expire` drops the window. A departure alone restarts nothing, so a stray old key after it is `Applied` as before. The new `IntentLedger.NextSequence(ParticipantId)` answers the highest sequence applied plus one, or 1 for a participant the ledger holds no window for, so a returning game can continue from it instead. `Record` refuses a key at `uint.MaxValue`, which an `IntentSequence` never issues.
- A registry takes its entries from a list, never from a folder: `ResourceRegistry<TEntry>` is now `AssetRegistry<TEntry>`, built from a function that returns the entries, and no registry calls `Resources.LoadAll`. The new `RegistryEntries<TEntry>` is a settings asset holding one registry type's entries, assigned under Project Settings > Spellbound; its inspector's Refresh button lists every definition of the entry type under Assets, leaving out Assets/Samples, packages and the definitions whose asset paths the entries asset's new `RegistryEntries.Excluded` list holds (paths, not references, so an excluded definition is never packed into a player), and a build logs one warning naming each definition that no assigned entries asset lists or excludes. `AssetRegistry.FromEntriesAsset<TEntries>(nameSelector, validateEntry)` reads the assigned entries asset through `CoreKit.Settings` and reloads when that asset arrives or changes; with none assigned the registry is empty and logs one warning. `AssetRegistry.Dispose` stops a registry built from an entries asset from following the assigned asset. `ResourceRegistry`'s members `ResourceRegistry.All`, `ResourceRegistry.Contains`, `ResourceRegistry.Count`, `ResourceRegistry.EnsureLoaded`, `ResourceRegistry.Get`, `ResourceRegistry.GetHash`, `ResourceRegistry.GetName`, `ResourceRegistry.IsRegistered`, `ResourceRegistry.Reload`, `ResourceRegistry.Reset`, `ResourceRegistry.TryGet`, `ResourceRegistry.TryGetHash` and `ResourceRegistry.TryGetName` are unchanged on `AssetRegistry`. `ResourceRegistry.new(resourceFolder, nameSelector, validateEntry, loader)` is removed; use `AssetRegistry.new(entrySource, nameSelector, validateEntry)` for a list built in code. The move for a consumer: declare `class ItemEntries : RegistryEntries<ItemDefinition> { }` in its own file named `ItemEntries.cs`, because Unity finds a ScriptableObject's script by its file name, replace `new ResourceRegistry<ItemDefinition>("Items", nameSelector)` with `AssetRegistry<ItemDefinition>.FromEntriesAsset<ItemEntries>(nameSelector)`, then create the entries asset under Project Settings > Spellbound and press Refresh.
- Every log output is told the world a line came from: `ILogSink.Emit` takes `string world` after the level, so `ILogSink.Emit`, `CallSiteLogSink.Emit`, `FileSink.Emit`, `RecordingLogSink.Emit`, `TallyingLogSink.Emit` and `UnityConsoleSink.Emit` are now `Emit(LogLevel level, string world, string source, string message, string member, int line, Object context)`. `Log.Verbose`, `Log.Debug`, `Log.Info`, `Log.Warn`, `Log.Error` and `Log.Emit` each gain forms that take the caller's `ObservationContext` first; the world is that context's name, and `editor` for a line logged without one. The Unity console line reads `[server] [Source.Member:line] message` and the file line `[time] [server] [Level] [Source.Member:line] message`. `RecordedLogEntry.new` takes the world after the level and the new `RecordedLogEntry.World` keeps it, so `RecordingLogSink` records the world of each line, and `RecordedLogEntry.ToString` now starts with the world in brackets: `[server] [Level] [Source.Member:line] message`. A logged line no longer allocates its source name once its call site has logged once, and the file sink formats and writes its lines without allocating.
- The file sink writes `spellbound.<process name>.log` in the persistent data folder and adds to its end, so two processes on one folder keep their own files and a later run appends. When a line would take the file past the new `LogConfig.maximumFileBytes`, 16,777,216 bytes by default and never under 65,536, the file moves to `spellbound.<process name>.1.log`, that one to `.2`, the old `.2` is deleted and a new file starts, so three files are kept. When a file sink starts, it deletes the process id files (`spellbound.<process id>.log` and their `.1` and `.2`) in its folder last written more than seven days ago. The new `LogBootstrap.LogFilePath` is the path of the newest open log file, or null when no file sink is open; a game that read `LogConfig.logFileName` to find its log reads `LogBootstrap.LogFilePath` instead. The process name is the new `LogBootstrap.ProcessName`, set at boot, or else the new `LogConfig.processName`; two processes of one build read the same log settings, so they need distinct names through `LogBootstrap.ProcessName`; with neither it is `editor` in the editor and the process id in a player. The file sink's queue holds at most the new `LogConfig.fileQueueLimit` lines, 4096 by default: the writer wakes on a warning or an error, once the queue holds more than half its limit, and once a second; a logging call never waits for the writer, and a line past the limit, or one that reaches the sink after it is disposed, is dropped and counted; a line already on its way into the queue when the sink is disposed is written. `LogConfig` is an authored definition: `LogConfig.Validate` reports a `fileQueueLimit` under 1 and a `processName` holding a character a file name cannot hold as errors at those fields, so `core validate` lists them. The count is for the whole process: the next line logged on the main thread sets it as the new gauge `core.log.dropped_lines` (`CoreObservations.LogDroppedLines`) on every live world, and a line logged on another thread never touches a world. The log bootstrap disposes the sinks it made when play stops or the log settings change. The missing log settings line appears on the first play of an editor session only.
- A package registers its own edit-mode log output with the new `LogBootstrap.RegisterEditModeSink(ILogSink)`, which initializes the sink with the log settings, or their defaults when none are assigned, and removes it with the new `LogBootstrap.UnregisterEditModeSink(ILogSink)`. The bootstrap keeps the registered set across the editor's logging reset and adds each sink back once beside the Unity Console sink, whichever `[InitializeOnLoadMethod]` runs first. `LogBootstrap.RegisterEditModeSink()` is unchanged.
- `LogConfig.globalLevel` is the floor for every sink at run time: `Log` drops a line below the assigned log settings' level before any sink sees it, whatever the sink's own filter level, so log settings at Warning with a sink at Verbose write no Info line. A level of `None` lets errors through, as `Error` does. With no log settings assigned, each sink keeps its own level. The log settings Inspector's level card says so.
- The stub `core context-install` writes is built from the installed operations: it lists the operations of every listed group, and its rules name only operations the catalog holds. Its block opens with `<!-- spellbound:context <hash> core-context <version> -->`, the installed Core version from `package.json` and the hash of its text (in `.claude/skills/spellbound/SKILL.md` on the first line after the frontmatter), and `core context` names a stub in `AGENTS.md`, `CLAUDE.md` or that skill file whose version or text is out of date, with the `core context-install --target <target>` line that rewrites it; a stub stamped before the version stamp, or a `.claude/skills/spellbound/SKILL.md` with no stamp whose frontmatter reads `name: spellbound`, reads "stamped by an earlier Core", and with no Core version found the report says the installed Core version is unknown. With no stub written the report recommends `core context-install --target Skill`; `core context --package <group>` ends with the same report, the operation's description and the stub's first rule say to run `core context` first, and `core context-install` with no Core version found fails with "the installed Core version is unknown: no package.json beside Core's assembly definition". The version is read from the `package.json` of Core's package folder, found through the package manager or, for Core under Assets, beside Core's assembly definition. The constant `AgentContextStub.Body` is now the method `AgentContextStub.Body()`, and `AgentContextStub.BlockBody()` and the new `AgentContextStub.SkillBody()` read the operations of `CoreKit.Operations`. `AgentContextStub.SkillFile` is removed; use `ContextInstaller.Install`, which writes and stamps the skill file. `ContextInstaller.Review(projectRoot)` and `ContextInstaller.InstalledCoreVersion()` are new.
- The console line Core.Editor writes when the installed Pipeline is outside the bridge's ranges reads "The Spellbound command-line bridge is off: com.unity.pipeline <version> is outside the supported <ranges>, so the Unity command line cannot run operation lines. To fix it, install a Pipeline inside <ranges>, or update Spellbound.Core."
- The Spellbound window has an Operations page, the new `OperationsPage`: it lists every listed operation group with its operations, as `core help` does, a filter on their names and a mark saying whether each reads, writes or destroys, greys out a group switched off in `OperationSettings`, and builds a form for the picked operation, a tick box for true or false, a choice for an enum and a text field showing the parser's expected text otherwise, the target first and each field starting from its default. Run and Preview are off while a required field is empty, and while the host would refuse the window, with the host's own refusal in the footer: a group switched off, an operation that runs only while playing or editing, an audience the window does not hold, or an operation that cannot preview. The page runs as the caller `window` holding the audiences of the new `OperationSettings.windowAudiences`, developer and approver by default, and never authority: `OperationSettings.Validate` reports an error at `windowAudiences` when it lists authority, and the page leaves authority out of its caller with one warning. It reads `CoreKit.Operations` at every run and when play mode changes, keeps the picked operation and its field texts across play mode, shows the status word and the text the console prints, draws a table value cut to `OperationSettings.maximumResultLines`, with the result's own text above it when the text is not the table, and lists the host's own history newest first, refilling the form from an entry. The Confirm tick box of a destroying operation is cleared after every run and whenever a field changes, and refilling from history never ticks it. The new `OperationLineFormatter.Format(operation, values, parsers, confirmed, dryRun)` writes the line an operation's typed values parse back from; an argument parser that also implements the new `IArgumentFormatter` (`string Format(object value)`) writes its values back as the text it parses, found by the argument's declared type as parsing finds it, so a subclass value is written as the declared type's parser reads it, and any other value is written with its `ToString`; the line the page shows is the line that runs and the line the history keeps. Inside a quoted token of a line, `{{` and `}}` are literal braces that placeholder filling leaves alone, so the formatter quotes a value holding a brace and writes its braces doubled, and the history keeps them doubled. `OperationHost.Run(OperationInvocation, ...)` and `OperationHost.RunHere(OperationInvocation, ...)` refuse an invocation whose operation sits in a group switched off in `OperationSettings`, and one whose line is longer than `OperationSettings.maximumLineLength`, with the text a typed line gets. `OperationDescription.CanPreview` is public.
- No setting grants the Unity command line an audience. The bridge holds `developer`, plus `approver` when a person lists it, comma separated, in the EditorPrefs key `Spellbound.Core.Bridge.Audiences` on this machine, which `PipelineCaller.Current` reads in the editor only; any other audience listed there, `authority` included, is never held and is named in one warning (the new `PipelineCaller.GrantKey` names it); a player build's bridge holds `developer` only. A bridge that may add a package or compile or run code can grant itself anything, so the key keeps the grant out of every asset and file the bridge writes, and a project that wants a sealed bridge turns off every Pipeline command that adds a package or compiles or runs code: package_add, reload_file, reload_file_editor_interpreter, reload_file_player_interpreter, write_text_file, import_asset, create_script, recompile, eval, eval_file and run_script. A refusal for the audience `approver` ends with the line "A person runs: <operation>", and a refused `core approve` adds "A person approves drafts: report the validation and the preview, and ask a person to approve it."

### Removed

- Core ships no command registry. The assembly `Spellbound.Core.Console` and its folder `Runtime/Console` are removed with every type in them: `AttributeCommandRegistry` with `AttributeCommandRegistry.Clear`, `AttributeCommandRegistry.ExecuteUtilityCommand`, `AttributeCommandRegistry.GetUtilityCommandsByClass`, `AttributeCommandRegistry.GetUtilityCommandsByClassName`, `AttributeCommandRegistry.HasUtilityCommand` and `AttributeCommandRegistry.Initialize`; `ClearCommand` with `ClearCommand.Description`, `ClearCommand.Execute`, `ClearCommand.Name`, `ClearCommand.Usage` and `ClearCommand.new`; `CommandRegistry` with `CommandRegistry.AutoRegisterCommands`, `CommandRegistry.AutoRegisterCommandsFromAssembly`, `CommandRegistry.Clear`, `CommandRegistry.CreateInstance`, `CommandRegistry.ExecuteCommand`, `CommandRegistry.GetAllCommands`, `CommandRegistry.Instance`, `CommandRegistry.Register`, `CommandRegistry.TryGetCommand` and `CommandRegistry.Unregister`; `CommandResult` with `CommandResult.Fail`, `CommandResult.Message`, `CommandResult.Ok`, `CommandResult.Success` and `CommandResult.new`; `ConsoleCommandClassAttribute` with `ConsoleCommandClassAttribute.Aliases`, `ConsoleCommandClassAttribute.Name` and `ConsoleCommandClassAttribute.new`; `ConsoleLogger` with `ConsoleLogger.Clear`, `ConsoleLogger.Cleared`, `ConsoleLogger.ErrorPrinted`, `ConsoleLogger.IsInitialized`, `ConsoleLogger.LinePrinted`, `ConsoleLogger.PrintError` and `ConsoleLogger.PrintToConsole`; `ConsoleUtilityCommandAttribute` with `ConsoleUtilityCommandAttribute.CommandName`, `ConsoleUtilityCommandAttribute.Description` and `ConsoleUtilityCommandAttribute.new`; `HelpCommand` with `HelpCommand.Description`, `HelpCommand.Execute`, `HelpCommand.Name`, `HelpCommand.Usage` and `HelpCommand.new`; `ICommand` with `ICommand.Description`, `ICommand.Execute`, `ICommand.Name` and `ICommand.Usage`; `MethodCommandInfo` with `MethodCommandInfo.DeclaringClass`, `MethodCommandInfo.Description`, `MethodCommandInfo.Method` and `MethodCommandInfo.new`. A game declares its commands as operations, which `core help` lists. The log sink `GameConsoleSink` and its output `IGameConsoleOutput` are removed: `GameConsoleSink` with `GameConsoleSink.DisplayName`, `GameConsoleSink.Emit`, `GameConsoleSink.Initialize`, `GameConsoleSink.Output` and `GameConsoleSink.new`; `IGameConsoleOutput` with `IGameConsoleOutput.PrintError` and `IGameConsoleOutput.PrintLine`. A game that shows log lines in its own console registers its own `ILogSink` for it.
- Core ships no object pool; code that pools uses Unity's `UnityEngine.Pool.ObjectPool<T>`. Core's `ObjectPool<T>` is removed with its namespace `Spellbound.Core.ObjectPooling` (delete that `using` line) and every member: `ObjectPool.Available`, `ObjectPool.Create`, `ObjectPool.Discard`, `ObjectPool.MaximumRetained`, `ObjectPool.Prewarm`, `ObjectPool.Rent`, `ObjectPool.Reset`, `ObjectPool.Return` and `ObjectPool.new`. A subclass becomes a field holding a `UnityEngine.Pool.ObjectPool<T>`: `Create` becomes the `createFunc` argument, `Reset` the `actionOnRelease` argument and `Discard` the `actionOnDestroy` argument; `Rent` becomes `Get`, `Return` becomes `Release` and `Available` becomes `CountInactive`. `MaximumRetained` 0, which meant no limit, becomes `int.MaxValue` as `maxSize`, because Unity's `maxSize` must be above 0, and the `MaximumRetained` setter becomes the `maxSize` constructor argument, fixed when the pool is built. `Prewarm` becomes Core's `Prewarm` extension on `IObjectPool<T>`, the new `PoolExtensions.Prewarm(pool, count)` in `Spellbound.Core.Pooling`, which takes `count` items out with `Get` and gives each back with `Release`. Pass a `count` no greater than the pool's `maxSize`, because Unity's pool destroys each item released past `maxSize`, so a larger prewarm makes the extra items only to destroy them. A large pool that releases every frame passes `collectionCheck` false, because in the editor the check scans every inactive item on each `Release`. The packages with files to change: in Decals, `Runtime/Universal/DecalProjectorPool.cs`; in GeoForge, `Runtime/FarField/FarFieldFadeGroupPool.cs`, `Runtime/FarField/FarFieldGpuBuildPool.cs`, `Runtime/FarField/FarFieldMeshRendererPool.cs` and `Tests/FarField/MeshRendererFarFieldDrawRouteTests.cs`; in Inventory, `Runtime/InventoryEngine.cs`, `Runtime/Transactions/InventoryAccounts.cs`, `Runtime/Transactions/InventoryTransaction.cs` and `Runtime/Transactions/LinkedMove.cs`; in Modifiers, `Runtime/Circuits/CircuitContextPool.cs`; in Networking, `Runtime/PurrNet/Carrier/ByteBufferBucket.cs`; in UI, `Runtime/Widgets/Tooltips/StyledLabelPool.cs` and `Runtime/Widgets/Tooltips/TooltipContentViewPool.cs`; in WorldObjects, `Runtime/Collision/PrefabPool.cs`; in ArtPipeline, `Tests/Editor/ArtRuleBookTests.cs`, which reads `OperationSettings.ResourceName`, now `OperationSettings.AssetName`.
- `BridgeDoors.TypeName(type)` moved to `TypeNames.Readable(type)` in `Spellbound.Core.Tooling`, which the payload limit message uses too.
- `IntentActor` is removed; use `ParticipantId`. `IntentActor`'s members `IntentActor.Equals`, `IntentActor.GetHashCode`, `IntentActor.None`, `IntentActor.ToString`, `IntentActor.Value`, `IntentActor.new`, `IntentActor.op_Equality` and `IntentActor.op_Inequality` are unchanged on `ParticipantId`.
- `LogConfig.logFileName` is removed; use `LogConfig.processName`, which names the log file `spellbound.<process name>.log`. The log settings Inspector's file card shows the process name, the file queue limit and the largest file size.
- `OperationSettings.bridgeAudiences` is removed; a person grants the command line with the EditorPrefs key `Spellbound.Core.Bridge.Audiences`. `PipelineCaller.From` is removed; use `PipelineCaller.Current`.

## [2.0.0-beta.11] - 2026-12-07

### Features

* **core:** core writes and checks its own agent context blocks ([#298](https://github.com/Spellbound-Studios/Core/issues/298)) ([1c09215](https://github.com/Spellbound-Studios/Core/commit/1c092155bb473059512428bd082235a674a43332))

## [2.0.0-beta.10] - 2026-12-07

### ⚠ BREAKING CHANGES

* **core:** the package passes Unity's layout and store rules and takes its technical folder name (#297)

### Features

* **core:** the package passes Unity's layout and store rules and takes its technical folder name ([#297](https://github.com/Spellbound-Studios/Core/issues/297)) ([d4f07e2](https://github.com/Spellbound-Studios/Core/commit/d4f07e2fbcd3a1627063eacd16ed8d5e86aef5d1))

## [2.0.0-beta.9] - 2026-12-07

### Fixes

* **core:** every static resets on a play session and the tests run with domain reload off ([#295](https://github.com/Spellbound-Studios/Core/issues/295)) ([ef80e57](https://github.com/Spellbound-Studios/Core/commit/ef80e5756a81e452311e66e6ee64d67dbbe5f75f))

## [2.0.0-beta.8] - 2026-12-07

### ⚠ BREAKING CHANGES

* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements (#294)

### Features

* **core:** ticks fire once, the clock dies with its scene, fork allocates nothing, layouts expand elements ([#294](https://github.com/Spellbound-Studios/Core/issues/294)) ([4629c46](https://github.com/Spellbound-Studios/Core/commit/4629c46af8085253cd6fb6c0f198358a8aa89d4f))

## [2.0.0-beta.7] - 2026-12-06

### ⚠ BREAKING CHANGES

* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note (#293)

### Features

* **core:** the stable hash takes bytes and a 64-bit form, the identity carries its retirement note ([#293](https://github.com/Spellbound-Studios/Core/issues/293)) ([9e78661](https://github.com/Spellbound-Studios/Core/commit/9e7866160c8dcd75d6c3ed88d13cd8698ea821ae))

## [2.0.0-beta.6] - 2026-12-06

### ⚠ BREAKING CHANGES

* **core:** the uGUI console, its output and both prefabs leave the package (#291)

### Features

* **core:** the uGUI console, its output and both prefabs leave the package ([#291](https://github.com/Spellbound-Studios/Core/issues/291)) ([2a159c3](https://github.com/Spellbound-Studios/Core/commit/2a159c3cfa4a99b3ab797d537849d628b992de17))

## [2.0.0-beta.5] - 2026-12-06

### Features

* **core:** the host checks authority, help reads plainly, duplicates refused, history written out ([#292](https://github.com/Spellbound-Studios/Core/issues/292)) ([4583850](https://github.com/Spellbound-Studios/Core/commit/4583850161915ed9f837519d6aa04e70129c7078))

## [2.0.0-beta.4] - 2026-11-28

### Fixes

* **rules:** studio rules replaces the line ([#290](https://github.com/Spellbound-Studios/Core/issues/290)) ([f3597e3](https://github.com/Spellbound-Studios/Core/commit/f3597e3b04e27c3ace2541c5801bb10e402aabdb))

## [2.0.0-beta.3] - 2026-11-27

### Fixes

* **core:** the package passes the structure check and reads as a package ([#288](https://github.com/Spellbound-Studios/Core/issues/288)) ([e8fc4c7](https://github.com/Spellbound-Studios/Core/commit/e8fc4c77dfadb1d4d5067148029b44cbd885d111))

## [2.0.0-beta.2] - 2026-11-27

### Fixes

* **core:** the repository says how to report a vulnerability ([#287](https://github.com/Spellbound-Studios/Core/issues/287)) ([16b2733](https://github.com/Spellbound-Studios/Core/commit/16b273337e97a172049b8b12edfa9d09d6368377))

## [2.0.0-beta.1] - 2026-11-27

### ⚠ BREAKING CHANGES

* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) (#233)
* **core:** move the package to Packages/Core
* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console

* **core:** draw Core as Spellbound.Core, Spellbound.Core.WorldObjects and Spellbound.Core.Console ([23509f1](https://github.com/Spellbound-Studios/Core/commit/23509f1f901bb6363207552a7d06f4c7b8665f4b))
* **core:** move the package to Packages/Core ([a29c347](https://github.com/Spellbound-Studios/Core/commit/a29c34737c8d63ed3d573c3a9bbe4bd63a2887e9))

### Features

* **core:** assembly listing behind a Unity define, play mode twice without reload (UN8-2, UN8-5, step 16) ([#248](https://github.com/Spellbound-Studios/Core/issues/248)) ([ba640f6](https://github.com/Spellbound-Studios/Core/commit/ba640f603c0eb8acf479eeb570a027d568b11c7f))
* **core:** caller-owned and pooled packing, decode limits, the bit writer and the pure delta (PK, step 20) ([#179](https://github.com/Spellbound-Studios/Core/issues/179)) ([61f9b66](https://github.com/Spellbound-Studios/Core/commit/61f9b6655b929f17dc12f4d02999f52166a7c870))
* **core:** Core adopts the bar, fixture groups unlisted, dry runs write nothing (L3c-1, step 19) ([#234](https://github.com/Spellbound-Studios/Core/issues/234)) ([0f3d4ec](https://github.com/Spellbound-Studios/Core/commit/0f3d4eca9bdf335b76049f8fcf6bbd5370819d2e))
* **core:** operation replay, the target marker, the router seam and TickClock.Ticked ([#253](https://github.com/Spellbound-Studios/Core/issues/253)) ([1325cd2](https://github.com/Spellbound-Studios/Core/commit/1325cd2dca7c0d5831a6d7d1273efd13186f8f50))
* **core:** OperationRun can be created and completed outside Core ([#254](https://github.com/Spellbound-Studios/Core/issues/254)) ([5bd62b7](https://github.com/Spellbound-Studios/Core/commit/5bd62b75993ea223193984373519d2e552fb33ce))
* **core:** operations in Core, the reflection check first (CL1 stories 1 to 10) ([e944426](https://github.com/Spellbound-Studios/Core/commit/e944426d686463b509c03eaff81f84701275ce8a))
* **core:** section attribute, ground vocabulary, reference frame noun and the packing layout description ([1abdead](https://github.com/Spellbound-Studios/Core/commit/1abdead8d21992e1798060cd29ea990cae71a9d1))
* **core:** the agent route: the Pipeline bridge, spellbound_run and the shipped agent context (CL2, CL5) ([#116](https://github.com/Spellbound-Studios/Core/issues/116)) ([79b072c](https://github.com/Spellbound-Studios/Core/commit/79b072c143371b414abf1f15cf9f468e64917fd9))
* **core:** the authored-key scan, revise and the banner path (CL4b, step 33) ([#218](https://github.com/Spellbound-Studios/Core/issues/218)) ([8b5fb4c](https://github.com/Spellbound-Studios/Core/commit/8b5fb4c34f4f8ebb1c5b245e4becc9169a54fd1d))
* **core:** the authoring contract, the check seam, drafts and approve (CL4 stories 1 to 9) ([#126](https://github.com/Spellbound-Studios/Core/issues/126)) ([92ba4ed](https://github.com/Spellbound-Studios/Core/commit/92ba4ed927e1abcdca4bf950206f94978d215bd6))
* **core:** the generated operations block names its package without the version ([#150](https://github.com/Spellbound-Studios/Core/issues/150)) ([0b212b2](https://github.com/Spellbound-Studios/Core/commit/0b212b2425c8133036fe736f2d47d8fab21c6c1b))
* **core:** the intent key, the actor, the sequence and the ledger (R1k, step 21) ([#187](https://github.com/Spellbound-Studios/Core/issues/187)) ([8b1cb0d](https://github.com/Spellbound-Studios/Core/commit/8b1cb0d5c852c681e0f84904e19881fcab0aedb2))
* **core:** the look hook, header states and a page header and footer for the editor look (step 15.1) ([#165](https://github.com/Spellbound-Studios/Core/issues/165)) ([fc4d288](https://github.com/Spellbound-Studios/Core/commit/fc4d28887553ea552d5ec10aa6950a77c913d4b5))
* **core:** the observation model and the per-world context, every reporting door takes it (R1a, step 17) ([#171](https://github.com/Spellbound-Studios/Core/issues/171)) ([70f6b4e](https://github.com/Spellbound-Studios/Core/commit/70f6b4e0655993d0581447c1179394f8907eaff4))
* **core:** the package identity, the Spellbound window shell and two inspectors in UI Toolkit (LV2, UI7c) ([#149](https://github.com/Spellbound-Studios/Core/issues/149)) ([18e2120](https://github.com/Spellbound-Studios/Core/commit/18e21203a98744d00f8c809072d973a540e29bfb))
* **core:** the review fixes of steps 13 and 14 (Core[#151](https://github.com/Spellbound-Studios/Core/issues/151) to [#155](https://github.com/Spellbound-Studios/Core/issues/155)) ([#158](https://github.com/Spellbound-Studios/Core/issues/158)) ([c90f77f](https://github.com/Spellbound-Studios/Core/commit/c90f77fd326be88ec492f74f1ca4eb1bfb63b141))
* **core:** the simulation vocabulary, the editor controls and the Unity ledger (R0, UI7a, UN1a) ([#144](https://github.com/Spellbound-Studios/Core/issues/144)) ([9e7fc0c](https://github.com/Spellbound-Studios/Core/commit/9e7fc0cddf12bffed400d0312e5497ddcb44a257))
* **core:** WorldObjects leaves Core, the viewer registry, organisation and floor (L3, step 19) ([#233](https://github.com/Spellbound-Studios/Core/issues/233)) ([ec06b16](https://github.com/Spellbound-Studios/Core/commit/ec06b16f9eb453c69bb9eb6f76dff984f42d28dd))
* **observations:** guards, flight recorder, settings checks, native queue and measurements (R1b) ([#251](https://github.com/Spellbound-Studios/Core/issues/251)) ([0ea31e5](https://github.com/Spellbound-Studios/Core/commit/0ea31e5a60d712a023f09a0d1be9fdf6d9d824cc))

### Fixes

* **core:** the bridge under Pipeline 0.10 reports into a world, a dry run that cannot preview is refused (FX1) ([#225](https://github.com/Spellbound-Studios/Core/issues/225)) ([63265e2](https://github.com/Spellbound-Studios/Core/commit/63265e2d3adfabf369d256e11d6aa71f0c571e11))

## [Unreleased]

- The world-object framework leaves Core for the WorldObjects package: the folder `Runtime/WorldObjects` and its assembly `Spellbound.Core.WorldObjects` are gone, with `ObjectPreset`, `PresetRegistry`, `ObjectParent`, `TransformData`, `DynamicInstanceEntry`, the module contracts and the Entities systems. `ObjectPresetEditor` and `ObjectPresetManifestPostprocessor` leave `Spellbound.Core.Editor`, and `Spellbound.Core.Tests` no longer references Unity.Entities or Unity.Transforms.
- The console's preset routing is gone: `ConsolePresetCommandAttribute`, `ConsoleModule`, `PresetResolver`, `ConsoleCommandRouter` and the `list` command. `Spellbound.Core.Console` runs `ICommand` classes and `[ConsoleUtilityCommand]` methods only; `MethodCommandInfo` loses `RequiredModuleType`, `IsUtilityCommand` and `IsPresetCommand`, and `AttributeCommandRegistry` loses `HasPresetCommand`, `TryGetPresetHandler` and `GetMethodInstance`.
- Viewers in `Spellbound.Core.Viewers`: `Viewer`, a readonly struct of an id, a position, a collision radius and a detail radius; `ViewerId`, a `uint` the registry issues from 1 and never reuses, with `None`; and `ViewerRegistry`, one per world with nothing static, with `Add`, `Move`, `Update`, `Remove`, `Count`, the packed `Viewers` span that reads without allocating, `Read(list)` and the events `Added`, `Moved` (raised by `Move` and `Update`) and `Removed`, each a `ViewerHandler(in Viewer)`; a position or radius that is not finite, or a negative radius, throws. A viewer crossing worlds is removed from one registry and then added to the other.
- The ledger rows U-001 (`ObjectPool<T>`) and U-006 (`ResourceRegistry<T>`) are Watch, not Moved: their move is decided and not done. A test runs `LedgerCheck.ForThisEditor()` over Core's Moved rows and fails when one names a type that still exists.
- `package.json` names `Spellbound-Studios` in its author URL and declares `unity` 6000.3, the line's floor, with `unityRelease` 0f1, the first release of that stream.
- `OperationGroupAttribute.Listed`, a named property that defaults to true. A group that every declaring assembly marks `Listed = false` is left out of `core help` and of the suggestion for an unknown line; `core help --all` lists it, `core help --group <name>` describes it and `core about` names it. Core's test fixture groups `fixture` and `fixturecheck` are unlisted.
- `core about` no longer names the render pipeline; it gives the Unity version, the installed packages and every operation group.
- The packer benchmark is the sample `Samples~/Benchmarks`, with its own assembly `Spellbound.Core.Samples`, named in the `samples` of `package.json`.
- The tests sit in the folders the foundation kind requires: `Spellbound.Core.Tests`, its fixture assemblies and `Spellbound.Core.Pipeline.Tests` under `Tests/Editor`, and `Spellbound.Core.PlayModeTests` under `Tests/Runtime`. Every moved test keeps its name.
- `Documentation~/index.md` says what Core gives a game, its assemblies and how to start with it.
- `Identity.asset` marks Core as hot path; `PackerBufferTests.TryPack_NoAllocation` is the packer's proof.
- `core context-install` previews under `--dry-run`: it names the file it would write or update and writes nothing.

- `--dry-run` on a writing or deleting operation that takes no `OperationContext` is refused as `invalid:` naming the operation, where it used to run the operation and answer `previewed:`, so a deleting operation never runs under `--dry-run` unless it can preview. A reading operation under `--dry-run` runs and answers `previewed:` as before. `core context-install` was refused under `--dry-run` until it took the `OperationContext`; it now previews. A deleting operation that cannot preview, refused for want of `--confirm`, now says only "Add --confirm to apply".
- An `[Operation]` with an empty name or description no longer throws from its constructor and empties the catalog for the session: the catalog skips it with one `Log.Error` line naming its type and method, skips any method whose attribute the runtime cannot read the same way, and loads the rest, `core help` included. `ArgumentAttribute` and `OperationGroupAttribute` no longer throw either: an empty argument description skips its operation with one line naming the operation and the parameter, and an empty or unreadable group name skips its assembly with one line naming the assembly.

- The Pipeline bridge compiles under `com.unity.pipeline` 0.10, the version a project created today gets: a third range, [0.10.0-exp.1,0.11.0-exp.1), with its own declaration file, `SpellboundRunCommandPipeline10`, run as `unity command spellbound run`.
- The Pipeline bridge records into a world: `SpellboundRunCommand.Run(line, world)` and the optional `--world` argument of every declaration record an operation's observations into the named live world, or into the one live world when none is named, and nowhere when several are live and none is named; a `--world` that is not live throws an `ArgumentException` whose message starts `invalid:` and lists the live worlds.
- `ObservationContexts.TryResolve(name, out context, out failure)` resolves a name to its live world, or no name to the one live world, and otherwise answers `ObservationContext.Discard`; a name that is not live answers false with the live worlds listed. `core observations` and `core observation` resolve their `--world` through it, and check `ObservationContexts.All.Count` first so they still refuse when several worlds are live and none is named.

- Intents in `Spellbound.Core.Intents`: `IntentActor`, the opaque id of whoever intends; `IntentKey`, an actor and a `uint` sequence packed as twelve bytes (`IPacker`, `TryUnpack(ref buffer, out key)`, `Write(ref BitWriter)` and `TryRead(ref BitReader, out key)`); `IntentSequence`, the per-actor counter that starts at 1 and throws at `uint.MaxValue` rather than wrapping; `IntentReceipt`, a reason and a count kept so a repeat gets the same answer; and `IntentLedger`, one world's bounded window of applied intents per actor, keyed by sequence, whose `Check` answers `Unseen`, `Applied` with the receipt or `Stale`, whose `Record` never overwrites, and whose `Depart`, `Return` and `Expire` drop a departed actor's window once its grace has passed and reuse it. `IntentLedgerSettings`, an authored asset (window size 32, departure grace 300 seconds), and `CoreKit.Intents.Sequence(actor)`, `CreateLedger(rate, observations)` and `CreateLedger(settings, rate, observations)`, which convert the grace to ticks once. The ledger reports `core.intent.ledger_bytes`, `core.intent.repeats`, `core.intent.stale` and `core.intent.windows_dropped`.

- Packing into a buffer the caller owns or rents: `Packer.TryPack(in value, destination, out written)` and `TryPack(writer, destination, out written)` answer false with nothing counted when the buffer is too small; `Packer.PackPooled(in value)` and `PackPooled(writer)` return a `PooledPackedBytes` over an array rented from `ArrayPool<byte>.Shared` (`Bytes`, `Array`, `Length`, `Dispose` returns it); `PackingLimits` (the stack buffer size, capped at 64 kilobytes, the first rented size and the largest payload; default 4,096 bytes, 8,192 bytes and 64 megabytes) is an optional last argument of `ToBytes`, `BuildPayload`, `PackListToBytes`, `PackArrayToBytes`, `SmartToBytes`, `SmartListToBytes`, `SmartPack` and `PackPooled`, and the one stack-then-rent loop lives in one place; the static size hint is gone, so a caller that packs large payloads sets the first rented size instead. A short span now throws `IndexOutOfRangeException` from the primitive reads and writes where `BitConverter` threw `ArgumentOutOfRangeException`.
- Decode limits: every read has a bounded twin that answers false and leaves the span where it was (`TryReadByte` through `TryReadQuaternion`, `TryReadString(ref buffer, maximumBytes, out value)`, `TryReadBytes`, `TryUnpackArray`, `TryUnpackList` and `TryUnpackIntList` with a maximum count, each also taking a `DecodeLimits`), and `Packer.TryUnpack<T>(bytes, out value)` unpacks a whole payload and refuses trailing bytes or a short one. `UnpackArray`, `UnpackList`, `UnpackIntList` and `ReadSmartList` no longer allocate a count they have not checked against the bytes left.
- `BitWriter` and `BitReader`, ref structs over a span: bits least significant first into little-endian bytes, `WriteBits` up to 32 and `WriteLongBits` up to 64, `WriteBool`, varints (`WriteVarUInt`, `WriteVarInt` by zig-zag, `WriteVarULong`, `WriteVarLong`, seven bits a byte with the high bit as continuation), `WriteQuantized` through a `Quantization` (`Quantization.Linear(minimum, maximum, bitCount)`, `Quantize`, `Dequantize`, `Step`), `Align`, and a `Try` form of every write and read that refuses what does not fit. `Packer` gains the byte-aligned varints (`WriteVarUInt`, `ReadVarUInt`, `TryReadVarUInt` and the signed and long forms, `VarIntBytesOf`).
- The primitive reads and writes are one path, the bitwise one, so the layout is little-endian on every platform and the standard calls are as fast as the former `*Bitwise` twins, which are gone.
- `PayloadDelta.Pack(baseline, current, destination, out written)` writes the difference between two payloads as the current's length then runs (a varint count of unchanged bytes, a varint count of changed bytes and those bytes), `PayloadDelta.TryUnpack(baseline, delta, destination, out written)` rebuilds the current and refuses a malformed, truncated or oversized delta without throwing, `TryReadUnpackedLength(delta, out length)` sizes a destination and `LargestDeltaBytes(currentLength)` bounds a delta. Core records nothing about who holds which baseline.
- `CoreKit.Packing` gains `TryPack`, `PackPooled`, `TryUnpack`, `PackDelta` and `TryUnpackDelta` beside `Describe`. `PooledPackedBytes` is a sealed class, so a copy disposed twice returns its array once.
- `SmartPackerRegistry.GetHash<T>` no longer registers the first smart packer used outside play mode with hash 0: the generic cache initialises on first use instead of when its caller is compiled.

- The observation model in `Spellbound.Core.Observations`: `ObservationKey` (`package.subject.name`), the four kinds `Counter`, `Occurrence`, `Gauge` and `Cost` declared through `CoreKit.Observations` with a required description, `ObservationUnit` with named defaults, `ObservationDeclaration`, `ObservationReason` registered once by name, and the per-world `ObservationContext` made by `CoreKit.Observations.CreateContext(name, settings)` with `ObservationContext.Discard` for a caller that wants none. A context reads back as `ObservationReading` values (value, total, peak, count, budget, quality level and a version that changes only when the key does) without allocating, counts by reason, carries budget and quality level overrides from `ObservationSettings` or `SetBudget` and `SetQualityLevel`, and lists itself in `ObservationContexts.All` until disposed. `CoreKit.Observations.Declared()` lists every declaration with nothing running and `Compare` gives the ratio per key between two readings.
- Every door that reports takes the observation context as its last explicit argument: `OperationHost.Run(line, caller, observations)`, `Run(line, caller, placeholders, observations)`, `Run(invocation, caller, observations)`, `RunAll(lines, caller, observations)` and `RunAll(lines, caller, placeholders, observations)`; `CoreKit.Time.StartClock(source, observations)` and `StartClock(rate, observations)`; `TickClock(source, observations)`. The host records each group's duration under `<group>.operations` and its failures under `<group>.operation_failures`; `OperationContext.Observations` hands the context to the operation. The clock reports `core.clock.held` and `core.clock.rate_changed` instead of `HeldSteps` and `RateChanges`, which are gone.
- `CallSiteLogSink`, a sink that counts every logged line under `core.log.<level>` with its call site as the reason, so how often a line fires no longer depends on its message text; `CoreObservations` holds Core's own keys.
- Operations in the group `core`: `observations [--world] [--prefix]` and `observation --key [--world]`.

- Operations in `Spellbound.Core.Operations`: one way for every package to declare what a person or an agent can call. An assembly carries `[assembly: OperationGroup(name, job)]`, a public static method on a public static class carries `[Operation(name, description, effect)]` with an optional `Audience` and `Availability`, and each parameter may carry `[Argument(description)]`. The three marker attributes derive from `UnityEngine.Scripting.PreserveAttribute`, so a marked method, parser or renderer survives managed code stripping at every level with no extra attribute.
- `OperationCatalog` finds the groups and operations of every marked assembly at first use, merges a package's second assembly into its group, keeps the first of two operations with one name and the first of two groups with one name and a different job, and gives every operation a stable `Identifier` (FNV-1a of `group.name`). Instances register live operations with `Register` and leave with `Unregister`.
- `OperationHost` runs a line: `Run(line, caller, observations)`, `Run(line, caller, placeholders, observations)`, `RunAll(lines, caller, observations)` and `Run(invocation, caller, observations)`. It tokenises, fills `{placeholders}` after tokenising, resolves a group or a unique short name, binds named and positional arguments with defaults, checks availability, the caller's audience and the effect gate (`Destroys` needs `--confirm`; `--dry-run` answers `previewed:`), invokes, renders, cuts long results and records history, per-operation statistics and an optional trace through Core's logger.
- `OperationRun` derives from `CustomYieldInstruction`, completes now or when a returned `Task` completes, and exposes `Result`, `Results`, progress `Lines` and `AsTask()`. `OperationResult` carries a status (`succeeded`, `invalid`, `failed`, `refused`, `previewed`) as the first word of its text, a severity and the returned value. `OperationTable` renders aligned columns. `OperationException(message, hint)` is the refusal an operation raises.
- Argument parsers: integers, numbers, booleans, enums with legal values echoed, vectors, quaternions, colours, lists and arrays, `scene:/Path` for scene objects, `asset:` references in the editor, and any consumer type through `IArgumentParser<T>` or `IArgumentTypeParser` marked `[ArgumentParser]`. Result renderers through `IResultRenderer` marked `[ResultRenderer]`.
- `OperationSettings`, an optional asset under `Resources`: a trace toggle, disabled groups, the audiences the command line bridge holds, the maximum line length, result lines and history entries.
- Built-in operations in the group `core`: `help`, `about`, `history`, `stats`. `CoreKit.Operations` is the default host, reset on play mode entry.
- `Spellbound.Core.Pipeline`, the Unity command line bridge: one command, `spellbound_run`, that runs one operation line and returns its text, compiled only when `com.unity.pipeline` is installed inside a range the assembly definition names (0.8 and 0.9 today, one declaration file per range). A line that does not bind throws `ArgumentException`, a failed or refused call throws `InvalidOperationException`, so the CLI reports each as a failure with the status word first. The caller holds the audiences of `OperationSettings.bridgeAudiences`. Core.Editor writes one console line when Pipeline is installed outside every range.
- The agent context: `AGENTS.md` at the package root with the headings Purpose, Front door, Rules, Not for, Gaps and Ledger; `GeneratedBlock` for delimited, hashed text inside it; `core context` (the installed packages, or one package's file with its operation and bridge door blocks refreshed from the live catalog), `core context-install --target Skill|Agents|Claude` (the stub an agent reads first), `core ledger` (every package's Ledger rows), and `core about` naming the installed Spellbound packages with their versions in the editor through `InstalledPackages.Source`. `BridgeDoors` finds a bridge assembly's second door by its name.
- `scripts/bridge-fixture.sh` drives a throwaway project through the Unity CLI against a given editor and Pipeline version and asserts the bridge's answers and exit codes.
- The authoring contract in `Spellbound.Core.Authoring`: `IAuthoredDefinition.Validate(ValidationReport)`, `ValidationReport` and `ValidationFinding` (a code `<package>.<kebab-name>`, a severity, a subject path, a location, a message, a hint, named hints and a fix code; one line per finding, code first, errors before warnings before information).
- The check seam in `Spellbound.Core.Authoring.Editor`: `IDefinitionCheck<T>` with `Check` and `PreviewLines`, `RegisteredDefinitionCheckAttribute(name)` with `RunsWhileEditing`, and `DefinitionCheckRegistry`, which finds the classes through `TypeCache` (the marked-assembly scan is the fallback source), reads `T` from the interface, sorts by name and keeps the first of two checks with one name over one type.
- `DefinitionValidationRunner` validates one asset, a folder, a package folder (`Packages/<id>` or `Packages/<Name>`), the drafts folder or everything on the contract: the type's own `Validate` first, then every registered check that applies, each timed, a thrown validator or check reported as `core.validation-threw` or `core.check-threw`. `ValidationRun` carries the assets, the `checks:` entries, the merged report and the timings; `DefinitionReportCache` keeps each asset's last run.
- `DefinitionPreviewer<T>` and `DefinitionPreviewerRegistry`; `DefinitionDrafts` (`Create`, `List`, `TryApprove` through `AssetDatabase.MoveAsset`, so the GUID is kept) with `OperationSettings.draftsFolder` (default `Assets/Drafts`); `ProjectPaths` confines written paths to `Assets` and `Library/Spellbound` and read paths to those and `Packages`.
- Operations in the group `core`: `validate [--path] [--drafts] [--timings]` (`failed:` when an error was found, the `checks:` line second), `preview --target`, `drafts`, and `approve --target --to`, which needs the audience `approver` and is refused while the draft has an error finding.
- The inspector banner: a UI Toolkit element in the Inspector window showing the selected definition's cached report with a Run checks button; an asset with no report is validated on the next editor update, and a saved definition is revalidated after the save.
- `PackageIdentity` in `Spellbound.Core.Packages.Editor`, the type of the `Identity.asset` at a package's root: kind, layer, status, job, front door, what it must not own, hot path, deterministic output, its simulation assemblies, its machine-matched jobs and its skeleton version, with `JudgmentFields` naming the fields a code owner reviews. It implements the authoring contract (`core.identity-*` findings), so `core validate` and the inspector banner report it; `PackageIdentity.Find(folder)` loads a package's identity. Core ships its own `Identity.asset`.
- `PackageIdentityInspector`, the identity's inspector in UI Toolkit, grouped by what the package is, what it must not own, how it is checked and its skeleton, with every judgment field marked and the identity's own report beneath.
- The Spellbound window shell in `Spellbound.Core.Window.Editor`: `SpellboundWindow` at Window, Spellbound; a page is a class deriving from `WindowPage` and marked `[WindowPage(title, order)]`, found by `WindowPages` through `TypeCache` (public classes only) and drawn by `WindowShell` in plain UI Toolkit with `sb-window` classes. Core registers no page of its own yet.
- `LogSettingsInspector` replaces `LogConfigEditor`: the log settings drawn in UI Toolkit and bound to the asset, and Apply writing the level's `SPELLBOUND_LOG_*` defines for the selected build target and naming them under the button. `LogSinkDiscovery.Discover` lists the public top-level sinks with a parameterless constructor through `TypeCache` as `LogSinkDescription` values, and `AppendMissing` adds the ones a `LogConfig` lacks, disabled, once when the inspector opens. `LogLevelDefines` gives a level's defines (`For`), merges them into a target's defines keeping every other define (`Merge`), and lists the levels whose calls compile in (`CompiledLevels`), which are a sink's filter choices.
- The operations block `core context` writes into an `AGENTS.md` names its package by id alone, without the version, so a release that only moves the version in `package.json` leaves the block current.
- `Log.Error`, `Warn`, `Info`, `Debug`, `Verbose` and `Emit` take an optional context object that every sink receives (`ILogSink.Emit` carries it, `RecordedLogEntry.Context` keeps it); `UnityConsoleSink` passes it to the console and writes every level. Outside play mode `LogBootstrap` registers the console sink (`LogBootstrap.EditModeSink`, `RegisterEditModeSink`), so a line logged from editor code reaches the console.
- `SeededStream` is a sealed class with `State`, `SeededStreamState` and `FromState(seed, state)`, so a resumed stream continues its sequence and forks from its own seed; `NextInteger` and `NextBoolean` are spelled out. `LocalIdentityAllocator` saves and resumes through `LocalIdentityAllocatorState`, which carries `CounterExhausted`; `LocalLeaseIssuer` issues lease `int.MaxValue` and then reports `Exhausted`. `GoldenHash.Append(string)` hashes the byte length before the bytes, `Hexadecimal` replaces `Hex`, and a default `GoldenHash` has the value of `Start()`. `UpFieldForm.WorldUp` is the default form, so `default(UpField)` is world up; `GameTimeTickSource` refuses a default rate; the clock reports a changed source rate under `core.clock.rate_changed`; the clock driver host carries `DontSave`.
- The Unity ledger types moved to Core.Editor under `Spellbound.Core.UnityLedger` (`LedgerRow`, `LedgerTable`, `LedgerJudgement`, `LedgerStaleness`, `LedgerVerdict`, `LedgerTypePresence`, `LedgerCheck`, `LedgerSources`, `ChangelogScan`); `LedgerSources.RowsIn` lists an AGENTS.md ledger section; `LedgerCheck` lists assemblies through `AssemblyScanning`; `scripts/unity-ledger.sh` closes the editor it started when it does not answer; the ledger workflow also runs on C# changes under `Packages/Core`.
- The shared controls lay out through `Editor/Controls/SpellboundControls.uss`, found and cached by `ControlStyleSheet` (`Source` swaps it), and build every part through a protected virtual method; `HeaderBar`, `SectionCard`, `ReportView` and `TypePickerField` carry `[UxmlElement]` and a parameterless constructor. `ReportView.MaximumActions` replaces the constant (0 lifts the cap). `TypePickerField` keeps its choices by type, shows the namespace when short names clash, and takes its base type from `BaseType` or the UXML attribute `base-type`. `TypePickerDrawer` is open and builds its parts through virtual methods.
- `WindowShell` exposes `Body` and the `HeaderControls` slot that a page fills through `WindowPage.CreateHeaderControls`, and builds its parts through virtual methods; `SpellboundWindow` is open and builds its shell through `CreateShell`; `WindowPages.Reset` runs at play mode entry.
- The editor look hook in `Spellbound.Core.Controls.Editor`: `EditorLook.Dress(root)` adds `sb-theme` and the skin's class (`sb-theme--dark` or `sb-theme--light`), Core's layout sheet, every sheet a package registered through `EditorLook.Register(LookSource)` for the current `EditorSkin` in order of `Order` then key, then the project's own sheets from an `EditorLookSettings` asset, which also names the keys left out; `Remove(key)` drops a source, `RedressAll` applies a change to every dressed root, `Strip` undoes a dressing; a second dressing keeps its place in the cascade, a throwing source is logged and skipped, and a control under a dressed root drops its own copy of the layout sheet so the look and the project's sheets win. The settings asset is made from Assets, Create, Spellbound, Editor Look Settings, and a saved change to it re-dresses every open root. Core ships no theme and no colour of its own; where the layout sheet needs a border or a warning colour it names Unity's own editor variables, which follow the skin. `ButtonVariants` and `ChipTones` publish the shared class names. The Spellbound window, the inspector banner, the log settings and identity inspectors and the type picker drawer make the call, and the spacing and colours those inspectors set in code moved into `SpellboundControls.uss`.
- `HeaderStates` names the open header states `neutral`, `passed`, `information`, `warning`, `error` and `stale` and maps a `FindingSeverity` to one; `HeaderBar.State` replaces `Severity`, carries exactly one `sb-header--<state>` class and takes any id a consumer invents; `HeaderBar.Sentence` is a second line under the title, hidden when empty. `ReportView` shows passed as a state of its own, as `sb-report--<state>` on the view and on its banner, and its empty line is a settable `EmptyText`.
- A window page sets the shell's header sentence and state and writes a footer line through `WindowPage.HeaderSentence`, `HeaderState` and `FooterText`; the shell shows the current page's three, follows `SurfaceChanged` while the page is shown, including a change made while the page draws, and restores them when it returns; `WindowShell.Footer` is the line under the content.
- `BridgeDoors.Find()` lists doors from `BridgeDoors.AssemblySource` when one is set; Core.Editor sets it to `EditorAssemblies.WithoutTests`, which leaves out every assembly whose definition names `UNITY_INCLUDE_TESTS` in its constraints (alone or inside an `||` term) or `TestAssemblies` in its legacy references, so `core context` and the generated doors block never list a test fixture's door.
- `AssemblyScanning.IsSkipped` skips the engine and the framework by exact name (`mscorlib`, `netstandard`) or by family (`System`, `Mono`, `nunit`, `UnityEngine`, `UnityEditor`, `Unity`, each alone or followed by a dot), so a consumer assembly such as `SystemsKit` is scanned.
- `PackageIdentityInspector` titles its header with the package name, validates after the asset has been still for `OperationSettings.stillnessDelayMilliseconds` (default 400), and marks every judgment field with a visible Code owner badge.
- The bridge door test fixture is named under Spellbound.Core ([#255](https://github.com/Spellbound-Studios/Core/issues/255))
- The Editor assembly references Spellbound.Core by name ([#256](https://github.com/Spellbound-Studios/Core/issues/256))
- The readme follows the package readme shape and package.json names the MIT licence
- `GeneratedBlock` and `PackageVersionRange` are internal, visible to `Spellbound.Core.Editor`, Core's edit-mode tests and PackageCheck, so `GeneratedBlock.Hash`, `GeneratedBlock.Render`, `GeneratedBlock.TryFind`, `GeneratedBlock.Body`, `GeneratedBlock.StoredHash`, `GeneratedBlock.IsCurrent`, `GeneratedBlock.Replace`, `GeneratedBlock.InsertUnderHeading`, `PackageVersionRange.Parse`, `PackageVersionRange.Compare`, `PackageVersionRange.Contains`, `PackageVersionRange.Expression`, `PackageVersionRange.Lower`, `PackageVersionRange.Upper`, `PackageVersionRange.LowerInclusive`, `PackageVersionRange.UpperInclusive` and `PackageVersionRange.ToString` leave the public surface. A generated block's marker names its generator and its format after the hash, as `<!-- spellbound:operations 6fe2513a core-context 1 -->`, and `GeneratedBlock.IsCurrent` refuses a marker that carries the hash alone, so an AGENTS.md written before this change reads as stale until its blocks are written again.
- The package folder is `Packages/com.spellboundstudios.core`, its technical name, so a manifest line installs Core with `?path=/Packages/com.spellboundstudios.core`; the edit-mode tests are the assembly `Spellbound.Core.Editor.Tests` and the play-mode tests `Spellbound.Core.Tests`; the menu item that restamps hashed assets is under `Tools/Spellbound`.

## [1.1.9] - 2026-10-18

- `UnityLogCapture` routes `Debug.Log`, warnings, errors and exceptions through the Spellbound sinks, enabled per `LogConfig` with **Capture Unity Log**. Console output produced by a sink is never captured back.
- `TallyingLogSink` keeps one entry per distinct message with a count and a cap on distinct entries; `Drain` returns `LogMessageTally` records and resets.

## [1.1.8] - 2026-09-07

- `WeightedPool<T>` renamed to `WeightedTableAsset<T>`. It is the asset form of a `WeightedTable<T>`, and the old name collided with `ObjectPool`.

## [1.1.7] - 2026-09-07

- `WeightedTable<T>` in `Spellbound.Core.Sampling`: a serializable weighted list with a nothing slot. One roll through `PickIndex` or `TryPick`, driven by any random source in `[0, TotalWeight)`, resolves by binary search over cumulative weights built once per table. `Sample` draws several picks with or without replacement. `Define` builds a table in code.
- `WeightedPool<T>`: a ScriptableObject holding one `WeightedTable<T>` for tables shared between assets.

## [1.1.6] - 2026-08-02

- `Packer` reads and writes `sbyte` through `WriteSByte` and `ReadSByte`, sharing the single-byte two's complement layout of `WriteByte`.
- `Packer` test coverage extended to every read and write pair, the bitwise variants, the smart packer helpers, and `BuildPayload`.
- `ObjectParent.GetNextInstanceIndex` advances a per-chunk cursor instead of rescanning from the seed count on every call, so placement cost stays flat as a chunk fills. Freed indices below the cursor are not reused within a chunk session.
- `ObjectParent.StaticEntityDistanceQuery` skips evaluation until the POV has moved 4m or the chunk's static entity count has changed, and returns whether it evaluated. Surface promotion and demotion can lag movement by up to 4m, well inside the default 50/70 interaction band.

## [1.1.5] - 2026-08-01

- `Log.ClearSinks` and `Log.SuspendSinks` mute sinks the caller does not hold a reference to. `LogBootstrap` now clears before registering and on returning to edit mode, so sinks no longer stack when domain reload is disabled.

## [1.1.4] - 2026-08-01

- Log sinks can now be unregistered with `Log.RemoveSink` or scoped to a `using` block with `Log.AddScopedSink`.
- `EntityPrefabRegistryAuthoring` takes a `PresetBakeManifest`, letting the prefab registry rebake when presets are added, removed, or edited.
- `TransformData.RotAsQuaternion` rebuilds rotation in XYZ euler order, matching how the constructors capture it. Composed rotations no longer come back skewed.
- `RecordingLogSink` captures log entries in memory for assertions, and sink discovery now ignores non-public types so test sinks no longer appear in the Log Config inspector.
- `ResourceRegistry<TEntry>` discovers registry entries under a Resources folder and adds the lazy load, name index, and per-entry validation that every registry was hand-rolling. `PresetRegistry` now sits on it; a failed load clears the registry and reports again on the next access instead of leaving it half populated.

## Notes written on 2026-04-18

These notes once sat under the heading `[2.0.0] - 2025-04-18`. They were written on 2026-04-18, while package.json still held 1.0.0, and the next version, 1.0.1, carried the work.

Major overhaul of all sections belonging to Core. The main focus for this release was to manage integration across all new libraries and the necessary abstractions needed for each of them. Core remains a UnityEngine-only dependency and should be installed alongside any and all Spellbound Packages.

- Console Added
- Logger Added
- Modules Added
- Object Handling Added
- Objects Added
- Packing Added
- Tooling Added
- Editor Scripts and Tooling Added

## [1.0.0] - 2025-04-11

### First Release

- Package to git
- Package import into other Unity projects
