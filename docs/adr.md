# Architecture decision records

This log records **why** we made important architectural and API choices. The [architecture guides](architecture.md) describe **how the code works today**.

Add a short, numbered entry when a change introduces or revises a significant decision. Record the problem, the choice and why it was made, and the trade-offs it leaves. Routine implementation changes do not need a record. If a later decision replaces an earlier one, link the two entries rather than rewriting the original rationale.

Keep the index and each entry's status in sync when adding or superseding a decision. Never reuse or delete a number; retain superseded entries and link them to the replacement.

## Index

| ADR | Area | Status | Related guide |
|---|---|---|---|
| [001](#001-share-a-forward-only-px-read-pipeline) | Readers | Accepted | [Readers](architecture.readers.md) |
| [002](#002-deliver-large-selections-in-reusable-chunks) | Readers | Accepted | [Readers](architecture.readers.md) |
| [003](#003-let-the-caller-choose-the-binary-codec) | Readers | Accepted | [Readers](architecture.readers.md) |
| [004](#004-use-checked-indexes-and-size-sparse-lookups-by-the-selection) | Readers | Accepted | [Readers](architecture.readers.md) |
| [005](#005-bound-validation-feedback-while-scanning) | Validation | Accepted | [Validation](architecture.validation.md) |

## 001: Share a forward-only PX read pipeline

**Status:** Accepted

**Context.** PX data can come from sources that cannot seek. Locating `DATA=` in a separate pass and then rewinding would require a seekable source or a copy of the input. Running a synchronous read on a worker thread would still block that thread while waiting for input.

**Decision.** Separate stream input and positioning from parsing. Keep bytes read past `DATA=` for the parser and carry partial values across reads. Sync and async methods share the parser; the async path awaits stream I/O. Use a larger default input buffer to reduce refills on large reads, with an override for callers that prefer a smaller buffer.

**Trade-offs.** Continuing on a non-seekable source requires the same reader because it owns the unread bytes. Seekable streams can return to the first unread byte after a selection. The larger buffer costs more working memory per reader. The fast parser still assumes validated PX input; it does not add a separate terminator check for every byte.

## 002: Deliver large selections in reusable chunks

**Status:** Accepted

**Context.** Existing array methods require memory for every selected value before the caller can process any of them. A selection can contain hundreds of millions of values even when the caller only needs to process one batch at a time.

**Decision.** Keep the existing array API and add opt-in callbacks through a separate interface. Reuse one output buffer and wait for each callback to finish before parsing the next batch. This avoids allocating a new array per chunk or queuing output faster than the consumer can use it. A separate interface lets consumers mock chunked reads without changing existing reader implementations.

**Trade-offs.** The buffer bounds memory for *delivered values*, not metadata or index setup. Callers must copy anything they keep beyond the callback and must not re-enter the reader from it. A slow consumer pauses the read, and a failure can occur after earlier chunks have been delivered.

## 003: Let the caller choose the binary codec

**Status:** Accepted

**Context.** Selecting a codec based on the data may require scanning the selection before writing any bytes. That extra pass is incompatible with a one-pass read from a non-seekable source unless the data is buffered or copied elsewhere.

**Decision.** Feed parsed chunks to a caller-supplied codec and write the raw bytes to a destination stream. Keep binary output behind its own interface, and require an async-capable codec for async output instead of adding methods to the existing codec interface.

**Trade-offs.** The caller chooses a codec that can represent the data and is responsible for framing, flushing, and closing the destination. Output is not transactional: bytes already written can remain after a failure or cancellation.

## 004: Use checked indexes and size sparse lookups by the selection

**Status:** Accepted

**Context.** A complete table can exceed the range of a 32-bit index even when only a few values are selected. Repeatedly scanning the source for each selected code is expensive for larger selections, but building a dictionary of the entire source dimension wastes memory on sparse requests.

**Decision.** Use checked 64-bit strides and counts internally and precompute the steps between selected positions rather than recomputing each position in the read loop. For very small selections, search backward without allocating a dictionary. For larger selections, index only the requested codes and scan the source once from the end, stopping when all codes are resolved. Searching backward preserves the existing last-match behavior for duplicate source codes.

**Trade-offs.** Setup allocates space for the selected coordinates and steps. A missing code or a match near the start can still require scanning the entire source dimension. Chunked reads can represent larger selections than the existing array API or the public `DataIndexer.DataLength` property, whose type remains `int`.

## 005: Bound validation feedback while scanning

**Status:** Accepted

**Context.** A malformed file or database can produce a very large number of similar validation findings. Retaining every finding until validation finishes can consume substantial memory, especially when several files are validated concurrently.

**Decision.** Apply a configurable feedback limit per file, severity, and rule as findings are reported, rather than truncating only after a complete result has been built. Keep a default limit and provide an explicit unlimited option for callers that require every finding. Mark retained feedback when additional findings were detected but not retained.

**Trade-offs.** The default result intentionally omits details beyond the configured limit, although it indicates truncation. Callers can raise the limit or opt into unlimited retention, accepting the associated memory cost.
