# Owner direction — cultivation sandbox (December 2026)

Status: OWNER DIRECTION for the intended experience, not a feature delivery authorization. The following is a curated paraphrase of the owner's recent clarification; reconcile against the original private conversation when available. This clarifies the broad language of PROJECT-VISION.md; it does not replace tested technical contracts.

## The intended experience
A twenty-year Southern Border campaign should remain enjoyable as a RimWorld colony. Build a clan around its spirit spring; disciples live closer to the spring, mortals farm or serve disciples, elders or the leader. The player can observe or actively shape individual destinies. Pawns should pursue cultivation themselves, not merely perform player-assigned jobs. Society Core is an exception to the general preference for simple off-map simulation: meaningful local autonomy is fundamental.

Players can search for, capture, purchase and refine Gu; unusual wild appearances and caravans diversify the clan's Gu. Dormant Gu in clan storage support academy distribution and rewards. Ordinary RimWorld farming, construction, research and defense remain. Consider era-limited technology, Gu research categories and separate refinement research for production methods, including artificial habitats such as the Bone Scholar's milk spring. These are desired directions; exact progression and interfaces are undecided.

Local mortal refugees (e.g. 2–5 displaced people) can join society, serve, be traded or be exploited through cultivation resource and refinement mechanics. Auctions should be tangible event opportunities, player/clan hosted or attended off-map by selected pawns or caravans, not simply a permanent shop. Quest-like sites and departures should matter.

Wildlife should include ordinary and unusual Gu-world creatures (e.g. fire snakes, lava crocodiles, iron cranes), mutated/desolate beasts as local encounters or world sites, possible taming/subjugation or resource recovery. Dens and beast tides can be regional incident sources, potentially via a native faction-like mechanism. No requirement to simulate every beast globally.

## Gu hunting and spring exhaustion

Owner direction from the December 10, 2026 Alpha 6 Slice 4 mechanical closeout.

- Basic Gu Hunting research unlocks specialized hunting equipment and craftable lures. Alcohol-soaked cloth-and-rope lures attract compatible existing Gu populations. Pawns physically deploy and inspect lures within configurable deployment limits. Scent influence is abstract and bounded, with restrained visual effects.
- Generic scouting should use jobs that feel like native wandering or exploration. Future species may add resource-associated discoveries and specialized acquisition methods. Capture difficulty is species-specific, and mortals may acquire suitable Gu.
- Project GU owns hunting mechanics. Society Core governs autonomous assignments, budgets, quotas and access.
- Natural spring reserves are finite. Exhaustion ends stone output and Gu replenishment. Existing Gu stay available and awakening can spend mature Hope Gu. Nondestructive harvest, ordinary stone collection and nearby construction leave habitat support intact. Plant destruction, unsuitable terrain and physical habitat obstruction can reduce support. Qi-rich soil retains 140% agricultural fertility independently of spiritual enrichment. Proximity grants no essence recovery bonus.
- A future focused slice will make exhausted springs gradually lose illumination, spiritual vegetation and soil enrichment. Artificial spring creation and restoration remain deferred. Deliberate Gu propagation is now approved for Slice 5B ([DECISIONS B1–B20](../DECISIONS.md)); that supersedes the earlier deferral.

## Regional and greater world
Use actual geographical relevance for raids, delegations, ordinary trade and refugees; an arbitrary distant faction should not raid or send routine delegations across the world. Interregional caravans require a convincing justification. Five regions should have meaningful boundaries and travel restrictions. Progression Worlds is a research candidate, not a dependency.

Foreign clan/sect leaders and relevant subleaders may periodically decide on diplomacy, conflict or maneuvers based on interests and prior treatment of the player's clan/pawns. Most foreign populations need no continuous detailed simulation. A destroyed major clan base or capital can reduce the availability of its specialty Gu, generate refugees (not necessarily the original native pawns), change regional politics and create exploration opportunities. Temporary random shortages (e.g. Longevity Gu), other economic events, and causal consequences can alter trade stock. Do not construct a comprehensive global economy merely to achieve this.

A significant departing hero pawn may become a persistent world individual with periodic developments: lone cultivation, travel, joining another clan or sect, founding one, and potentially returning. Perspective and faction-leader mods are candidates for investigation, not authorized integrations.

