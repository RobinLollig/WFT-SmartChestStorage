# Publication status — 2026-12-02

The official API reports WFT-SmartChestStorage 0.1.1 exists, but its Valheim listing is rejected. The owner sees `Package rejected / Invalid submission`; no more specific moderator reason has been supplied.

The initial archive included a source ZIP containing build/test files. Thunderstore requires runtime-only uploads. Its README also said the changed 0.1.1 sequence still awaited a fresh game test. These are findings to address, not confirmed moderator reasons.

Version 0.1.2 corrects the publication layout without changing the open-chest-first deposit code. It builds with zero warnings and passes 13 automated groups. Final game verification remains pending. Corresponding source belongs in https://github.com/RobinLollig/WFT-SmartChestStorage; the runtime archive must link there and exclude source/build/tests.

## Review request draft

Post this yourself in Thunderstore's rejected-uploads forum after source hosting, exact-version testing and runtime-only packaging are complete. Replace the test-results description with actual recorded results.

> My package WFT-SmartChestStorage was rejected as "Invalid submission". Could you clarify which requirement it failed? It is a Valheim Plus / ChestItemFilter compatibility plugin and was tagged AI Generated. The initial 0.1.1 archive included corresponding source/build/tests. I have prepared a runtime-only correction, with source hosted separately at https://github.com/RobinLollig/WFT-SmartChestStorage. I am completing the exact release's game checks and will supply those results before resubmission. Please advise how to submit the correction for review under the same WFT-SmartChestStorage listing.

No moderator message or new upload has been sent by the development tools. Do not rename the package or remove AI disclosure to evade review. Uploaded archives are immutable, so the corrected archive needs a new version while retaining its package identity.

References:

- https://wiki.thunderstore.io/moderation/global-rules
- https://wiki.thunderstore.io/mods/mod-not-visible
- https://wiki.thunderstore.io/mods/updating-a-package
- https://discord.com/channels/809128887366975518/1193275177782493254
