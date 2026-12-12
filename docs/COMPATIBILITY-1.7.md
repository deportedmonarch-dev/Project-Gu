# RimWorld 1.7 beta-to-stable compatibility policy

**Target 1.7 exclusively.** We are not supporting 1.6. We cannot guarantee Ludeon will never change a beta API; a guarantee would require control over their engine. We can design the project to minimize risk.

1. Reference the locally installed 1.7 game assemblies. Do not check proprietary game DLLs into git.
2. Use `net10.0` and emit only `1.7/Assemblies/ProjectGu.dll`. Never package a 1.6 build.
3. Harmony 3 is a declared dependency. Production uses manually registered native patches; each patch target is verified per profile on the current build. Avoid reflection on private members and Unity engine bindings where a public API exists. Add no other third-party dependency without an owner decision ([D2, D4](DECISIONS.md#dependencies-and-compatibility)).
4. Use game-supported XML Defs, `GameComponent`, `Hediff`, and `Scribe_Values` for persistence.
5. Keep serialized keys (`guAptitude`, `guRank`, `guEssence`) and XML `defName` / `packageId` stable so old Project GU saves remain recognizable.
6. Before upgrading a 1.7 beta to a newer beta or 1.7 stable: back up the mod, branch/tag the code, archive a test save, build against the updated game DLLs, run static validation, then load old and new test saves.
7. Test at 1x/3x speed, spawn new pawns, move between maps, and verify no duplication and correct state after reload. Check error log.
8. If a beta engine API changes, edit code at one integration point; keep rules in self-contained classes rather than scattered engine patches.
9. Prefer a native extension point over a Harmony patch. Keep new patches confined to the owning subsystem's patch class.

## DLC policy (owner decision D1–D3, 2026-12-12)

- **Canonical environment:** Core plus all five official DLCs (Royalty, Ideology, Biotech, Anomaly, Odyssey). Owner-acceptance candidates are verified here.
- **Core-only:** a lightweight smoke profile while Core-only remains supported.
- **Runtime dependencies:** none beyond Harmony. A DLC becomes mandatory only when an actual gameplay or engineering requirement justifies it. Biotech and Ideology are the strongest candidates. DLC-specific content uses `MayRequire` or `ModsConfig` gating until then.
- Recommend native DLC functionality over recreating equivalent systems.

## Version verification gates

- Build: `./scripts/verify.ps1` (PowerShell).
- Verification depth: [risk tiers](VERIFICATION-TIERS.md).
- Archive release notes: `docs/RELEASE-CHECKLIST.md`.
- When isolating a defect, a lightweight mod list (Core + Harmony + Project GU) is still useful. The canonical verification environment is all DLCs.

Useful references:
- https://rimworldwiki.com/wiki/Modding_Tutorials/RimWorld_1.7_Mod_Updates
- https://rimworldwiki.com/wiki/Modding_Tutorials/Setting_up_a_solution
- https://ludeon.com/blog/2026/10/announcing-the-waylith-engine-and-update-1-7/

## Public 1.7 checkpoint for Alpha 6 Slice 4

The regression candidate is `88ff139239710c403241da2095248fd34770906c`, the Slice 3C payload, on `feature/alpha6-spring-diversity`. Ludeon released Waylith 1.7 on December 3, 2026. The installed Windows `Version.txt` and native startup both report **1.7.5028 rev893**. [Ludeon release announcement](https://store.steampowered.com/news/app/294100/view/672887440046817633)

The local Steam app manifest for app `294100` reports build `27117547`, installed state `4`, no target build, Windows depot `294104` manifest `2225664268872904678`, and `UserConfig.BetaKey=public`. Its `MountedConfig.BetaKey=unstable` reflects the prior mount. Steam's content log records installation of the public build and manifest on December 3, followed by `AppID 294100 beta changed: public` on December 4 at 18:28:35 local time. The public and unstable branches published the same build. [Steam branch build history](https://steamdb.info/app/294100/depots/) · [Windows depot](https://steamdb.info/depot/294104/manifests/)

| File | Installed public SHA-256 | Prior unstable 1.7.5021 rev1365 SHA-256 |
| --- | --- | --- |
| `Assembly-CSharp.dll` | `2C7329071431F108378CC1D2C2B0D2A3DCEBD5D3053D7BD4F60684FD00966919` | `2CB3C7A43D312F988864D2E8FC17A4E998764BF5FABC67D4C30C8A894C0D9CD9` |
| `Waylith.dll` | `9B9F047F6597B072585A9C2D3198C4E6FEC7E547AE829958BEA6DA9FE05DCBB6` | `C412B83A658DD46BF32CCB894F4E83E9D3C00BFD2AAB91F91853FAAFADA6FC00` |
| `UnityStubs.dll` | `FA77B238BE70AA3FABC6C7B8C67E121FFC1E774FB81FFC17EB650BF318FFA622` | `773E05EF86D20B1C34AB11489FD16A73CC7C188BE32FE9DBB1E03CF2FCD52D3A` |
| `Waylith.UnityCompat.dll` | `60FC0DF782C791E7A5C983919B56CAC8287E3D6268439CF2CA3D4F1AEA29E0E5` | `5617583518A6BBA3069F3998A75A38BB694707FB888B15EC4743A5C2BCD9FBD0` |
| `Waylith.Injection.dll` | `72C5E3B2A6E0BE5E13BEE29A395433B33D69E234812D6191A2F2740454077B63` | `1F796C11C3C9794CEBAEE80966D421EF5F01D1F8F1E1308AD75D8EED61F7725B` |
| `RimWorld.exe` | `C8048FEB4F3E83C7272655A412239EC9A3A582FD8520CF45BD26745F08DE7C79` | `05408D85F2650134EEF5D9DDA1DBD5567199960046B12E9B3A542C90800E1FC3` |

The installed Harmony mod is `3.0.4.0` with library `3.0.0.0-rc.7`. Its `0Harmony.dll` SHA-256 is `7252FBE77BC96FCFB5E6AA446A4957F4547DE312D889046FE3EC7D15F7F0FCF5`.

- **Direct API comparison.** The archived rev1365 executable and assembly match the unstable baseline fingerprints. Local reflection compared 67 named native member groups, including every registered production Harmony target plus map, world pawn, holder, save, harvest and stat APIs and the reflected hauling-priority field. Signatures, parameter names and decoded method instructions matched after normalizing metadata tokens and assembly versions. Core's plant harvest stat Def file also matched byte for byte.
- **Structural checks and real compilation.** `scripts/verify.ps1` passed against the installed public assemblies on Windows build `26200` and .NET SDK `10.0.401`. The production and native test assemblies compiled with zero warnings and errors. The managed test project emitted its existing nullable-context warnings.
- **Managed verification.** The full suite passed, including 5,760 cavern layouts, 5,760 botanical scenarios, Scribe round trips, registry transactions, ecology and independent route checks.
- **Harmony verification.** The native Core and Ideology + Odyssey profiles verified production callbacks after actual registration, on both fresh start and fresh-process load. Core had 38 distinct native targets and 50 callbacks across eight owners. Ideology and Odyssey added six targets and callbacks for 44 and 56 total. The test attaches the exact target and callback inventory to each stage result.
- **Native regression.** Public run `64765020272747eab5123cebbe5886ef` passed `Core`, `IdeologyOdyssey`, `SiteContinuity`, `EncounterReturn`, `RegionalEcology`, `Phase2Lifecycle`, `StoneSkin`, `Alpha5BLogistics` and `SurfaceManifestation`. Fresh-process stages covered underground route and map ownership, retained Gu and ecology receipts, ecological return and compaction, registry custody, Stone Skin upkeep, and delivery of saved spring cargo.
- **Alpha 5B and historical saves.** The initial Alpha 5B integration stopped after three native orchid harvests yielded zero petals. The same starting save passed integration, reload and the legacy save stage on rev1365 in `30d0b927cbce4052bb600b6078570744`. The fixture used a randomly generated novice with a native chance to waste the harvest. The positive control now gives its grower Plants 8 and verifies full native harvest yield. Public replay `f0eb62b3f4334f6992bcc935bd8ced3b` passed integration, mid-sowing and mid-haul reload, and the historical Alpha 5A save. The public campaigns used the same production assembly SHA-256 `113C7E38FC197EF794E6A5EB7291AFAECE5D00204E46B66ACE5D71691C79AB6A`. The compatibility fixes are confined to verification.
- **Isolation.** The managed sandbox failed the copy's ACL self-test before game launch. The restarted campaign verified its read-only copy, captured process output separately, and found no game-copy changes. Its normal user-data timestamp changed. Waylith creates pending crash context before applying `-savedatafolder`, so the runner now explicitly directs each child's native dump path into its profile directory and disables headless crash dialogs. The replay's live contexts were observed in its profile folders; those process IDs had no pending entries in the normal user-data directory. The historical inputs retained their SHA-256 hashes.

### Continuation

The public compatibility gate passed across 10 profiles and 26 distinct stages. Native evidence lives under `tests/obj/Priority0-64765020272747eab5123cebbe5886ef/` and `tests/obj/Priority0-f0eb62b3f4334f6992bcc935bd8ced3b/`. The latter campaign also passed the secondary logistics run. The historical Alpha 5A save and ID companion were copied into this worktree for the optional legacy stage. Raw game copies, private saves and logs stay local.

```powershell
& scripts/verify.ps1
& scripts/verify-priority0-live.ps1 -Profile Core,IdeologyOdyssey,SiteContinuity,EncounterReturn,RegionalEcology,Phase2Lifecycle,StoneSkin,Alpha5B,Alpha5BLogistics,SurfaceManifestation -Parallel 2 -StageTimeoutSeconds 900
```

Resume the authorized Slice 4 plan on `feature/alpha6-spring-diversity`. Keep the scenario and development fixture opt-ins explicit, use stable spring IDs attached to existing site and level routes, and retain established 5B saves as regression inputs. A local rev1365 Alpha 5B midpoint fixture from Slice 3C has SHA-256 `39388D9E4DFD01C41968F3CCCA103108137D4A09586DBB9B27524F00B372A953`. [Approved ecology contract](RFC-0007-WILD-GU-ECOLOGY.md#spirit-spring-profiles-and-independent-ownership) · [Slice 4 verification targets](ALPHA-6-IMPLEMENTATION-AND-VERIFICATION.md)
