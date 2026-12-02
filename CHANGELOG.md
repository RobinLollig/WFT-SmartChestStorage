# Changelog

## 0.1.2

- Prepare a runtime-only publication package; source, build tools and tests are distributed separately through a public source repository.
- Preserve the open-chest-first deposit behavior from 0.1.1.
- Baseline comparison without this plugin failed the nearby empty assigned chest test. Final 0.1.2 game verification and moderator re-review are pending.

The earlier 0.1.1 Valheim listing was rejected with the generic reason "Invalid submission". A new archive does not resolve that moderation decision by itself.

## 0.1.1

- Try the open chest before the nearby sweep, as requested during testing. Only the remainder is routed to nearby assigned chests, then unfiltered fallback.
- Retain authoritative filters and the final owner/access/busy guard for the open chest. An unsafe open chest is skipped while V+'s normal nearby sweep still runs.
- Remove open-chest deferral and reinsertion; add partial-overflow, first-chest-capacity and mismatched-open-filter regression cases.
- Automated suite: 13 groups pass. Updated ordering awaits a fresh in-game test.
- Baseline comparison: with SmartChestStorage absent, the user reported V+ plus ChestItemFilter failed to fill the closed empty assigned chest. Fresh logs confirmed plugin absence and the V+ Stack All patch conflict.

## 0.1.0

- Corrected the disconnect-cleanup lookup to the verified `ZNet.Shutdown(bool save)` signature after the first live startup refused activation. Added compiled-lookup parameter verification to assembly contract tests.

- Initial test build for V+ 10.4.0.0 and ChestItemFilter 1.1.2.
- Authoritative prefab assignments for empty and populated chests, assigned-first discovery and deferred open-chest handling.
- Preserve V+ discovery, exclusions and native transfer path; skip unsafe ownership/access/busy states.
- Exact dependency contracts, bounded debug logging, model/IL/Harmony tests, deterministic packaging and manual multiplayer checklist.
- Dedicated-server/client startup and Enforcer join verified. User reports the empty assigned Stone deposit smoke test worked; full gameplay/concurrency matrix and exact count conservation remain pending.
