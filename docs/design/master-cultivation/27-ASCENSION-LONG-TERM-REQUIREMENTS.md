# 27. Ascension: long-term design requirements (deferred)

**Status:** owner requirements recorded on 2026-12-19 ([ABC-9](../../DECISIONS.md#abc-playtest-corrections-abc-8cc2da9)). Future work only. **Do not implement any of this during the abc-8cc2da9 correction batch.**

The owner judged the current mortal-to-immortal ascension too quick, visually unimpressive, mechanically shallow and not dangerous enough. A comprehensive redesign is deliberately deferred until its supporting gameplay systems exist.

## Interim system

- Keep the existing I-1b ascension (I1B-1 to I1B-14) as a functional, testable interim system.
- Do not rebalance it or substantially expand its mechanics in the current correction batch.
- Keep current Gu-survival behavior for interim testing (I1B-10, I1B-14).

## Requirements

### 1. Vital Gu
- Persistent Vital Gu relationships.
- Releasing the Vital Gu takes part in forming the immortal aperture.
- The Vital Gu's path influences the new blessed land's primary Dao marks, environment and resource characteristics.

### 2. Ascension hazards
- External earthly calamities and heavenly tribulations happen at the cultivator's physical ascension location.
- Cultivators may need protection from allies.
- Activating mortal Gu during dense Qi convergence risks dangerous backlash.

### 3. Mortal Gu destruction
- Ascension should eventually threaten the mortal Gu inside the aperture.
- Identity conservation stays accountable: every Gu gets a legitimate recorded outcome, including intentional destruction.

### 4. Natural inspiration
- Knowledgeable cultivators can exploit the temporary connection with the Heavenly Dao.
- Future implementation connects to education, attainment, refinement knowledge and killer moves.
- Not every cultivator knows how to exploit this opportunity.

### 5. Immortal Gu advancement
- Successful ascension does not guarantee an Immortal Gu.
- Exceptional surplus Qi may let eligible Rank 5 Gu, especially the Vital Gu, advance.
- Such attempts add further internal tribulations.
- Most immortals should remain without an Immortal Gu.

### 6. Ten Extreme Physiques
- These need dedicated ascension mechanics and their own design review.
- Their eventual implementation must not be reduced to a generic instability modifier. The current physique volatility (I1B-12) is an interim placeholder.

### 7. Tribulation framework
- Supports elemental, geological, biological, botanical, mental and human hazards.
- Distinguishes external ascension hazards from later internal blessed-land tribulations.
- Recurring calamities and tribulations are scheduled in internal aperture time.
- Exact timing, Dao mark rewards and balancing are unresolved until a dedicated design review.
- Favor event-driven execution and bounded simulation (S31).

### 8. Presentation
- Ascension eventually becomes a substantial, visually recognizable world event with meaningful preparation, distinct phases, consequences and understandable risks.
- The interim presentation proposal of 2026-12-19 (location targeting, about 8 in-game hours, native effects per phase and outcome) was deferred with the redesign; it can be revisited as input.

## Constraints that carry forward
- Preserve the I-1b persistence architecture, the three-Qi model and the two-phase state machine unless a reviewed design supersedes them with a migration path.
- No mandatory player-controlled balancing minigame (I1B-1).
- S39 (Gameplay Visibility) and S40 (Player Management Burden) apply.

## 9. Deferred immortal aperture requirements (ABC-12)
Three limitations were accepted for the ABC corrections candidate only. They are open gameplay requirements, not design decisions:
- **Immortal aperture capacity** currently equals the mortal capacity. The immortal aperture milestone defines its real capacity.
- **Mortal Gu techniques**: RESOLVED by ABC-14 and ABC-15. Immortals use mortal Gu through the shared ability host at no essence cost (ABC-15: their demands are negligible at immortal cultivation); all other eligibility rules still apply. Bead expenditure is reserved for Immortal Gu, Immortal Killer Moves and other immortal mechanics; the provisional pricing (1 bead = 10,000 primeval essence) stays as configuration for them. Higher-rank conversion remains for the immortal aperture / Vital Gu milestone.
- **Refinement** is unavailable to immortals. The refinement milestone defines immortal refinement, including any later use of captured Hope Gu as recipe ingredients.
- No essence conversion (immortal to primeval or otherwise) or further expenditure rule may be invented in the meantime; each needs an owner decision. ABC-15 settled mortal Gu as expenditure-free for immortals; nothing else is approved.
