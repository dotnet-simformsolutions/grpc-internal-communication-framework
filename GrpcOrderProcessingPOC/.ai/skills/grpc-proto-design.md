# Skill: gRPC Proto Contract Design

## When to use
Use this when defining a new `.proto` file or adding to an existing one.

## Rules
- One file per bounded context; shared types live in `common.proto`.
- Package names include a version: `order.v1`, `inventory.v1`.
- Never reuse or renumber field tags.
- Add new fields only by appending; mark unused fields `[deprecated = true]`.
- Enum values are prefixed with the enum name (`ORDER_STATUS_PENDING`).
- Every enum's first value equals `_UNSPECIFIED = 0`.

## Reference
See `Protos/order.proto` and `Protos/inventory.proto` for working examples.

## Checklist
- [ ] File placed under `Protos/`
- [ ] Package includes version suffix
- [ ] `csharp_namespace` option set
- [ ] No breaking changes to existing fields (see docs/versioning-guide.md)