Heaven's Will should actively affect the experience, potentially as a storyteller. Heavenly Court is desired as an actual faction; Fate Gu may be mostly symbolic. Extreme physiques, variants of humans, immortal cultivation, blessed lands, grotto heavens and longevity are desired. Treasure Yellow Heaven can use dynamic listings and relevant participants rather than a detailed global marketplace. Exact systems remain to be designed.

## Engineering implications
Deep native local gameplay; sparse consequential regional state; selective global events. No requirement to continuously simulate distant societies, households or immortals. Important known individuals should retain continuity; anonymous populations may be abstract or generated on demand when appropriate. Persistence does not require continuously ticking maps. Materialize detail only when required by gameplay and preserve meaningful modifications and identity. Performance must be considered in every architectural discussion. Reuse native systems; research external dependencies selectively. Avoid replacing existing accepted systems without evidence and owner approval.

## Observable gameplay

Mechanically functioning systems must produce understandable, observable gameplay when the player is present. Favor native pawn movement, visible work, meaningful environmental changes, physical resource handling and appropriate interface feedback.

Background computation may be abstracted for efficiency, especially for distant or unloaded environments. Preserve visible gameplay where the player is present. A numerical change alone may be insufficient. Apply this principle to cultivation, ecology, hunting, refinement, resource production, tribulations and future blessed lands. [Owner assignment §9](../ALPHA-6-5B-CORRECTIONS-ASSIGNMENT.md#9-standing-visual-and-gameplay-principle)

## Respect the player's time

Standing quality-of-life principle (S25, 2026-12-14). Respect the player's real-world time. Difficulty should arise from meaningful decisions, resource acquisition, preparation, risks and competition rather than excessive waiting or repetitive micromanagement. Routine activities should become autonomous wherever appropriate, and players should feel rewarded for constructing systems that increasingly operate independently.

This is a cultivation society simulator, not a waiting simulator. Over the in-game years, players should be building clans, raising disciples, developing industries, fighting rivals and exploring, with cultivation progressing meaningfully alongside. The principle extends beyond cultivation to refinement, resource production, education, Gu management and immortal environments, and it works together with observable gameplay: autonomy should remain visible and understandable, not hidden.

## Observer-oriented simulation

Standing engineering doctrine (S31, 2026-12-14). Produce the experience of a living cultivation world without continuously simulating every unobserved inhabitant. Prioritize observable gameplay consequences over invisible computation.

Engineering target: **300 TPS at 3× speed after several in-game years, under representative mature-colony workloads.** This is a target, not an unconditional guarantee for every hardware configuration and modlist.

- Use faction and regional generation tendencies comparable to native technology and population distinctions (revised Q28). No universal off-map simulation of pawn ambition, relationships, cultivation, trade or economy.
- Prefer native faction definitions and event generation; minimal tags or persistent records where justified; on-demand or elapsed-time calculation for relevant individuals; selective continuity for recurring enemies, merchants and important NPCs; existing mod integration where appropriate (investigate Rimesis when relevant). A recurring enemy who advances through the ranks and returns as an immortal is good storytelling; simulating everything they did between encounters is not required.
- Avoid unnecessary global scans and recurring calculations, and unbounded accumulation of irrelevant history. Measure long-term save growth, memory, allocations, GC, loading time and TPS.
- Justify new frameworks by concrete gameplay consumers. Apply [Prove the Floor](../design/master-cultivation/21-PROVE-THE-FLOOR.md) selectively to demonstrated performance problems; do not impose expensive longevity campaigns on every minor deliverable.

Feature ambition is expressed through gameplay, not unnecessary infrastructure.

## Visual completion

Standing principle (S32, 2026-12-14). Mechanical correctness alone does not establish gameplay acceptance. Features communicate important activities, state changes, progression and consequences through physical pawn behaviour, environmental change, visual effects, animation, sound or native-style UI, as appropriate. Every deliverable lists its applicable visual acceptance criteria. Automated test success does not override unsatisfactory presentation.

## Visual direction
Owner prefers vanilla or vanilla-adjacent RimWorld UI and creature sprites. Current aperture interface feels excessively generic/AI-styled. Owner intends to revisit Gu sprite silhouettes/proportions; AI may handle selected crafting ingredient assets and other suitable work. Do not modify owner artwork without approval. Detailed UI/art skills are initial proposed standards pending real screenshots and owner feedback.
