# Evaluation protocol — proposed pilot

Use one small representative assignment at a time. Same source commit, task packet, allowed tools, acceptance tests and comparable conditions. Isolate worktrees. Compare a baseline without the optional skill against the skill-enabled attempt; avoid changing multiple variables at once. Do not ship benchmark submissions without normal approval.

Record harness/model/effort, input/output tokens or available usage metric, elapsed time, retries, test results, owner corrections and accepted deliverable. If token counts are unavailable, report the actual exposed quota metric or unknown. No fabricated cost estimates. Cache effects and differing provider quotas limit direct comparisons.

First pilot: aperture UI, design-only initially. Provide 3–5 relevant local native screenshots, existing interface screenshot, exact functions to preserve and UI skill. Owner rates 0–5 each: vanilla fit (25%), readability (15%), native interactions (15%), correctness (20%), performance/simplicity (15%), scaling/robustness (10%). Weighted score = sum(weight × rating / 5). Mark untested criteria unscored, not zero or passed. Save chosen/rejected examples with a brief reason. For implemented variants, render in game, check controls and save/load before acceptance. No automatic winner from score alone.

Second pilot, later: performance/design review of background map ticking; compare evidence accuracy, practical scope and missed risks. Third: routine XML task to test whether optional reading adds unnecessary overhead. Start small; expand only if measured improvements justify the cost.

Provisional budgets: root instructions roughly 300–700 tokens; task skill roughly 500–1,500 or less; retrieve detailed references selectively. These are targets, not hard limits or measured tokenizer counts. Prefer short skills with actual evidence. Review effectiveness after several accepted assignments.
