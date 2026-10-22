# Proto Versioning Guide

## Safe changes (non-breaking)
- Adding a new field with a new field number
- Adding a new RPC method
- Adding a new enum value (at the end)
- Marking a field as `deprecated` (do not remove it)

## Breaking changes (require a new package version, e.g. v1 -> v2)
- Renaming or renumbering an existing field
- Changing a field's type
- Removing a field or RPC method
- Changing an RPC's request/response message type

## Process for introducing v2
1. Create `order_v2.proto` with package `order.v2`.
2. Implement the new service alongside v1 — do not replace it.
3. Migrate clients at their own pace.
4. Deprecate v1 only after all known consumers have migrated (track via logs/metrics).
