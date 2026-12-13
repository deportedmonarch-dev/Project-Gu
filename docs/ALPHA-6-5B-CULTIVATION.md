# Alpha 6 Slice 5B spring cultivation

The Southern Border Clan begins with the Ancestral Moonlight Manual and six Moon Orchid seeds. Order a colonist to read the physical book. Study progress follows the reader and is shared with the colony when one reader finishes. Research **Spirit spring cultivation** for basic nourishment and **Gu Yue cultivation** for the specialized bill. Gu Yue cultivation requires both the foundation and a completed personal study.

The manual uses the native book outcome verified in FR-01b. RimWorld removes the Biotech-only `requiredAnalyzed` research list on a Core-only install. The book outcome provides the study gate in both environments, and the native research bench and research manager handle research progress and completion. The colony retains its research when the original manual leaves play.

Add the desired operation on the spring's **Bills** tab. **Cultivate** is initially enabled for colonists with a single live aperture linked to their awakened record. It is independent of **Growing** capability. Each iteration takes 600 base work and spends three personal primeval essence on completion. Repeat bills pause when their reserve holds more than 12 of its 24 points. A successful iteration adds 12 points and can spend some of them immediately tending a plant and establishing one new patch on suitable ground.

On an existing save's first load, eligible cultivators on any map, in caravans or in travelling transporters get their initial assignment. In manual mode the assignment copies an enabled **Growing** priority, or uses 3 if **Growing** is off or unavailable. In simple mode it marks **Cultivate** active. The upgrade keeps any existing active **Cultivate** priority for eligible pawns and clears the previous default for ineligible pawns. New colonies and later awakenings use the same initial rule. After assignment, the game preserves player edits, including setting the work to 0.

The separate basic and Gu Yue reserves each lose a point every 5,000 ticks, with additional expenditure for successful tending and spread. Basic nourishment maintains suitable spiritual flora and replenishes grass from living patches. Gu Yue nourishment prioritizes Moon Orchids and allows them to spread from a living plant. Manual planting still uses the existing seed workflow. Spread requires suitable terrain and unused space inside the owning spring's habitat. Nourishment leaves the spring's finite stone reserve and exhaustion rules intact.

The managed spring resource stores nourishment with the site's existing persistent ecology state. Older saves load their original springs as native worktables with empty bill stacks and nourishment reserves. An elapsed interval while the site is unavailable can dissipate the reserve. It produces no missed growth events.

## Managed Moonlight production

- A researched, live spring supports three managed species by default. The Moonlight method supports eight Gu per spring. Wild cohorts, including natural Hope Gu and wild Moonlight Gu, retain their separate accounting.
- **Retain Moonlight Gu** sends a colonist to bring a dormant individual to the spring. **Withdraw Moonlight Gu** reclaims a retained individual immediately when there is a clear cell. Any two mature members can start a brood. An established Orchid and paid Gu Yue nourishment are required to start and finish development. Suitable Orchids also feed hungry retained Moonlight Gu at the cost of one Gu Yue nourishment point per meal. Their own hunger state follows them.
- One offspring develops at a time. The first finishes after one to two days. Replacements take three to nine days. The first-establishment flag survives extinction. The breeding reserve defaults to two and can be raised to eight. Harvest creates one dormant item for each mature offspring above that reserve.

## Storage and feeding

- Native stacks operate on one item and a count. A dormant Gu item carries one Gu ID and custody revision. The bowls use individual native storage slots so hauling, storage and withdrawal move the same item. The small bowl has one slot and costs 20 granite blocks. The large bowl has forty slots across four cells and costs 55 granite blocks.
- The pillar costs 40 granite blocks, 12 primeval stones and 5 jade. It links up to four bowls within six cells and holds eight physical feed stacks. Its Storage tab defaults to Moon Orchid petals and can also allow beer, pig meat and ordinary stone chunks. Corpse stripping uses the direct feeding action.
- The pillar spends half the ordinary meal quantity. For an odd meal it can spend a whole item and save the unused half as credit for that material on the same pillar. A meal uses a single pillar, and hunger advances at the ordinary rate. Moon Orchid petals have a 30-day shelf life at full ambient rot rate. Contained perishable feed rots at half the native rate.
