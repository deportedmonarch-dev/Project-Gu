# 26. Q40 content catalog: research assignment (Gemini through Antigravity)

Owner decision: [S29](../../DECISIONS.md#strategy-and-process) (Q40, Expanded A). Coordinator: Claude. Independent reviewer: ChatGPT. Research and documentation only.

## Your task

Produce the master cultivation **content catalog** for Project GU, a RimWorld 1.7 mod inspired by the novel *Reverend Insanity*. The catalog is a planning document: Gate C before Refinement workshop I (Chunk 8). Quality and interconnection matter more than size.

### Required outputs (one file each, in `docs/design/master-cultivation/content-catalog/`)

| File | Content |
|---|---|
| `00-README.md` | Index, method, label key, summary of findings, open questions for the owner |
| `01-CHUNK8-REFINEMENT.md` | **Fully specified initial refinement content for Chunk 8.** About 8–15 Gu with every field below, each with its refinement recipe and method, ingredients and their sources, failure outcomes, and the systems that use it |
| `02-GU-CANDIDATES.md` | **Named Rank 1–5 Gu candidates across several paths** (about 60–100), with short entries: rank, path, canon status, role, why it is valued, dependencies |
| `03-RESOURCES-PRODUCTION.md` | **Resources, plants, beasts and industrial production** (about 40–60): source, producing industry and building, who produces it, consumers, preservation, rarity and regional distribution |
| `04-ADVANCEMENT-AND-METHODS.md` | **Gu advancement families** (rank-up lines) and **known alternative refinement methods** (personal, station, environmental), with canon status |
| `05-FEEDING-ECONOMY-MATRIX.md` | **Feeding supply chains and economic dependencies:** for each Gu, what it eats, where that comes from, what produces it, and which other content depends on it. Mark chokepoints and loops |
| `06-ART-REQUIREMENTS.md` | **Artwork requirements and reusable asset opportunities**, checked against the existing `Textures/ProjectGU/` folders: what exists, what can be reused or recoloured, what is new |
| `07-RECOMMENDATIONS.md` | **Prioritized implementation recommendations** with system dependencies (refer to interfaces I3, I5, I15, I16 and I18 in file 20, and to existing systems) |
| `SOURCES.md` | Every chapter consulted, with URL and what was verified there; secondary sources used for discovery; time spent per output |

### Fields

- **Per Gu**, the fields of [11 §7](11-AMENDMENT-1.md#7-gu-and-resource-content-catalog-gate):
  - name, rank, path and canon label;
  - diet and feeding;
  - abilities and who uses them;
  - refinement recipes and methods, ingredients and failure outcomes;
  - vital-Gu eligibility and rank-gap requirements (MC8);
  - wild sources and habitat;
  - managed production;
  - trade value;
  - art needs.

  Add the **S27 functional-significance fields**:
  - why cultivators value it;
  - the advantages it creates;
  - the costs of acquiring and maintaining it;
  - the systems and other content it connects to.
- **Per resource,** the fields of 11 §7, plus the S27 fields.

### Principles

1. **Functional significance (S27).** Every entry says why it matters in play. Include economic, logistical, investigative, medical and production Gu, not only cultivation and combat.
2. **Interconnection over size.** Prefer content that creates supply chains, trade, specialization and decisions between systems.
3. **Labels**, on every claim:
   - **[C·V n]:** you read chapter *n* and it says this.
   - **[C?]:** reported, for example by a wiki, but not verified in a chapter.
   - **[I]:** reasonable interpretation.
   - **[A]:** gameplay adaptation.
   - **[R]:** unresolved, research needed.
   - **[impl]:** already in Project GU.
4. **No invented canon recipes.** A recipe is canon only if a chapter gives its ingredients. Otherwise propose an **[A]** recipe and mark it clearly.
5. **Reuse.** Start from what exists: the Gu species Defs in `Defs/`, the Chunk 6 catalog ([15](15-CHUNK-6-CONTENT-CATALOG.md)), the immortal catalog ([19](19-IMMORTAL-CONTENT-CATALOG.md)), the canon research log ([07](07-CANON-RESEARCH.md)), and the existing systems: feeding, refinement, springs and ecology, hunting and lures.

### Spoiler boundary (strict)

The owner has read to **Chapter 838**.

- Do not open or use any chapter after 838.
- Do not write any plot event, character fate or later development, even from a chapter at or before 838, unless it is needed to explain a Gu or a resource.
- Wikis and summaries reveal the whole story. Use them only to find which chapter to read. Verify the fact in that chapter (≤ 838) before labelling it [C·V]. Otherwise label it [C?], citing a chapter ≤ 838, or leave it out.
- Leave out any Gu or resource first introduced after Chapter 838. Do not mention it.
- Dream realms and Fate are reserved: do not cover them.

Sources: an online fan translation was used before (roliascan). Its chapter index loads by script, so search for "Reverend Insanity chapter N" to find a chapter page. Record every URL in `SOURCES.md`.

### Read first (in this worktree)

- [07-CANON-RESEARCH.md](07-CANON-RESEARCH.md), [11 §7](11-AMENDMENT-1.md#7-gu-and-resource-content-catalog-gate), [15](15-CHUNK-6-CONTENT-CATALOG.md), [16](16-CHUNK-6-IMPLEMENTATION-PLAN.md) (16.1–16.3), [19](19-IMMORTAL-CONTENT-CATALOG.md) and [20](20-SHARED-INTERFACES.md).
- `docs/DECISIONS.md`, rows S27 and S29 and sections MC, C6-D and IM.
- A listing of `Defs/` (Gu species, plants, things) and `Textures/ProjectGU/`.

## Rules of work

- Write only inside this worktree, under `docs/design/master-cultivation/content-catalog/`. Change no other file.
- **No code, Def or texture changes.** No builds, tests, game runs or installation. Generate no images.
- Network: read web pages only. Upload, post or publish nothing.
- Commit each finished output on your branch with a short message. No push or merge.
- Work independently. Report progress after each two outputs with `ao report --note "..."`. When you finish, report with `ao report --done`.
- Stop and report if the boundary or the sources prevent a required output. Do not guess.
