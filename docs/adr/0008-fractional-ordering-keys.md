# 0008. Fractional ordering keys

- **Status:** Accepted (2026-11-22)
- **Revised:** 2026-12-07 (safeguard: the rebalanced keys are taken from after the column's last key, so no new key can equal an old one whatever order the rows are written in, and the unique constraint needs no deferring; the decision to rebalance in the same transaction is unchanged)
- **Date:** 2026-11-20
- **Related:** requirements §5.4, §8.4, §8.7, §8.8, §8.9, §9.1 · architecture: [Ordering algorithm](../architecture.md#10-ordering-algorithm) · ADR 0007

## Context

- Manual order is shared by all members.
- A move must update only the moved task, and is expressed as "move T to column C between A and B", never as an index (§8.4).
- Concurrent moves must never corrupt the order; the last move wins and every user sees the same result (§9.1).
- The client applies moves optimistically and computes sorted views locally (§5.6, §14.5).
- Columns use the same mechanism.

## Decision

- **Algorithm:** variable-length base-62 fractional indexing, as implemented by the `fractional-indexing` npm package (integer part with a length prefix plus a fraction). A C# port lives in Domain as the `OrderKey` value object. Both implementations run the same test vectors from `tests/shared/order-keys.json`.
- **Byte-wise comparison everywhere:** `COLLATE "C"` on the database columns, `string.CompareOrdinal` in .NET, code-unit comparison in JavaScript.
- **Uniqueness:** unique constraint on `(column_id, order_key)` for tasks and `(project_id, order_key)` for columns, covering archived and trashed rows, so restored items can always return to their old key.
- **Move semantics:** `{ column, after?, before? }`. The server places the task immediately after `after` if it's still in the column, else immediately before `before`, else at the bottom. The new key is computed between the anchor and its actual neighbour among all rows of the column.
- **Concurrency:** moves into one column are serialized by the column lock (ADR 0007), so the second move reads the neighbours after the first has committed and can't compute the same key. The unique constraint remains as a backstop.
- **Safeguard:** if a generated key would exceed 64 characters, the column is rebalanced in the same transaction, with short consecutive keys taken from after the column's last key, so no new key equals an old one and the unique constraint holds after every row's update, and one `columnReordered` event. It is documented as the only exception to "a move updates only the moved task".
- **Sorting** by personal mode happens on the client, with the order key as the tie-breaker (§8.4).

## Alternatives considered

- **Integer positions with renumbering.** A move shifts many rows, conflicts with concurrent moves, and violates "updates only the moved task".
- **Floating-point midpoints.** Precision runs out after about 50 bisections of the same gap, which then needs renumbering.
- **Linked list (previous/next pointers).** Reading the order needs recursive queries, and concurrent moves can create cycles or orphans.
- **LexoRank.** Similar idea with fixed buckets and planned rebalancing; more machinery than needed.

## Consequences

- Moves are cheap and touch one row. The client can predict the server's key for optimistic UI.
- Collation must be right in every place keys are compared. Tests cover the database ordering, .NET and TypeScript against the shared vectors.
- Hidden rows (archived, trashed) keep their keys, so a gap between two visible cards may contain invisible ones. The server therefore computes keys against all rows.
